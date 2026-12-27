using Quality.Domain.Production;

namespace Quality.Domain.QualityControl;

public sealed class Inspection
{
    public long Id { get; set; }
    public long OperationRunId { get; set; }
    public OperationRun OperationRun { get; set; } = null!;
    public int Sequence { get; set; }
    public DateTime InspectedAt { get; set; }
    public required string Area { get; set; }
    public string? ImageKey { get; set; }
    public long? PreviousReworkId { get; set; }
    public Rework? PreviousRework { get; set; }
    public Review? Review { get; set; }
    public ICollection<AnalysisJob> AnalysisJobs { get; } = [];
}

public enum Decision { Accept, Rework, Hold }

public sealed class Review
{
    public long Id { get; set; }
    public long InspectionId { get; set; }
    public Inspection Inspection { get; set; } = null!;
    public long? PredictionId { get; set; }
    public Prediction? Prediction { get; set; }
    public required string ReviewerKey { get; set; }
    public required Decision Decision { get; set; }
    public DateTime ReviewedAt { get; set; }
    public string? Reason { get; set; }
    public ICollection<ConfirmedDefect> Defects { get; } = [];
    public Rework? Rework { get; set; }
}

public sealed class DefectType
{
    public long Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
}

public sealed class ConfirmedDefect
{
    public long Id { get; set; }
    public long ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public long DefectTypeId { get; set; }
    public DefectType DefectType { get; set; } = null!;
    public string? Note { get; set; }
}

public sealed class Rework
{
    public long Id { get; set; }
    public long ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public DateTime OpenedAt { get; set; }
    public string? ActionTaken { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Inspection? FollowUp { get; set; }
}

public sealed class AuditEvent
{
    public long Id { get; set; }
    public long InspectionId { get; set; }
    public Inspection Inspection { get; set; } = null!;
    public required string ActorKey { get; set; }
    public required string Action { get; set; }
    public DateTime OccurredAt { get; set; }
}
