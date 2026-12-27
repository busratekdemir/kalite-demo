using Quality.Application.Production;

namespace Quality.Web.ViewModels;

public sealed record PlanningViewModel(OrderRow[] Orders, Schedule? Plan, DateTime? Created, DateOnly Tomorrow, bool Arrival, string? Stamp=null, Schedule? Previous=null)
{
    public Schedule? Selected => Arrival && Plan?.ArrivalSlots != null
        ? Plan with { Slots = Plan.ArrivalSlots, CapacityMinutes = Plan.ArrivalCapacity }
        : Plan;
    public bool Stale => Plan != null && !Orders.SequenceEqual(Plan.Orders);
}
