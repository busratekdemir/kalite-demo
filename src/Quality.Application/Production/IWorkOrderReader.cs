using Quality.Domain.QualityControl;

namespace Quality.Application.Production;

public sealed record WorkOrderSummary(
    string Code, string ProductName, int PlannedQuantity, int ProducedQuantity,
    string ProductionLine, string FabricLot, string InspectionArea);

public sealed record Station(long Id, string Shift, DateTime StartsAt, DateTime EndsAt,
    string Machine, string MachineType, bool Active, string Employee, string JobTitle);
public sealed record ControlRecord(long Id, DateTime Time, int Sequence, string Area,
    Decision? Decision, string[] Defects, string? Reason, string? Repair);
public sealed record SetRecord(string Serial, DateTime ProducedAt, long? StationId, ControlRecord[] Checks)
{
    public ControlRecord? Latest => Checks.LastOrDefault();
}

public sealed record ProductionReport(WorkOrderSummary Order, WorkOrderSummary[] Orders,
    DateOnly Day, DateOnly LatestDay, string? Shift, string[] Shifts, Station[] Stations, SetRecord[] Units)
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

    // Tekrar kontrolleri ilk geçişin pay ve paydasına katılmaz.
    private IEnumerable<Decision?> FirstDecisions => Units.Select(x => x.Checks.FirstOrDefault()?.Decision);
    public int FirstReviewed => FirstDecisions.Count(d => d.HasValue);
    public int FirstAccepted => FirstDecisions.Count(d => d == Decision.Accept);
    public int DefectCount => Units.Sum(x => x.Checks.Sum(c => c.Defects.Length));
    public int DefectiveSets => Units.Count(x => x.Checks.Any(c => c.Defects.Length > 0));
    public IEnumerable<(SetRecord Unit, ControlRecord Check)> History =>
        Units.SelectMany(u => u.Checks, (u, c) => (Unit: u, Check: c))
            .OrderByDescending(x => x.Check.Time).ThenByDescending(x => x.Check.Id);
}

public interface IWorkOrderReader
{
    Task<ProductionReport?> ReadAsync(string code, DateOnly? day, string? shift, CancellationToken token);
}
