using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;

namespace Quality.Infrastructure.Persistence;

public sealed class WorkOrderReader(QualityDbContext db) : IWorkOrderReader
{
    public async Task<ProductionReport?> ReadAsync(string code, DateOnly? day, string? shift, CancellationToken token)
    {
        var orders = await db.WorkOrders.AsNoTracking().OrderBy(o => o.Code)
            .Select(o => new WorkOrderSummary(o.Code, o.ProductModel.Name, o.PlannedQuantity, o.Units.Count,
                o.ProductionLine.Name, o.FabricLot.Code, o.InspectionArea)).ToArrayAsync(token);
        var order = orders.SingleOrDefault(o => o.Code == code);
        if (order is null) return null;

        var source = db.ProductionUnits.AsNoTracking().Where(u => u.WorkOrder.Code == code);
        var latest = await source.MaxAsync(u => (DateTime?)u.ProducedAt, token);
        var latestDay = DateOnly.FromDateTime(ProductionReport.Local(latest ?? DateTime.UtcNow).AddMinutes(-15));
        var selected = day ?? latestDay;
        var from = TimeZoneInfo.ConvertTimeToUtc(selected.ToDateTime(TimeOnly.MinValue), ProductionReport.Zone);
        var until = TimeZoneInfo.ConvertTimeToUtc(selected.AddDays(1).ToDateTime(TimeOnly.MinValue), ProductionReport.Zone);

        var assignments = await db.Assignments.AsNoTracking()
            .Where(a => a.StartsAt < until && a.StartsAt >= from &&
                db.WorkOrders.Any(w => w.Code == code && w.ProductionLineId == a.ProductionLineId))
            .OrderBy(a => a.StartsAt).ThenBy(a => a.Machine.Code)
            .Select(a => new Station(a.Id, a.Shift.Name, a.StartsAt, a.EndsAt, a.Machine.Code,
                a.Machine.Type, a.Machine.IsActive, a.Employee.DisplayName, a.Employee.JobTitle))
            .ToArrayAsync(token);
        var shifts = assignments.Select(a => a.Shift).Distinct().ToArray();
        var stations = assignments.Where(a => shift == null || shift == a.Shift).ToArray();

        // Rapor, o gün üretilen setlerin kumaş kontrolü geçmişini izler.
        var sets = source.Where(u => u.ProducedAt >= from.AddMinutes(15) && u.ProducedAt < until.AddMinutes(15));
        if (shift != null)
            sets = sets.Where(u => u.Operations.Any(r => r.OperationType == "Kumaş kontrolü" &&
                r.Assignment.Shift.Name == shift));

        var units = await sets.OrderByDescending(u => u.ProducedAt).ThenBy(u => u.SerialNumber)
            .Select(u => new SetRecord(u.SerialNumber, u.ProducedAt,
                u.Operations.Where(r => r.OperationType == "Kumaş kontrolü")
                    .Select(r => (long?)r.AssignmentId).FirstOrDefault(),
                u.Operations.Where(r => r.OperationType == "Kumaş kontrolü").SelectMany(r => r.Inspections)
                    .OrderBy(i => i.Sequence)
                    .Select(i => new ControlRecord(i.Id, i.InspectedAt, i.Sequence, i.Area,
                        i.Review == null ? null : i.Review.Decision,
                        i.Review!.Defects.OrderBy(d => d.Id).Select(d => d.DefectType.Name).ToArray(),
                        i.Review.Reason, i.Review.Rework == null ? null : i.Review.Rework.ActionTaken))
                    .ToArray()))
            .ToArrayAsync(token);
        return new ProductionReport(order, orders, selected, latestDay, shift, shifts, stations, units);
    }
}
