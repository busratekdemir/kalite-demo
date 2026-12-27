namespace Quality.Domain.QualityControl;

public enum AnalysisStatus { Pending, Processing, Completed, Failed }

public sealed class AnalysisJob
{
    public const int MaxAttempts = 3;
    public long Id { get; set; }
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public long InspectionId { get; set; }
    public Inspection Inspection { get; set; } = null!;
    public AnalysisStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTime CreatedAt { get; set; }
    public Prediction? Prediction { get; set; }
}

public sealed class Prediction
{
    public long Id { get; set; }
    public long AnalysisJobId { get; set; }
    public AnalysisJob AnalysisJob { get; set; } = null!;
    public required string ModelVersion { get; set; }
    public double Score { get; set; }
    public double Threshold { get; set; }
    public string RegionsJson { get; set; } = "[]";
    public int InferenceMs { get; set; }
}
