using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quality.Application.Production;
using Quality.Infrastructure.Persistence;
using System.Net;
using System.Text.RegularExpressions;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class WorkflowPageTests(PostgresFixture fixture)
{
    private static string Field(string html,string name)
    {
        var match=Regex.Match(html,"name=\""+Regex.Escape(name)+"\"[^>]*value=\"([^\"]*)\"");
        Assert.True(match.Success,name);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    [Fact]
    public async Task PreviewNeedsExplicitApprovalAndReproposalPreservesSnapshot()
    {
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        var start=DateOnly.FromDateTime(ProductionReport.Local(DateTime.UtcNow)).AddDays(1).ToString("yyyy-MM-dd");
        var preview=await client.GetStringAsync($"/Operations/Proposal?start={start}&period=week");
        Assert.Empty(await db.Plans.ToListAsync());
        var fields=new[]{"start","period","stamp","alternate","arrival","__RequestVerificationToken"};
        using var response=await client.PostAsync("/Operations/Approve",
            new FormUrlEncodedContent(fields.ToDictionary(f=>f,f=>Field(preview,f))));
        response.EnsureSuccessStatusCode();
        var html=WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        var saved=Assert.Single(await db.Plans.ToListAsync());
        try
        {
            Assert.Contains("Onaylı plan",html);
            Assert.Contains("Yeni öneri",html);
            var second=await client.GetStringAsync($"/Operations/Proposal?start={start}&period=week&alternate=true");
            Assert.NotEqual(Field(preview,"stamp"),Field(second,"stamp"));
            Assert.Equal(saved.Id,await db.Plans.Select(x=>x.Id).SingleAsync());
        }
        finally { db.Plans.Remove(saved);await db.SaveChangesAsync(); }
    }

    [Fact]
    public async Task WorkOrderTakesDestinationFromRequestAndStatusFromOperatorOnly()
    {
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        var form=await client.GetStringAsync("/Operations/Order");
        Assert.DoesNotContain("Input.State",form);
        var request=await db.SupplyRequests.OrderBy(x=>x.Number).FirstAsync();
        var line=await db.ProductionLines.FirstAsync();
        var lot=await db.FabricLots.FirstAsync();
        var data=new Dictionary<string,string>{
            ["__RequestVerificationToken"]=Field(form,"__RequestVerificationToken"),
            ["Input.OrderNumber"]=request.Number,["Input.CustomerName"]="Başka yer",
            ["Input.Code"]="MANUEL",["Input.State"]="Molada",["Input.StateReason"]="Deneme",
            ["Input.PlannedQuantity"]=request.Quantity.ToString(),
            ["Input.ProductModelId"]=request.ProductModelId.ToString(),
            ["Input.ProductionLineId"]=line.Id.ToString(),["Input.FabricLotId"]=lot.Id.ToString(),
            ["Input.InspectionArea"]="Ön panel",["Input.ReceivedOn"]=request.ReceivedOn.ToString("yyyy-MM-dd"),
            ["Input.StartOn"]=request.ReceivedOn.ToString("yyyy-MM-dd"),["Input.DueOn"]=request.DueOn.ToString("yyyy-MM-dd")
        };
        using var response=await client.PostAsync("/Operations/Order",new FormUrlEncodedContent(data));
        response.EnsureSuccessStatusCode();
        var order=await db.WorkOrders.SingleAsync(x=>x.OrderNumber==request.Number);
        var worker=await db.Employees.SingleAsync(x=>x.Code=="P01");
        var old=(worker.State,worker.StateReason);
        try
        {
            Assert.Equal("IE-0009",order.Code);
            Assert.Equal(request.Destination,order.CustomerName);
            Assert.Equal("Bekliyor",order.State);
            Assert.Null(order.StateReason);
            var page=await client.GetStringAsync("/Operations/Station");
            using var result=await client.PostAsync("/Operations/ReportState",new FormUrlEncodedContent(new Dictionary<string,string>{
                ["__RequestVerificationToken"]=Field(page,"__RequestVerificationToken"),
                ["person"]=worker.Id.ToString(),["order"]=order.Id.ToString(),
                ["state"]="Duraklatıldı",["reason"]="Bakım"
            }));
            result.EnsureSuccessStatusCode();
            await db.Entry(order).ReloadAsync();
            await db.Entry(worker).ReloadAsync();
            Assert.Equal("Bakım",order.StateReason);
            Assert.Equal("Duraklatıldı",worker.State);
        }
        finally
        {
            await db.Entry(worker).ReloadAsync();
            (worker.State,worker.StateReason)=old;
            db.Remove(order);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task PictureRoundTripsAndInvalidFileIsRejected()
    {
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        var html=await client.GetStringAsync("/Operations/Product");
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        foreach(var bytes in new byte[][]{[1,2,3],png})
        {
            using var body=new MultipartFormDataContent();
            body.Add(new StringContent(Field(html,"__RequestVerificationToken")),"__RequestVerificationToken");
            body.Add(new StringContent("IMG-TEST"),"Code");
            body.Add(new StringContent("Görsel örneği"),"Name");
            body.Add(new StringContent("8"),"MinutesPerSet");
            body.Add(new ByteArrayContent(bytes),"picture","demo.png");
            using var response=await client.PostAsync("/Operations/Product",body);
            response.EnsureSuccessStatusCode();
            var item=await db.ProductModels.SingleOrDefaultAsync(x=>x.Code=="IMG-TEST");
            if(bytes.Length==3){Assert.Null(item);continue;}
            Assert.NotNull(item);
            try {Assert.Equal(png,await client.GetByteArrayAsync("/Operations/Picture?key="+item.ImageKey));}
            finally {db.Remove(item);await db.SaveChangesAsync();}
        }
    }

    [Fact]
    public async Task ConcurrentUploadsCreateSingleJob()
    {
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        var token=Field(await client.GetStringAsync("/Analysis/Upload"),"__RequestVerificationToken");
        var id=await db.Inspections.Where(i=>i.OperationRun.ProductionUnit.SerialNumber=="SET-0010").Select(i=>i.Id).SingleAsync();
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        async Task Send()
        {
            using var body=new MultipartFormDataContent();
            body.Add(new StringContent(token),"__RequestVerificationToken");
            body.Add(new StringContent(id.ToString()),"id");
            body.Add(new ByteArrayContent(png),"image","demo.png");
            using var response=await client.PostAsync("/Analysis/Send",body);
            response.EnsureSuccessStatusCode();
        }
        try
        {
            await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Send()));
            var job=Assert.Single(await db.AnalysisJobs.Where(j=>j.InspectionId==id).ToListAsync());
            Assert.Equal(job.RequestId.ToString("N")+".png",await db.Inspections.Where(i=>i.Id==id).Select(i=>i.ImageKey).SingleAsync());
        }
        finally
        {
            var root=fixture.Factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            foreach(var key in await db.AnalysisJobs.Where(j=>j.InspectionId==id).Select(j=>j.RequestId).ToListAsync())
                File.Delete(Path.Combine(root,"uploads",key.ToString("N")+".png"));
            await db.AnalysisJobs.Where(j=>j.InspectionId==id).ExecuteDeleteAsync();
            await db.Inspections.Where(i=>i.Id==id).ExecuteUpdateAsync(x=>x.SetProperty(i=>i.ImageKey,(string?)null));
        }
    }
}
