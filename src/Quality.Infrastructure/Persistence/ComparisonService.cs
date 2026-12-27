using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public sealed class ComparisonService(QualityDbContext db)
{
    private static DateTime Utc(DateOnly date) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), ProductionReport.Zone);

    public async Task<Comparison> Read(long? machineId, DateOnly? from, DateOnly? to,
        long? personId = null, bool includeProduction = false)
    {
        var machines = await db.Machines.OrderBy(m=>m.Code).Select(m=>new {m.Id,m.Code,m.Type}).ToArrayAsync();
        var staff = await db.Employees.OrderBy(p=>p.DisplayName).Select(p=>new {p.Id,Label=p.DisplayName,p.State,p.StateReason}).ToArrayAsync();
        var last = await db.Assignments.MaxAsync(a=>(DateTime?)a.StartsAt);
        var end = to ?? DateOnly.FromDateTime(ProductionReport.Local(last ?? DateTime.UtcNow));
        var start = from ?? end.AddDays(-((int)end.DayOfWeek+6)%7);
        if(to==null) end=start.AddDays(6);
        var lower = Utc(start);
        var upper = Utc(end.AddDays(1));
        var assignments = db.Assignments.Where(a=>a.StartsAt >= lower && a.StartsAt < upper);
        if (machineId.HasValue) assignments = assignments.Where(a=>a.MachineId == machineId);
        if (personId.HasValue) assignments = assignments.Where(a=>a.EmployeeId == personId);
        var rows = await assignments.OrderByDescending(a=>a.StartsAt).Select(a=>new
        {
            a.Id,a.EmployeeId,a.Employee.DisplayName,a.MachineId,a.Machine.Code,a.Machine.Type,
            Line=a.ProductionLine.Name,Shift=a.Shift.Name,a.StartsAt,a.EndsAt
        }).ToArrayAsync();
        // Tekrar kontrolleri aynı operasyona bağlıdır. Her işlem bir kez sayılır.
        var runs = await db.OperationRuns.Where(r=>assignments.Any(a=>a.Id==r.AssignmentId))
            .Select(r=>new {
                r.AssignmentId,r.OperationType,r.ProductionUnit.WorkOrder.Code,
                Product=r.ProductionUnit.WorkOrder.ProductModel.Name,
                First=r.Inspections.Where(i=>i.Sequence==1).Select(i=>(Decision?)i.Review!.Decision).FirstOrDefault(),
                Defects=r.Inspections.SelectMany(i=>i.Review!.Defects).Count()
            }).ToArrayAsync();
        var jobs = runs.ToLookup(r=>r.AssignmentId);
        var history = rows.Select(a=>new ShiftWork(a.Id,a.EmployeeId,a.DisplayName,a.MachineId,a.Code,a.Type,
            a.Line,a.Shift,a.StartsAt,a.EndsAt,jobs[a.Id].GroupBy(r=>(r.OperationType,r.Code,r.Product))
                .Select(g=>new TaskCount(g.Key.OperationType,g.Key.Code,g.Key.Product,g.Count(),
                    g.Count(r=>r.First!=null),g.Count(r=>r.First==Decision.Accept),g.Sum(r=>r.Defects))).ToArray())).ToArray();
        var people = staff.Where(p=>personId==null || p.Id==personId)
            .Select(p=>new Efficiency(p.Id,p.Label,"",history.Where(h=>h.EmployeeId==p.Id).ToArray()){State=p.State,Reason=p.StateReason})
            .Where(p=>machineId==null || p.History.Length>0).ToArray();
        var equipment = machines.Where(m=>machineId==null || m.Id==machineId)
            .Select(m=>new Efficiency(m.Id,m.Code,m.Type,history.Where(h=>h.MachineId==m.Id).ToArray()))
            .Where(m=>personId==null || m.History.Length>0).ToArray();
        return new(machines.Select(m=>new Choice(m.Id,m.Code+" · "+m.Type)).ToArray(),staff.Select(p=>new Choice(p.Id,p.Label)).ToArray(),machineId,personId,
            start,end,people,equipment,includeProduction ? await Production(start,end) : []);
    }

    private async Task<DayCount[]> Production(DateOnly start, DateOnly end)
    {
        var from=Utc(start).AddMinutes(15);
        var until=Utc(end.AddDays(1)).AddMinutes(15);
        var units=await db.ProductionUnits.Where(u=>u.ProducedAt>=from && u.ProducedAt<until)
            .Select(u=>new {
                u.ProducedAt,u.WorkOrder.Code,Product=u.WorkOrder.ProductModel.Name,
                Last=u.Operations.Where(o=>o.OperationType=="Kumaş kontrolü").SelectMany(o=>o.Inspections)
                    .OrderByDescending(i=>i.Sequence).Select(i=>(Decision?)i.Review!.Decision).FirstOrDefault()
            }).ToArrayAsync();
        var groups=units.ToLookup(u=>DateOnly.FromDateTime(ProductionReport.Local(u.ProducedAt).AddMinutes(-15)));
        return Enumerable.Range(0,end.DayNumber-start.DayNumber+1).Select(i=>{
            var date=start.AddDays(i);
            var orders=groups[date].GroupBy(x=>(x.Code,x.Product)).OrderBy(g=>g.Key.Code);
            return new DayCount(date,orders.Select(group=>new OrderCount(group.Key.Code,group.Key.Product,
                group.Count(),group.Count(x=>x.Last==Decision.Accept),group.Count(x=>x.Last==null),
                group.Count(x=>x.Last==Decision.Rework),group.Count(x=>x.Last==Decision.Hold))).ToArray());
        }).ToArray();
    }
}
