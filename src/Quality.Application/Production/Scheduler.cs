using Quality.Domain.Production;

namespace Quality.Application.Production;

public record Operator(long Id, string Name);
public record Equipment(long Id, string Code, long LineId, string Line);
public record Allocation(long MachineId, long EmployeeId, DateTime StartsAt, DateTime EndsAt);
public record RunSlot(DateOnly Day, int Shift, string Machine, string Line, long EmployeeId,
    string Employee, string Order, int Quantity, int StartMinute, int Minutes);
public record Schedule(DateOnly Start, OrderRow[] Orders, RunSlot[] Slots, Operator[] Staff, int FifoLate, int CapacityMinutes)
{
    public int Horizon { get; init; } = 7;
    public bool AlternateCrew { get; init; }
    public bool ByArrival { get; init; }
    public int Revision { get; init; }
    public RunSlot[]? ArrivalSlots { get; init; }
    public int ArrivalCapacity { get; init; }
    public int Scheduled => Slots.Sum(s => s.Quantity);
    public int Unscheduled => Orders.Sum(o => o.Remaining) - Scheduled;
    public int Late => Orders.Sum(o => Scheduler.LateUnits(o, Slots, Start, Horizon));
    public int People => Slots.DistinctBy(s => s.EmployeeId).Count();
    public int Load => CapacityMinutes == 0 ? 0 : (int)Math.Round(Slots.Sum(s => s.Minutes) * 100.0 / CapacityMinutes);
}

public static class Scheduler
{
    public const int Days = 7;
    public static int Offset(int shift) => shift==0 ? 360 : 855;
    public static int Length(int shift) => shift==0 ? 495 : 600;
    public static int LateUnits(OrderRow o, RunSlot[] slots, DateOnly start, int horizon=Days)
    {
        var planned = slots.Where(s => s.Order == o.Code);
        return o.Due < start.AddDays(horizon)
            ? o.Remaining - planned.Where(s => s.Day <= o.Due).Sum(s => s.Quantity)
            : 0;
    }

    public static Schedule Build(DateOnly start, OrderRow[] orders, Equipment[] machines, Operator[] staff, Allocation[] history, DateTime? availableFromUtc = null, int horizon=Days, bool alternateCrew=false)
    {
        var open = orders.Where(o => o.Remaining > 0).ToArray();
        var (slots, capacity) = Allocate(false);
        var (fifo, fifoCapacity) = Allocate(true);
        return new(start, open, slots, staff, open.Sum(o => LateUnits(o, fifo, start, horizon)), capacity)
            { Revision=3, AlternateCrew=alternateCrew, Horizon=horizon, ArrivalSlots = fifo, ArrivalCapacity = fifoCapacity };

        (RunSlot[], int) Allocate(bool byArrival)
        {
            var remaining = open.ToDictionary(o => o.Id, o => o.Remaining);
            var worked = staff.ToDictionary(p => p.Id, _ => 0);
            var slots = new List<RunSlot>();
            var capacity = 0;
            for (int d = 0; d < horizon; d++)
            {
                var day = start.AddDays(d);
                var midnight = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), ProductionReport.Zone);
                var booked = history.Where(a => a.StartsAt < midnight.AddDays(1).AddMinutes(15) && a.EndsAt > midnight.AddHours(6)).ToArray();
                var busy = booked.Select(a => a.EmployeeId).ToHashSet();
                for (int shift = 0; shift < 2; shift++)
                {
                    var begin = midnight.AddMinutes(Offset(shift));
                    var minutesAvailable=Length(shift);
                    if (begin < availableFromUtc) continue;
                    foreach (var machine in machines.OrderBy(m => m.Code))
                    {
                        if (booked.Any(a => a.MachineId == machine.Id && a.StartsAt < begin.AddMinutes(minutesAvailable) && a.EndsAt > begin))
                            continue;
                        var eligible = staff.Where(p => !busy.Contains(p.Id) && history.Any(a =>
                            a.MachineId == machine.Id && a.EmployeeId == p.Id && a.EndsAt <= begin));
                        var person = eligible.OrderBy(p => worked[p.Id]).ThenBy(p => alternateCrew ? -p.Id : p.Id).FirstOrDefault();
                        if (person == null) continue;
                        capacity += minutesAvailable;
                        var candidates = open.Where(o => o.LineId == machine.LineId && o.Received <= day && (o.StartOn??o.Received)<=day && o.State!=WorkState.Paused && remaining[o.Id] > 0);
                        var queue = byArrival
                            ? candidates.OrderBy(o => o.Received).ThenBy(o => o.Code)
                            : candidates.OrderBy(o => o.Due).ThenByDescending(o => o.Priority).ThenBy(o => o.Code);
                        var used = 0;
                        foreach (var order in queue)
                        {
                            int sets = Math.Min(remaining[order.Id], (minutesAvailable - used) / order.Minutes);
                            if (sets == 0) continue;
                            int minutes = sets * order.Minutes;
                            slots.Add(new(day, shift, machine.Code, machine.Line, person.Id, person.Name,
                                order.Code, sets, used, minutes));
                            remaining[order.Id] -= sets;
                            worked[person.Id] += minutes;
                            used += minutes;
                        }
                        if (used > 0) busy.Add(person.Id);
                    }
                }
            }
            return (slots.ToArray(), capacity);
        }
    }
}
