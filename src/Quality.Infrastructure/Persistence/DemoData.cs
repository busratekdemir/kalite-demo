using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    public static async Task SeedAsync(QualityDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.WorkOrders.AnyAsync(o => o.Code == "IE-0001", cancellationToken))
        {
            await SeedOriginalAsync(db, cancellationToken);
        }

        await SeedExpandedAsync(db, cancellationToken);
        await SeedStationsAsync(db, cancellationToken);
        await SeedManagerAsync(db,cancellationToken);
        await SeedRequestsAsync(db,cancellationToken);
        await SeedYearAsync(db,cancellationToken);
    }

    private static async Task SeedOriginalAsync(QualityDbContext db, CancellationToken cancellationToken)
    {
        var line = new ProductionLine { Code = "H01", Name = "Hat 01" };
        var machine = new Machine { Code = "MK-01", Type = "Kumaş kontrol masası" };
        var order = new WorkOrder
        {
            Code = "IE-0001",
            ProductModel = new ProductModel { Code = "PT-01", Name = "Klasik pantolon" },
            FabricLot = new FabricLot { Code = "KM-042", Description = "Gri dokuma" },
            ProductionLine = line,
            PlannedQuantity = 120,
            InspectionArea = "Ön panel kumaşı"
        };

        // 05.00 UTC, İzmir'de 08.00. Vardiyalar tam sınırda birbirine devredilir.
        var start = new DateTime(2026, 12, 24, 5, 0, 0, DateTimeKind.Utc);
        Assignment Assign(string name, string code, DateTime from) => new()
        {
            ProductionLine = line, Machine = machine,
            Employee = new Employee { Code = code, DisplayName = code == "P01" ? "Ali Demir" : "Fatma Durmaz", JobTitle = "Operatör" },
            Shift = new Shift { Name = name, StartsAt = from, EndsAt = from.AddHours(8) },
            StartsAt = from, EndsAt = from.AddHours(8)
        };
        var morning = Assign("Sabah", "P01", start);
        var evening = Assign("Akşam", "P02", start.AddHours(8));
        var stain = new DefectType { Code = "LEKE", Name = "Leke" };
        var hole = new DefectType { Code = "DELIK", Name = "Delik" };

        for (var i = 1; i <= 10; i++)
        {
            var assignment = i <= 5 ? morning : evening;
            var time = assignment.StartsAt.AddMinutes(10 * ((i - 1) % 5 + 1));
            var unit = new ProductionUnit { SerialNumber = $"SET-{i:0000}", ProducedAt = time };
            order.Units.Add(unit);
            var run = new OperationRun
            {
                Assignment = assignment, PerformedAt = time, OperationType = "Kumaş kontrolü"
            };
            unit.Operations.Add(run);

            Inspection Inspect(int sequence, DateTime at) => new()
            {
                Sequence = sequence, Area = order.InspectionArea, InspectedAt = at
            };
            var first = Inspect(1, time.AddMinutes(1));
            run.Inspections.Add(first);
            if (i == 10) continue; // Son ürün karar bekliyor.

            var review = RecordReview(db, first, i <= 7 ? Decision.Accept : Decision.Rework);
            if (i <= 7) continue;

            review.Reason = "Ön panelde kumaş kusuru";
            review.Defects.Add(new ConfirmedDefect { DefectType = stain });
            if (i == 9) review.Defects.Add(new ConfirmedDefect { DefectType = hole });
            var repair = new Rework { OpenedAt = time.AddMinutes(3) };
            review.Rework = repair;
            if (i == 8)
            {
                repair.ActionTaken = "Ön panel değiştirildi";
                repair.CompletedAt = time.AddMinutes(6);
                var followUp = Inspect(2, time.AddMinutes(7));
                followUp.PreviousRework = repair;
                run.Inspections.Add(followUp);
                RecordReview(db, followUp, Decision.Accept);
            }
        }

        db.WorkOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Review RecordReview(QualityDbContext db, Inspection inspection, Decision decision)
    {
        var review = new Review
        {
            ReviewerKey = "demo-kalite", Decision = decision,
            ReviewedAt = inspection.InspectedAt.AddMinutes(1)
        };
        inspection.Review = review;
        db.AuditEvents.Add(new AuditEvent
        {
            Inspection = inspection, ActorKey = review.ReviewerKey,
            Action = decision.ToString(), OccurredAt = review.ReviewedAt
        });
        return review;
    }
}
