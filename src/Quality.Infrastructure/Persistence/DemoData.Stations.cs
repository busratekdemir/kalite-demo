using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    // İkinci hattın sabah kabul edilen setleri, akşam sırayla üç işlemden geçer.
    private static async Task SeedStationsAsync(QualityDbContext db, CancellationToken token)
    {
        if (await db.Machines.AnyAsync(m => m.Code == "MK-04", token)) return;
        var machines = new[] { "Otomatik kesim", "Düz dikiş", "Buharlı ütü" }
            .Select((type,i) => new Machine { Code=$"MK-0{i+4}", Type=type }).ToArray();
        var staff = new[] { "Deniz Aydın", "İrem Şahin", "Murat Koç" }
            .Select((name,i) => new Employee { Code=$"P0{i+7}", DisplayName=name, JobTitle="Üretim operatörü" }).ToArray();
        string[] operations = ["Kesim", "Dikiş", "Ütü"];
        var lineId = await db.ProductionLines.Where(x => x.Code=="H02").Select(x=>x.Id).SingleAsync(token);
        for (int day = 22; day <= 26; day++)
        {
            var start = new DateTime(2026,12,day,13,0,0,DateTimeKind.Utc);
            var shift = await db.Shifts.SingleAsync(s => s.StartsAt == start, token);
            var units = await db.OperationRuns.Where(r => r.ProductionUnit.WorkOrder.Code=="IE-0003"
                && r.OperationType=="Kumaş kontrolü" && r.PerformedAt >= start.AddHours(-8) && r.PerformedAt < start
                && r.Inspections.OrderByDescending(i=>i.Sequence).Select(i=>(Decision?)i.Review!.Decision)
                    .FirstOrDefault()==Decision.Accept)
                .OrderBy(r=>r.PerformedAt).Select(r=>r.ProductionUnitId).ToArrayAsync(token);
            for (int step = 0; step < machines.Length; step++)
            {
                var assignment = new Assignment
                {
                    Machine=machines[step], Employee=staff[(day+step)%3], Shift=shift, ProductionLineId=lineId,
                    StartsAt=start, EndsAt=shift.EndsAt
                };
                db.Assignments.Add(assignment);
                for (int n=0; n < units.Length-step; n++)
                    db.OperationRuns.Add(new OperationRun
                    {
                        Assignment=assignment, ProductionUnitId=units[n], OperationType=operations[step],
                        PerformedAt=start.AddMinutes(10+n*18+step*25)
                    });
            }
        }
        await db.SaveChangesAsync(token);
    }
}
