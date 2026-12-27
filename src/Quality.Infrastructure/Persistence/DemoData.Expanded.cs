using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    // Bu kayıtlar tamamen kurgusaldır; görüntü veya model tahmini içermez.
    private static async Task SeedExpandedAsync(QualityDbContext db, CancellationToken cancellationToken)
    {
        var original = await db.WorkOrders.Include(x => x.ProductModel)
            .SingleAsync(x => x.Code == "IE-0001", cancellationToken);
        var ali = await db.Employees.SingleAsync(x => x.Code == "P01", cancellationToken);
        var fatma = await db.Employees.SingleAsync(x => x.Code == "P02", cancellationToken);
        ali.DisplayName = "Ali Demir";
        fatma.DisplayName = "Fatma Durmaz";
        if (string.IsNullOrWhiteSpace(original.CustomerName))
        {
            original.CustomerName = "Marmara Giyim";
            original.OrderNumber = "SP-2026-001";
            original.ReceivedOn = new DateOnly(2026, 12, 18);
            original.DueOn = new DateOnly(2026, 12, 29);
        }

        // Genişletme tek SaveChanges ile yazılır: bu emir varsa bütün graf zaten kaydedilmiştir.
        if (await db.WorkOrders.AnyAsync(x => x.Code == "IE-0002", cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var line1 = await db.ProductionLines.SingleAsync(x => x.Code == "H01", cancellationToken);
        var machine1 = await db.Machines.SingleAsync(x => x.Code == "MK-01", cancellationToken);
        var stain = await db.DefectTypes.SingleAsync(x => x.Code == "LEKE", cancellationToken);
        var hole = await db.DefectTypes.SingleAsync(x => x.Code == "DELIK", cancellationToken);
        var line2 = new ProductionLine { Code = "H02", Name = "Hat 02" };
        var line3 = new ProductionLine { Code = "H03", Name = "Hat 03" };
        var machine2 = new Machine { Code = "MK-02", Type = "Kumaş kontrol masası" };
        var machine3 = new Machine { Code = "MK-03", Type = "Kumaş kontrol masası" };
        var employees = new[]
        {
            ali, fatma,
            new Employee { Code = "P03", DisplayName = "Ayşe Yılmaz", JobTitle = "Operatör" },
            new Employee { Code = "P04", DisplayName = "Mehmet Kaya", JobTitle = "Operatör" },
            new Employee { Code = "P05", DisplayName = "Elif Çelik", JobTitle = "Operatör" },
            new Employee { Code = "P06", DisplayName = "Can Yıldız", JobTitle = "Operatör" }
        };
        var thread = new DefectType { Code = "IPLIK", Name = "İplik hatası" };
        var weave = new DefectType { Code = "DOKUMA", Name = "Dokuma hatası" };
        var defects = new[] { stain, hole, thread, weave };
        var slim = new ProductModel { Code = "PT-02", Name = "Dar kesim pantolon", MinutesPerSet = 9 };
        var comfort = new ProductModel { Code = "PT-03", Name = "Rahat kesim pantolon", MinutesPerSet = 11 };
        var lot2 = new FabricLot { Code = "KM-043", Description = "Lacivert dokuma" };
        var lot3 = new FabricLot { Code = "KM-044", Description = "Siyah dokuma" };
        var lot4 = new FabricLot { Code = "KM-045", Description = "Bej dokuma" };
        var lines = new[] { line1, line2, line3 };
        var machines = new[] { machine1, machine2, machine3 };

        WorkOrder Order(string code, string customer, string number, ProductModel model, FabricLot lot,
            ProductionLine line, int quantity, int receivedDay, DateOnly due, bool priority = false) => new()
        {
            Code = code, CustomerName = customer, OrderNumber = number, ProductModel = model,
            FabricLot = lot, ProductionLine = line, PlannedQuantity = quantity,
            InspectionArea = "Ön panel kumaşı", ReceivedOn = new DateOnly(2026, 12, receivedDay),
            DueOn = due, IsPriority = priority
        };
        var orders = new[]
        {
            Order("IE-0002", "Ege Tekstil", "SP-2026-002", slim, lot2, line1, 300, 18, new(2026, 12, 28), true),
            Order("IE-0003", "Anadolu Konfeksiyon", "SP-2026-003", comfort, lot3, line2, 300, 19, new(2026, 12, 30)),
            Order("IE-0004", "Mavi Çizgi Giyim", "SP-2026-004", original.ProductModel, lot4, line3, 300, 20, new(2027, 1, 2)),
            Order("IE-0005", "Ege Tekstil", "SP-2026-005", comfort, lot3, line1, 90, 22, new(2026, 12, 28), true),
            Order("IE-0006", "Marmara Giyim", "SP-2026-006", slim, lot4, line2, 110, 23, new(2026, 12, 29)),
            Order("IE-0007", "Anadolu Konfeksiyon", "SP-2026-007", original.ProductModel, lot2, line3, 130, 24, new(2027, 1, 4)),
            Order("IE-0008", "Mavi Çizgi Giyim", "SP-2026-008", comfort, lot4, line2, 80, 25, new(2027, 1, 3))
        };
        db.WorkOrders.AddRange(orders);

        // İlk günün özgün vardiyaları korunur ve diğer hatlar aynı vardiya örneğine bağlanır.
        var originalAssignments = await db.Assignments.Include(x => x.Shift)
            .Where(x => x.MachineId == machine1.Id && x.StartsAt >= new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc)
                && x.StartsAt < new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc))
            .OrderBy(x => x.StartsAt).ToListAsync(cancellationToken);
        var serial = 1000;
        for (var day = 22; day <= 26; day++)
        for (var shiftIndex = 0; shiftIndex < 2; shiftIndex++)
        {
            var start = new DateTime(2026, 12, day, 5 + 8 * shiftIndex, 0, 0, DateTimeKind.Utc);
            var shift = day == 24 && originalAssignments.Count == 2
                ? originalAssignments[shiftIndex].Shift
                : new Shift { Name = shiftIndex == 0 ? "Sabah" : "Akşam", StartsAt = start, EndsAt = start.AddHours(8) };
            for (var lineIndex = 0; lineIndex < 3; lineIndex++)
            {
                if (day == 24 && lineIndex == 0) continue;
                var employeeIndex = lineIndex * 2 + ((day + shiftIndex) % 2);
                var assignment = new Assignment
                {
                    ProductionLine = lines[lineIndex], Machine = machines[lineIndex], Employee = employees[employeeIndex],
                    Shift = shift, StartsAt = start, EndsAt = start.AddHours(8)
                };
                db.Assignments.Add(assignment);
                var unitCount = 14 + (employeeIndex * 2 + day + shiftIndex) % 9;
                for (var item = 0; item < unitCount; item++)
                {
                    serial++;
                    var time = start.AddMinutes(12 + item * 20);
                    var unit = new ProductionUnit { SerialNumber = $"SET-{serial:0000}", ProducedAt = time };
                    orders[lineIndex].Units.Add(unit);
                    var run = new OperationRun { Assignment = assignment, OperationType = "Kumaş kontrolü", PerformedAt = time };
                    unit.Operations.Add(run);
                    var inspection = new Inspection { Sequence = 1, Area = "Ön panel kumaşı", InspectedAt = time.AddMinutes(1) };
                    run.Inspections.Add(inspection);
                    if (serial % 29 == 0) continue;
                    var decision = serial % 19 == 0 ? Decision.Hold : serial % 11 == 0 ? Decision.Rework : Decision.Accept;
                    var review = RecordReview(db, inspection, decision);
                    if (decision == Decision.Accept) continue;
                    review.Reason = "Ön panelde kumaş kusuru";
                    review.Defects.Add(new ConfirmedDefect { DefectType = defects[serial % defects.Length] });
                    if (decision != Decision.Rework) continue;
                    var repair = new Rework { OpenedAt = time.AddMinutes(3) };
                    review.Rework = repair;
                    if (serial % 2 != 0) continue;
                    repair.ActionTaken = "Ön panel değiştirildi";
                    repair.CompletedAt = time.AddMinutes(6);
                    var followUp = new Inspection
                    {
                        Sequence = 2, Area = inspection.Area, InspectedAt = time.AddMinutes(7), PreviousRework = repair
                    };
                    run.Inspections.Add(followUp);
                    RecordReview(db, followUp, Decision.Accept);
                }
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
