namespace Quality.Application.Production;

public record ShiftWork(long Id, long EmployeeId, string Employee, long MachineId, string Machine,
    string Type, string Line, string Shift, DateTime Start, DateTime End, TaskCount[] Jobs)
{
    public DateOnly Day => DateOnly.FromDateTime(ProductionReport.Local(Start));
    public double Hours => (End - Start).TotalHours;
}

public record TaskCount(string Operation, string Order, string Product, int Sets, int Reviews, int Accepted, int Defects);

public record Efficiency(long Id, string Name, string Description, ShiftWork[] History)
{
    public string State { get; init; } = "";
    public string? Reason { get; init; }
    public double Hours => History.Sum(x=>x.Hours);
    public int Sets => History.Sum(x=>x.Jobs.Sum(j=>j.Sets));
    public double PerHour => Hours == 0 ? 0 : Sets / Hours;
    public int FirstReviews => History.Sum(x=>x.Jobs.Sum(j=>j.Reviews));
    public int FirstAccepted => History.Sum(x=>x.Jobs.Sum(j=>j.Accepted));
    public int Defects => History.Sum(x=>x.Jobs.Sum(j=>j.Defects));
    public double? FirstPass => FirstReviews == 0 ? null : FirstAccepted * 100d / FirstReviews;
}

public record OrderCount(string Code, string Product, int Sets, int Accepted, int Waiting, int Rework, int Hold);
public record DayCount(DateOnly Date, OrderCount[] Orders)
{
    public int Sets => Orders.Sum(x=>x.Sets);
    public int Accepted => Orders.Sum(x=>x.Accepted);
    public int Waiting => Orders.Sum(x=>x.Waiting);
    public int Rework => Orders.Sum(x=>x.Rework);
    public int Hold => Orders.Sum(x=>x.Hold);
}

public record Comparison(Choice[] Machines, Choice[] People, long? MachineId, long? PersonId,
    DateOnly From, DateOnly To, Efficiency[] Staff, Efficiency[] Equipment, DayCount[] Days)
{
    public int Total => Days.Sum(x=>x.Sets);
    public int Accepted => Days.Sum(x=>x.Accepted);
    public int Waiting => Days.Sum(x=>x.Waiting);
}
