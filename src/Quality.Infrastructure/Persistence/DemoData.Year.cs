using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    // Bağımsız kurgusal geçmiş: mevcut emirler ve kullanıcı kayıtları değiştirilmez.
    public static async Task SeedYearAsync(QualityDbContext db, CancellationToken token = default)
    {
        string[] productCodes = ["PT-01", "PT-02", "PT-03", "HB-CH04", "HB-CH05", "HB-LN06", "HB-DN07", "HB-WL08", "HB-CR09", "HB-LN10", "HB-WL11", "HB-JG12", "HB-TR13", "HB-CG14", "HB-DN15", "HB-WL16"];
        string[] lotCodes = ["KM-042", "KM-043", "KM-044", "KM-045"];
        var products = await db.ProductModels.Where(x => productCodes.Contains(x.Code)).OrderBy(x => x.Code).ToArrayAsync(token);
        var lots = await db.FabricLots.Where(x => lotCodes.Contains(x.Code)).OrderBy(x => x.Code).ToArrayAsync(token);
        var lines = await db.ProductionLines.Where(x => x.Code == "H01" || x.Code == "H02" || x.Code == "H03")
            .OrderBy(x => x.Code).ToArrayAsync(token);
        var machines = await db.Machines.Where(x => x.Code == "MK-01" || x.Code == "MK-02" || x.Code == "MK-03")
            .OrderBy(x => x.Code).ToArrayAsync(token);
        var employees = await db.Employees.Where(x => x.Code == "P01" || x.Code == "P02" || x.Code == "P03"
                || x.Code == "P04" || x.Code == "P05" || x.Code == "P06")
            .OrderBy(x => x.Code).ToArrayAsync(token);
        var defects = await db.DefectTypes.OrderBy(x => x.Code).ToArrayAsync(token);
        if (products.Length != 16 || lots.Length != 4 || lines.Length != 3 || machines.Length != 3 || employees.Length != 6 || defects.Length == 0)
            throw new InvalidOperationException("Yıllık demo için temel örnek kayıtlar eksik.");

        // Çakışan isim veya atama varsa ilgili gün atlanır; var olan kayıt sahipliği varsayılmaz.
        var existingCodes = (await db.WorkOrders.Where(x => x.Code.StartsWith("YIL-2026-"))
            .Select(x => x.Code).ToArrayAsync(token)).ToHashSet();
        var existingNumbers = (await db.WorkOrders.Where(x => x.OrderNumber != null && x.OrderNumber.StartsWith("YIL-SP-2026-"))
            .Select(x => x.OrderNumber!).ToArrayAsync(token)).ToHashSet();
        var existingSerials = (await db.ProductionUnits.Where(x => x.SerialNumber.StartsWith("YIL-2026-"))
            .Select(x => x.SerialNumber).ToArrayAsync(token)).ToHashSet();
        var from = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        var until = new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);
        var occupied = await db.Assignments.Where(x => x.StartsAt < until && x.EndsAt > from)
            .Select(x => new { x.MachineId, x.EmployeeId, x.StartsAt, x.EndsAt }).ToArrayAsync(token);
        string[] destinations = ["Almanya · Dağıtım merkezi", "Fransa · Dağıtım merkezi", "Hollanda · Dağıtım merkezi", "İtalya · Dağıtım merkezi"];

        for (var week = 0; week < 50; week++)
        for (var day = 0; day < 2; day++)
        {
            var index = week * 2 + day;
            var morning = index % 2 == 0;
            var start = from.AddDays(week * 7 + day * 2).AddHours(3).AddMinutes(morning ? 0 : 495);
            var end = start.AddMinutes(morning ? 495 : 600);
            var variation = (index % 50 * 7 % 13) - 6;
            var quantity = 30 + (index < 50 ? variation : -variation);
            var code = $"YIL-2026-{index + 1:000}";
            var number = $"YIL-SP-2026-{index + 1:000}";
            if (existingCodes.Contains(code) || existingNumbers.Contains(number)
                || Enumerable.Range(1, quantity).Any(n => existingSerials.Contains($"YIL-2026-{index + 1:000}-{n:00}"))) continue;
            var resource = Enumerable.Range(0, 3).Select(offset => (index + offset) % 3)
                .FirstOrDefault(i => !occupied.Any(a => (a.MachineId == machines[i].Id || a.EmployeeId == employees[i * 2 + (index / 3) % 2].Id)
                    && a.StartsAt < end && a.EndsAt > start), -1);
            if (resource < 0) continue;
            var date = DateOnly.FromDateTime(start);
            var shift = new Shift { Name = morning ? "Sabah" : "Akşam", StartsAt = start, EndsAt = end };
            var assignment = new Assignment
            {
                ProductionLine = lines[resource], Machine = machines[resource], Employee = employees[resource * 2 + (index / 3) % 2],
                Shift = shift, StartsAt = start, EndsAt = end
            };
            var order = new WorkOrder
            {
                Code = code, OrderNumber = number, CustomerName = destinations[index % destinations.Length],
                ProductModel = products[index % products.Length], FabricLot = lots[index % lots.Length], ProductionLine = lines[resource],
                PlannedQuantity = quantity, InspectionArea = "Ön panel kumaşı", ReceivedOn = date.AddDays(-4),
                StartOn = date, DueOn = date.AddDays(3), State = "Tamamlandı"
            };
            for (var n = 1; n <= quantity; n++)
            {
                var at = start.AddMinutes(10 + (n - 1) * 13);
                var unit = new ProductionUnit { SerialNumber = $"YIL-2026-{index + 1:000}-{n:00}", ProducedAt = at };
                var run = new OperationRun { Assignment = assignment, OperationType = "Kumaş kontrolü", PerformedAt = at };
                var inspection = new Inspection { Sequence = 1, Area = order.InspectionArea, InspectedAt = at.AddMinutes(1) };
                unit.Operations.Add(run);
                run.Inspections.Add(inspection);
                order.Units.Add(unit);
                if ((index * 30 + n) % 13 == 0)
                {
                    var review = RecordReview(db, inspection, Decision.Rework);
                    review.Reason = "Ön panelde kumaş kusuru";
                    review.Defects.Add(new ConfirmedDefect { DefectType = defects[(index + n) % defects.Length] });
                    var repair = new Rework { OpenedAt = at.AddMinutes(3), CompletedAt = at.AddMinutes(6), ActionTaken = "Ön panel değiştirildi" };
                    review.Rework = repair;
                    var followUp = new Inspection { Sequence = 2, Area = order.InspectionArea, InspectedAt = at.AddMinutes(7), PreviousRework = repair };
                    run.Inspections.Add(followUp);
                    RecordReview(db, followUp, Decision.Accept);
                }
                else RecordReview(db, inspection, Decision.Accept);
            }
            db.WorkOrders.Add(order);
        }
        await db.SaveChangesAsync(token);
    }
}
