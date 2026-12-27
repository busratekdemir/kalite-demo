using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Quality.Application.Vision;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;
using Quality.Web.Controllers;
using System.Net;
using System.Text.RegularExpressions;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class FabricReferenceTests(PostgresFixture fixture)
{
    private sealed class Service : IVisionClient
    {
        public Exception? Error { get; set; }
        public int Learned { get; private set; }
        public string? Analyzed { get; private set; }
        public Task<bool> ReadyAsync(CancellationToken token=default)=>Task.FromResult(true);
        public Task<FabricReference> LearnAsync(Guid id,IReadOnlyList<ReferencePhoto> photos,CancellationToken token=default)
        {
            if(Error!=null) return Task.FromException<FabricReference>(Error);
            Learned++;
            return Task.FromResult(new FabricReference("ref-"+id.ToString("N"),photos.Count,2.5));
        }
        public Task<VisionResult> AnalyzeAsync(Guid id,ReadOnlyMemory<byte> image,string type,string profile,CancellationToken token=default)
        {
            Analyzed=profile;
            return Task.FromResult(new VisionResult(id,"ref-test",1,2,[],1));
        }
    }

    [Fact]
    public async Task ManagerIntroducesFabricAndItsProfileIsUsed()
    {
        await using var db=fixture.OpenContext();
        var vision=new Service();
        using var factory=fixture.Factory.WithWebHostBuilder(web=>web.ConfigureTestServices(s=>s.AddSingleton<IVisionClient>(vision)));
        using var client=factory.CreateClient();
        var token=Regex.Match(await client.GetStringAsync("/Analysis/Fabrics"),"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        async Task<string> Learn(long lot,int count,byte[]? last=null)
        {
            using var body=new MultipartFormDataContent();
            body.Add(new StringContent(token),"__RequestVerificationToken");
            body.Add(new StringContent(lot.ToString()),"id");
            for(var i=0;i<count;i++) body.Add(new ByteArrayContent(i==count-1?last??png:png),"images",i+".png");
            using var response=await client.PostAsync("/Analysis/Learn",body);
            response.EnsureSuccessStatusCode();
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }
        var lots=await db.FabricLots.AsNoTracking().ToDictionaryAsync(l=>l.Code);
        var lot=lots["KM-043"];
        var pending=await db.Inspections.Where(i=>i.Review==null && i.OperationRun.ProductionUnit.WorkOrder.FabricLotId==lot.Id)
            .Select(i=>new {i.Id,Serial=i.OperationRun.ProductionUnit.SerialNumber}).FirstAsync();
        Task<FabricLot> Current()=>db.FabricLots.AsNoTracking().SingleAsync(l=>l.Id==lot.Id);
        AnalysisJob? job=null;
        var env=factory.Services.GetRequiredService<IWebHostEnvironment>();
        string? path=null;
        try
        {
            Assert.DoesNotContain(pending.Serial,await client.GetStringAsync("/Analysis/Upload"));
            await db.Inspections.Where(i=>i.OperationRun.ProductionUnit.SerialNumber=="SET-0010").ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,"dolu"));
            Assert.Contains("KM-043 (",await client.GetStringAsync("/Analysis/Upload"));
            await db.Inspections.Where(i=>i.ImageKey=="dolu").ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,(string?)null));
            await Learn(lot.Id,2);
            await Learn(lot.Id,11);
            Assert.Contains("3. dosya kullanılamıyor",await Learn(lot.Id,3,[1,2,3]));
            await Learn(lots[FabricLot.PreparedCode].Id,3);
            Assert.Equal(0,vision.Learned);
            vision.Error=new ReferenceRejectedException("outlier",2);
            Assert.Contains("2. fotoğraf diğerlerinden çok farklı",await Learn(lot.Id,3));
            Assert.Null((await Current()).ReferenceProfile);

            vision.Error=null;
            Assert.Contains("KM-043 3 fotoğrafla tanıtıldı",await Learn(lot.Id,3));
            var saved=await Current();
            Assert.Equal(3,saved.ReferencePhotos);
            Assert.Contains(pending.Serial,await client.GetStringAsync("/Analysis/Upload"));
            vision.Error=new HttpRequestException();
            Assert.Contains("önceki durum korunuyor",await Learn(lot.Id,3));
            Assert.Equal(saved.ReferenceProfile,(await Current()).ReferenceProfile);

            job=new AnalysisJob {InspectionId=pending.Id,CreatedAt=DateTime.UtcNow};
            var key=job.RequestId.ToString("N")+".png";
            path=Path.Combine(env.ContentRootPath,"uploads",key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path,png);
            await db.Inspections.Where(i=>i.Id==pending.Id).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,key));
            db.AnalysisJobs.Add(job);
            await db.SaveChangesAsync();
            using var worker=new AnalysisWorker(factory.Services.GetRequiredService<IServiceScopeFactory>(),env,NullLogger<AnalysisWorker>.Instance);
            await worker.StartAsync(default);
            for(var i=0;i<40 && job.Status==AnalysisStatus.Pending;i++) { await Task.Delay(150); await db.Entry(job).ReloadAsync(); }
            await worker.StopAsync(default);
            Assert.Equal((AnalysisStatus.Completed,saved.ReferenceProfile),(job.Status,vision.Analyzed));
        }
        finally
        {
            await db.Inspections.Where(i=>i.ImageKey=="dolu").ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,(string?)null));
            if(path!=null) File.Delete(path);
            await db.Predictions.Where(p=>p.AnalysisJob.InspectionId==pending.Id).ExecuteDeleteAsync();
            await db.AnalysisJobs.Where(j=>j.InspectionId==pending.Id).ExecuteDeleteAsync();
            await db.Inspections.Where(i=>i.Id==pending.Id).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,(string?)null));
            await db.FabricLots.Where(l=>l.Id==lot.Id).ExecuteUpdateAsync(s=>s.SetProperty(l=>l.ReferenceProfile,(string?)null)
                .SetProperty(l=>l.ReferencePhotos,(int?)null).SetProperty(l=>l.ReferencedAt,(DateTime?)null));
        }
    }
}
