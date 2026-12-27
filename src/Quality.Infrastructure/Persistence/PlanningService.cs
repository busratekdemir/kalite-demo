using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Domain.Production;

namespace Quality.Infrastructure.Persistence;

public sealed class PlanningService(QualityDbContext db, CatalogService catalog)
{
    public async Task<Schedule> Calculate(DateOnly start, DateTime? availableFromUtc = null, int horizon=Scheduler.Days,bool alternate=false)
    {
        // Standart süreler kumaş kontrolü içindir. Sonraki işlemler kapasiteyi artırmaz.
        var controls = db.OperationRuns.Where(r=>r.OperationType=="Kumaş kontrolü");
        var staff = await db.Employees.Where(e=>e.State!=WorkState.Paused && controls.Any(r=>r.Assignment.EmployeeId==e.Id)).OrderBy(x => x.Id).Select(x => new Operator(x.Id,x.DisplayName)).ToArrayAsync();
        var from = TimeZoneInfo.ConvertTimeToUtc(start.ToDateTime(TimeOnly.MinValue), ProductionReport.Zone);
        var equipment = await db.Assignments.Where(a => a.Machine.IsActive && a.EndsAt <= from
            && controls.Any(r=>r.AssignmentId == a.Id))
            .OrderByDescending(a => a.EndsAt).ThenByDescending(a => a.Id)
            .Select(a => new Equipment(a.MachineId,a.Machine.Code,a.ProductionLineId,a.ProductionLine.Name)).ToArrayAsync();
        var history = await db.Assignments.Select(a => new Allocation(a.MachineId,a.EmployeeId,a.StartsAt,a.EndsAt)).ToArrayAsync();
        return Scheduler.Build(start, await catalog.Orders(), equipment.DistinctBy(x => x.Id).ToArray(), staff, history, availableFromUtc,horizon,alternate);
    }

    public static string Stamp(Schedule plan,DateTime? previous)
    {
        var bytes=JsonSerializer.SerializeToUtf8Bytes(new {plan,previous});
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }

    public async Task<bool> Approve(DateOnly start,int horizon,bool alternate,bool arrival,string stamp,DateTime now)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("""LOCK TABLE "Plans" IN SHARE ROW EXCLUSIVE MODE""");
        var (_,previous)=await Latest();
        var plan=await Calculate(start,now,horizon,alternate);
        if(plan.Scheduled==0 || Stamp(plan with {ByArrival=arrival},previous)!=stamp) return false;
        db.Plans.Add(new PlanSnapshot { StartDay=start,CreatedAt=now,
            Schedule=JsonSerializer.Serialize(plan with {ByArrival=arrival}) });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<(Schedule? Plan, DateTime? Created)> Latest()
    {
        var row = await db.Plans.OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if(row==null) return (null,null);
        var plan=JsonSerializer.Deserialize<Schedule>(row.Schedule);
        return plan?.Revision==3 ? (plan,row.CreatedAt) : (null,null);
    }
}
