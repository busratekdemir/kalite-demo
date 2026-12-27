using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Quality.Application.Vision;
using Quality.Domain.QualityControl;
using Quality.Web.Controllers;
using System.Net;
using System.Text.RegularExpressions;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class RecheckTests(PostgresFixture fixture)
{
    private static string Token(string html) =>
        Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;

    [Fact]
    public async Task FinishedReworkOpensOneRecheckAndManagerDecidesWithoutPhoto()
    {
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        var rework=await db.Reworks.AsNoTracking().Include(r=>r.Review.Inspection)
            .FirstAsync(r=>r.CompletedAt==null && r.Review.Inspection.OperationRun.ProductionUnit.SerialNumber=="SET-0009");
        var first=rework.Review.Inspection;
        var token=Token(await client.GetStringAsync("/Operations/Reworks"));
        async Task<string> Post(string path,params (string,string)[] fields)
        {
            using var response=await client.PostAsync(path,new FormUrlEncodedContent(
                fields.Append(("__RequestVerificationToken",token)).ToDictionary(x=>x.Item1,x=>x.Item2)));
            response.EnsureSuccessStatusCode();
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }
        IQueryable<Inspection> FollowUps()=>db.Inspections.AsNoTracking().Where(i=>i.PreviousReworkId==rework.Id);
        try
        {
            await Post("/Operations/CompleteRework",("id",rework.Id.ToString()),("work"," "));
            Assert.Empty(await FollowUps().ToListAsync());

            await Task.WhenAll(Enumerable.Range(0,6).Select(_=>
                Post("/Operations/CompleteRework",("id",rework.Id.ToString()),("work","Ön panel değiştirildi"))));
            var next=Assert.Single(await FollowUps().ToListAsync());
            Assert.Equal((first.OperationRunId,2),(next.OperationRunId,next.Sequence));
            Assert.Contains("Ön panel değiştirildi",WebUtility.HtmlDecode(await client.GetStringAsync("/Analysis")));

            // İlk kontrol bu yoldan karara bağlanamaz. Kabul kusurla birlikte verilemez.
            var pending=await db.Inspections.Where(i=>i.PreviousReworkId==null && i.Review==null).Select(i=>i.Id).FirstAsync();
            await Post("/Analysis/Recheck",("id",pending.ToString()),("decision","Accept"));
            Assert.False(await db.Reviews.AnyAsync(r=>r.InspectionId==pending));
            var defect=await db.DefectTypes.Select(t=>t.Id).FirstAsync();
            await Post("/Analysis/Recheck",("id",next.Id.ToString()),("decision","Accept"),("defect",defect.ToString()));
            Assert.False(await db.Reviews.AnyAsync(r=>r.InspectionId==next.Id));

            await Task.WhenAll(Enumerable.Range(0,6).Select(_=>
                Post("/Analysis/Recheck",("id",next.Id.ToString()),("decision","Accept"))));
            var review=Assert.Single(await db.Reviews.AsNoTracking().Where(r=>r.InspectionId==next.Id).ToListAsync());
            Assert.Equal((Decision.Accept,null),(review.Decision,review.PredictionId));
            Assert.Equal(Decision.Rework,await db.Reviews.Where(r=>r.InspectionId==first.Id).Select(r=>r.Decision).SingleAsync());
        }
        finally
        {
            var ids=await FollowUps().Select(i=>i.Id).ToArrayAsync();
            await db.AuditEvents.Where(a=>ids.Contains(a.InspectionId) || a.InspectionId==first.Id && a.Action=="ReworkCompleted").ExecuteDeleteAsync();
            await db.Reviews.Where(r=>ids.Contains(r.InspectionId)).ExecuteDeleteAsync();
            await db.Inspections.Where(i=>ids.Contains(i.Id)).ExecuteDeleteAsync();
            await db.Reworks.Where(r=>r.Id==rework.Id).ExecuteUpdateAsync(s=>s
                .SetProperty(r=>r.CompletedAt,(DateTime?)null).SetProperty(r=>r.ActionTaken,(string?)null));
        }
    }

    private sealed class FailingClient(Exception error,int failures) : IVisionClient
    {
        public List<Guid> Calls { get; }=[];
        public HashSet<string> Profiles { get; }=[];
        public Task<FabricReference> LearnAsync(Guid id,IReadOnlyList<ReferencePhoto> photos,CancellationToken token=default)=>throw new NotSupportedException();
        public Task<bool> ReadyAsync(CancellationToken token=default)=>Task.FromResult(true);
        public Task<VisionResult> AnalyzeAsync(Guid id,ReadOnlyMemory<byte> image,string type,string profile,CancellationToken token=default)
        {
            Calls.Add(id);
            Profiles.Add(profile);
            return Calls.Count<=failures ? Task.FromException<VisionResult>(error)
                : Task.FromResult(new VisionResult(id,"test",1,2,[],1));
        }
    }

    [Theory]
    [InlineData("503",1,2,AnalysisStatus.Completed)]
    [InlineData("timeout",9,3,AnalysisStatus.Failed)]
    [InlineData("422",9,1,AnalysisStatus.Failed)]
    [InlineData("invalid",9,1,AnalysisStatus.Failed)]
    public async Task OnlyTransientErrorsAreRetriedWithSameId(string kind,int failures,int calls,AnalysisStatus expected)
    {
        await using var db=fixture.OpenContext();
        Exception error=kind switch
        {
            "503"=>new HttpRequestException("",null,HttpStatusCode.ServiceUnavailable),
            "422"=>new HttpRequestException("",null,HttpStatusCode.UnprocessableEntity),
            "timeout"=>new TaskCanceledException(), _=>new InvalidDataException()
        };
        var vision=new FailingClient(error,failures);
        await using var services=new ServiceCollection().AddScoped(_=>fixture.OpenContext())
            .AddSingleton<IVisionClient>(vision).BuildServiceProvider();
        var env=fixture.Factory.Services.GetRequiredService<IWebHostEnvironment>();
        var inspection=await db.Inspections.SingleAsync(i=>i.OperationRun.ProductionUnit.SerialNumber=="SET-0010");
        // Bekleme süreleri dolmuş sayılsın diye kayıt geçmişe tarihlenir.
        var job=new AnalysisJob {InspectionId=inspection.Id,CreatedAt=DateTime.UtcNow.AddMinutes(-5)};
        inspection.ImageKey=job.RequestId.ToString("N")+".png";
        var path=Path.Combine(env.ContentRootPath,"uploads",inspection.ImageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path,[1]);
        db.AnalysisJobs.Add(job);
        await db.SaveChangesAsync();
        using var worker=new AnalysisWorker(services.GetRequiredService<IServiceScopeFactory>(),env,NullLogger<AnalysisWorker>.Instance);
        try
        {
            await worker.StartAsync(default);
            for(var i=0;i<60 && (job.Status==AnalysisStatus.Pending);i++)
            {
                await Task.Delay(200);
                await db.Entry(job).ReloadAsync();
            }
            Assert.Equal((expected,calls),(job.Status,job.Attempts));
            Assert.Equal(calls,vision.Calls.Count);
            Assert.Equal(["fabric"],vision.Profiles);
            Assert.All(vision.Calls,id=>Assert.Equal(job.RequestId,id));
            Assert.Equal(expected==AnalysisStatus.Completed?1:0,await db.Predictions.CountAsync(p=>p.AnalysisJobId==job.Id));
        }
        finally
        {
            await worker.StopAsync(default);
            File.Delete(path);
            await db.Predictions.Where(p=>p.AnalysisJobId==job.Id).ExecuteDeleteAsync();
            await db.AnalysisJobs.Where(j=>j.Id==job.Id).ExecuteDeleteAsync();
            inspection.ImageKey=null;
            await db.SaveChangesAsync();
        }
    }
}
