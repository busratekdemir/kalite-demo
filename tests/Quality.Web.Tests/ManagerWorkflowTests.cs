using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Domain.Production;
using Quality.Infrastructure.Persistence;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class ManagerWorkflowTests(PostgresFixture fixture)
{
    [Fact]
    public async Task DemoHasTwoContiguousShiftsEndingNextDay()
    {
        await using var db = fixture.OpenContext();
        var shifts = await db.Shifts.Where(s=>s.StartsAt>=new DateTime(2026,12,22,0,0,0,DateTimeKind.Utc)).OrderBy(s=>s.StartsAt).ToArrayAsync();
        Assert.Equal(10, shifts.Length);
        foreach (var pair in shifts.Chunk(2))
        {
            var start = ProductionReport.Local(pair[0].StartsAt);
            Assert.Equal(TimeSpan.FromHours(6),start.TimeOfDay);
            Assert.Equal(start.Date.AddHours(14).AddMinutes(15),ProductionReport.Local(pair[0].EndsAt));
            Assert.Equal(pair[0].EndsAt,pair[1].StartsAt);
            Assert.Equal(start.Date.AddDays(1).AddMinutes(15),ProductionReport.Local(pair[1].EndsAt));
            for (var i=0;i<2;i++)
                Assert.Equal(Scheduler.Length(i),(pair[i].EndsAt-pair[i].StartsAt).TotalMinutes);
        }
        Assert.Equal(16,await db.ProductModels.Select(p=>p.Photo).Where(p=>p!=null).Distinct().CountAsync());
    }

    [Fact]
    public void WfddSamplesRequireFabricColorAndDefect()
    {
        Assert.Equal("grey",FabricSamples.Find(FabricSamples.Grey,"Açık gri","Leke",7)!.Value.Group);
        Assert.Equal("yellow",FabricSamples.Find(FabricSamples.Yellow,"Sarı","Leke",7)!.Value.Group);
        Assert.Null(FabricSamples.Find(FabricSamples.Grey,"Lacivert","Leke",7));
        Assert.Null(FabricSamples.Find(FabricSamples.Grey,"Açık gri","Delik",7));
        Assert.False(FabricSamples.Allowed("..","defect",12));
        Assert.False(FabricSamples.Allowed("yellow","defect",1));
    }

    [Fact]
    public void BoxedSamplesMatchColorAndDefectWithoutBorrowing()
    {
        var all=fixture.Factory.Services.GetRequiredService<IReadOnlyList<BoxedSample>>();
        Assert.All(all,s=>Assert.All(s.Boxes,b=>Assert.True(b.Length==4 && b[0]>=0 && b[1]>=0 && b[2]>b[0] && b[3]>b[1] && b[2]<=1 && b[3]<=1)));
        Assert.Equal(all.Count,all.Select(s=>s.Id).Distinct().Count());
        Assert.Equal("Lacivert",FabricSamples.FindBoxed(all,"Lacivert","Pamuk saten","Pantolon","Leke",3)!.Color);
        Assert.Equal("Haki",FabricSamples.FindBoxed(all,"Zeytin","Pamuk ripstop","Pantolon","Leke",3)!.Color);
        Assert.Null(FabricSamples.FindBoxed(all,"Siyah","Pamuk gabardin","Pantolon","Leke",3));
        Assert.Null(FabricSamples.FindBoxed(all,"Gece mavisi","Desenli yün","Pantolon","Leke",3));
        Assert.Null(FabricSamples.FindBoxed(all,"Gri","Yün","Kareli pantolon","Leke",3));
        Assert.Null(FabricSamples.FindBoxed(all,"Gri",null,"Pantolon","Leke",3));
        Assert.Null(FabricSamples.FindBoxed(all,"Vizon","Pamuklu kadife","Pantolon","Leke",3));
    }

    [Fact]
    public async Task UploadedInspectionImageReplacesTheSample()
    {
        await using var db = fixture.OpenContext();
        var inspection=await db.Inspections.SingleAsync(i=>i.Sequence==1 && i.OperationRun.ProductionUnit.SerialNumber=="SET-0009");
        var client=fixture.Factory.CreateClient();
        var url="/?section=quality&q=SET-0009";
        Assert.Contains("Temsilî kusur örneği</small>",System.Net.WebUtility.HtmlDecode(await client.GetStringAsync(url)));
        inspection.ImageKey="test.jpg";
        var job=new Quality.Domain.QualityControl.AnalysisJob {InspectionId=inspection.Id,CreatedAt=DateTime.UtcNow,
            Status=Quality.Domain.QualityControl.AnalysisStatus.Completed,Prediction=new() {ModelVersion="test",Score=2,Threshold=1,
                RegionsJson="[{\"X\":0.1,\"Y\":0.2,\"Width\":0.3,\"Height\":0.4}]"}};
        db.AnalysisJobs.Add(job);
        await db.SaveChangesAsync();
        try
        {
            foreach(var section in new[]{"quality","production"})
            {
                var html=System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/?section={section}&q=SET-0009"));
                Assert.Contains($"/Analysis/Photo/{job.Id}",html);
                Assert.Contains("Kontrol görüntüsü</small>",html);
                Assert.DoesNotContain("Temsilî kusur örneği</small>",html);
            }
        }
        finally
        {
            db.Remove(job.Prediction!);
            await db.SaveChangesAsync();
            db.AnalysisJobs.Remove(job);
            inspection.ImageKey=null;
            await db.SaveChangesAsync();
        }
    }

    [Theory]
    [InlineData(2,"[]",true)]
    [InlineData(2,"[{\"X\":0.1,\"Y\":0.2,\"Width\":0.3,\"Height\":0.4}]",false)]
    [InlineData(0.5,"[]",false)]
    public async Task AlertWithoutLocationIsExplained(double score,string regions,bool explained)
    {
        await using var db = fixture.OpenContext();
        var inspection=await db.Inspections.SingleAsync(i=>i.Sequence==1 && i.OperationRun.ProductionUnit.SerialNumber=="SET-0009");
        var job=new Quality.Domain.QualityControl.AnalysisJob {InspectionId=inspection.Id,CreatedAt=DateTime.UtcNow,
            Status=Quality.Domain.QualityControl.AnalysisStatus.Completed,
            Prediction=new() {ModelVersion="test",Score=score,Threshold=1,RegionsJson=regions}};
        db.AnalysisJobs.Add(job);
        await db.SaveChangesAsync();
        try
        {
            var html=System.Net.WebUtility.HtmlDecode(await fixture.Factory.CreateClient().GetStringAsync("/Analysis"));
            var card=html.Split("<article").Single(x=>x.Contains($"/Analysis/Photo/{job.Id}\""));
            Assert.Equal(explained,card.Contains("Uyarı var, ancak yeri belirlenemedi."));
            Assert.Equal(regions!="[]",card.Contains("border:2px solid"));
        }
        finally
        {
            db.Remove(job.Prediction!);
            await db.SaveChangesAsync();
            db.AnalysisJobs.Remove(job);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task AnnualReportCountsEachSetOnceAndQualityKeepsRechecks()
    {
        await using var db = fixture.OpenContext();
        var reader=new FactoryLogReader(db);
        var query=new LogQuery(new(2026,1,1),new(2026,12,31),null,null,null,null,null,null,null);
        var report=await reader.Read("reports",query,default);
        var quality=await reader.Read("quality",query,default);
        Assert.Equal(3534,report.Rows.Length);
        Assert.Equal(3534,report.Rows.DistinctBy(r=>r.Serial).Count());
        Assert.Equal(3787,quality.Rows.Length);
        Assert.Equal(12,report.Rows.Select(r=>r.Day.Month).Distinct().Count());
        Assert.Equal(108,await db.WorkOrders.CountAsync());
        Assert.Equal(104,report.Rows.Select(r=>r.Code).Distinct().Count());
        Assert.Equal(304,quality.Rows.Sum(r=>r.Defects.Length));
        var sample=await reader.Read("quality",query with {From=new DateOnly(2026,12,22),Defect="Leke"},default);
        Assert.Equal(20,sample.Rows.Length);
        Assert.All(sample.Rows,r=>Assert.Contains("Leke",r.Defects));
    }

    [Fact]
    public async Task ExportUsesFilteredRowsWithoutEmployeeNames()
    {
        using var client=fixture.Factory.CreateClient();
        var csv=await client.GetStringAsync("/?section=quality&status=Pending&download=csv");
        Assert.Equal(20,csv.Trim().Split('\n').Length);
        Assert.DoesNotContain("Ali Demir",csv);
        Assert.All(csv.Trim().Split('\n').Skip(1),line=>Assert.Contains("Bekleyen",line));
    }

    [Fact]
    public async Task PausingRequiresReasonAndExcludesEmployeeFromPlan()
    {
        await using var db=fixture.OpenContext();
        await using var tx=await db.Database.BeginTransactionAsync();
        var catalog=new CatalogService(db);
        var ali=await db.Employees.SingleAsync(e=>e.DisplayName=="Ali Demir");
        Assert.NotNull(await catalog.SetStaffState(ali.Id,WorkState.Break," "));
        Assert.Null(await catalog.SetStaffState(ali.Id,WorkState.Paused,"Eğitim"));
        var planner=new PlanningService(db,catalog);
        var plan=await planner.Calculate(new(2026,12,28));
        Assert.DoesNotContain(plan.Staff,p=>p.Id==ali.Id);
        Assert.Null(await catalog.SetStaffState(ali.Id,WorkState.Active,null));
        Assert.Null(ali.StateReason);
    }

    [Fact]
    public async Task StartDateLimitsBothSchedulesAndShortHorizon()
    {
        await using var db=fixture.OpenContext();
        var planner=new PlanningService(db,new CatalogService(db));
        var start=new DateOnly(2026,12,28);
        var week=await planner.Calculate(start);
        var day=await planner.Calculate(start,horizon:1);
        Assert.All(day.Slots,s=>Assert.Equal(start,s.Day));
        Assert.Contains(week.Orders,o=>o.StartOn>start && o.State!=WorkState.Paused);
        foreach(var slot in week.Slots.Concat(week.ArrivalSlots!).Concat(day.Slots))
        {
            var order=week.Orders.Single(o=>o.Code==slot.Order);
            Assert.True(slot.Day>=order.StartOn);
            Assert.NotEqual(WorkState.Paused,order.State);
        }
    }
}
