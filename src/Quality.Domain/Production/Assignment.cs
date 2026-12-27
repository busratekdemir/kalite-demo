using Quality.Domain.QualityControl;

namespace Quality.Domain.Production;

public sealed class ProductionLine
{
    public long Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
}

public sealed class Machine
{
    public long Id { get; set; }
    public required string Code { get; set; }
    public required string Type { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Employee
{
    public string State { get; set; } = WorkState.Queued;
    public string? StateReason { get; set; }

    public long Id { get; set; }
    public required string Code { get; set; }
    public required string DisplayName { get; set; }
    public required string JobTitle { get; set; }
}

public sealed class Shift
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
}

// Makine, hat ve görevli arasındaki bağlantı yalnızca bu zaman aralığında geçerli.
public sealed class Assignment
{
    public long Id { get; set; }
    public long ProductionLineId { get; set; }
    public ProductionLine ProductionLine { get; set; } = null!;
    public long MachineId { get; set; }
    public Machine Machine { get; set; } = null!;
    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public long ShiftId { get; set; }
    public Shift Shift { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
}

public sealed class OperationRun
{
    public long Id { get; set; }
    public long ProductionUnitId { get; set; }
    public ProductionUnit ProductionUnit { get; set; } = null!;
    public long AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;
    public required string OperationType { get; set; }
    public DateTime PerformedAt { get; set; }
    public ICollection<Inspection> Inspections { get; } = [];
}
