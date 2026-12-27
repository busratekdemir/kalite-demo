using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Infrastructure.Persistence;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class OperationsTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Catalog_CreatesEditsAndGuardsLinkedRecords()
    {
        await using var db = fixture.OpenContext();
        await using var tx = await db.Database.BeginTransactionAsync();
        var catalog = new CatalogService(db);
        var model = new ProductInput { Code="TEST-PT", Name="Keten pantolon" };
        Assert.Null(await catalog.SaveProduct(model));
        Assert.NotNull(await catalog.SaveProduct(model));
        model.Id = (await catalog.Products()).Single(x=>x.Code==model.Code).Id;
        model.MinutesPerSet = 14;
        Assert.Null(await catalog.SaveProduct(model));
        Assert.Equal(14, (await catalog.Product(model.Id))!.MinutesPerSet);
        var source = (await catalog.Orders()).Single(o=>o.Code=="IE-0001");
        var input = (await catalog.Order(source.Id))!;
        Assert.NotNull(await catalog.Delete(input.Id,false));
        input.PlannedQuantity = 9;
        Assert.NotNull(await catalog.SaveOrder(input));
        input.PlannedQuantity = 100;
        input.ProductModelId = model.Id;
        Assert.NotNull(await catalog.SaveOrder(input));
        input.Id=0;
        input.Code="TEST-WO";
        input.OrderNumber="TEST-SP";
        Assert.Null(await catalog.SaveOrder(input));
        Assert.NotNull(await catalog.SaveOrder(input));
        Assert.NotNull(await catalog.Delete(model.Id,true));
        input.Id=(await catalog.Orders()).Single(o=>o.Code==input.Code).Id;
        input.DueOn=input.DueOn.AddDays(2);
        Assert.Null(await catalog.SaveOrder(input));
        Assert.Equal(input.DueOn,(await catalog.Order(input.Id))!.DueOn);
        Assert.Null(await catalog.Delete(input.Id,false));
        Assert.Null(await catalog.Delete(model.Id,true));
    }

    [Fact]
    public async Task StaffUsesMachineAndTimeWindow_NotRepeatChecks()
    {
        await using var db = fixture.OpenContext();
        var comparison = new ComparisonService(db);
        var all = await comparison.Read(null,null,null,includeProduction:true);
        Assert.Equal(9,all.Staff.Length);
        Assert.Equal(6,all.Equipment.Length);
        Assert.Equal(534,all.Total);
        Assert.Equal(45,all.Staff.Sum(p=>p.History.Length));
        Assert.Equal(3,all.Staff.Single(x=>x.Name=="Deniz Aydın").History.Select(w=>w.MachineId).Distinct().Count());
        Assert.All(all.Equipment.Skip(3),m=>Assert.Null(m.FirstPass));
        var sample = await comparison.Read(all.Machines[0].Id,new(2026,12,24),new(2026,12,24));
        Assert.Equal(6,sample.Machines.Length);
        Assert.Equal(["Ali Demir","Fatma Durmaz"],sample.Staff.Select(x=>x.Name));
        Assert.Equal(10,sample.Staff.Sum(s=>s.Sets));
        Assert.Equal(9,sample.Staff.Sum(s=>s.FirstReviews));
        Assert.Equal(3,sample.Staff.Sum(s=>s.Defects));
        var other = await comparison.Read(sample.Machines[2].Id,null,null);
        Assert.Equal(196,other.Staff.Sum(x=>x.Sets));
        Assert.DoesNotContain(other.Staff,p=>p.Name=="Ali Demir");
    }

    [Fact]
    public async Task PlanRoundTripsWithoutChangingRecordedWork()
    {
        await using var db = fixture.OpenContext();
        var count = await db.Assignments.CountAsync();
        var planner = new PlanningService(db,new CatalogService(db));
        var start=new DateOnly(2026,12,28);
        var preview=await planner.Calculate(start);
        var now=new DateTime(2026,12,27,12,0,0,DateTimeKind.Utc);
        var stamp=PlanningService.Stamp(preview,null);
        Assert.False(await planner.Approve(start,7,false,false,"stale",now));
        Assert.True(await planner.Approve(start,7,false,false,stamp,now));
        Assert.False(await planner.Approve(start,7,false,false,stamp,now));
        db.ChangeTracker.Clear();
        var (result, _) = await planner.Latest();
        Assert.NotNull(result);
        Assert.Equal(6,result.People);
        Assert.Equal(766,result.Scheduled);
        Assert.Equal(130,result.Unscheduled);
        Assert.DoesNotContain(result.Slots,s=>s.Order=="IE-0007");
        Assert.True(result.Late>0);
        Assert.True(result.FifoLate>result.Late);
        Assert.NotNull(result.ArrivalSlots);
        Assert.Equal(result.FifoLate,result.Orders.Sum(o=>Scheduler.LateUnits(o,result.ArrivalSlots,result.Start)));
        var midday=await planner.Calculate(result.Start,new DateTime(2026,12,28,9,0,0,DateTimeKind.Utc));
        Assert.DoesNotContain(midday.Slots,s=>s.Day==result.Start && s.Shift==0);
        Assert.Equal(count, await db.Assignments.CountAsync());
        await db.Plans.Where(x=>x.CreatedAt==now).ExecuteDeleteAsync();
        foreach (var personDay in result.Slots.GroupBy(x=>(x.EmployeeId,x.Day)))
            Assert.Single(personDay.Select(x=>(x.Shift,x.Machine)).Distinct());
        foreach (var group in result.Slots.GroupBy(x=>(x.Machine,x.Day,x.Shift)))
        {
            Assert.InRange(group.Sum(x=>x.Minutes),1,Scheduler.Length(group.Key.Shift));
            Assert.Single(group.Select(x=>x.EmployeeId).Distinct());
            var end=0;
            foreach(var slot in group) { Assert.Equal(end,slot.StartMinute); end+=slot.Minutes; }
        }
    }

    [Fact]
    public async Task MutationRequiresAntiforgeryToken()
    {
        using var client=fixture.Factory.CreateClient();
        var response=await client.PostAsync("/Operations/Approve",new FormUrlEncodedContent([]));
        Assert.Equal(System.Net.HttpStatusCode.BadRequest,response.StatusCode);
    }
}

public class SchedulingTests
{
    [Fact]
    public void PriorityRemainingQuantityBookedResourcesAndMissingExperience()
    {
        DateOnly start=new(2026,12,28);
        var morning=new DateTime(2026,12,28,3,0,0,DateTimeKind.Utc);
        OrderRow first=new(1,"A","1","Firma","Model","Hat",start,start,false,4,1,210,1);
        var result=Scheduler.Build(start,[
            first,first with { Id=2,Code="B",Priority=true,Produced=3 },
            first with { Id=3,Code="C",LineId=2 },first with { Id=4,Code="D",Produced=4 }],
            [new(1,"M1",1,"Hat"),new(2,"M2",2,"Hat 2")],[new(1,"Ali"),new(2,"Elif"),new(3,"Can")],
            [new(1,1,morning.AddDays(-2),morning.AddDays(-1)),new(1,2,morning.AddDays(-3),morning.AddDays(-2)),
             new(1,1,morning,morning.AddMinutes(495))]);
        Assert.Equal(("B",1,2L),(result.Slots[0].Order,result.Slots[0].Shift,result.Slots[0].EmployeeId));
        Assert.Equal(4,result.Scheduled);
        Assert.Equal(3,result.Unscheduled);
        Assert.DoesNotContain(result.Slots,s=>s.EmployeeId==3 || s.Machine=="M2");
        Assert.DoesNotContain(result.Orders,o=>o.Code=="D");
    }
}
