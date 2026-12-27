namespace Quality.Domain.Production;

public sealed class ProductModel
{
    public string? Fabric { get; set; }
    public string? Color { get; set; }
    public string? Fit { get; set; }
    public int? Photo { get; set; }
    public Guid? ImageKey { get; set; }
    public byte[]? ImageData { get; set; }
    public int MinutesPerSet { get; set; } = 8;
    public long Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
}

public sealed class SupplyRequest
{
    public long Id { get; set; }
    public required string Number { get; set; }
    public required string Destination { get; set; }
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public int Quantity { get; set; }
    public long ProductModelId { get; set; }
    public ProductModel ProductModel { get; set; } = null!;
}

public sealed class FabricLot
{
    public long Id { get; set; }
    public required string Code { get; set; }
    public required string Description { get; set; }

    // Hazır modeli olan tek parti. Diğerleri sağlam fotoğraflarla tanıtılır.
    public const string PreparedCode = "KM-042";
    public string? ReferenceProfile { get; set; }
    public int? ReferencePhotos { get; set; }
    public DateTime? ReferencedAt { get; set; }
}

public sealed class WorkOrder
{
    public string State { get; set; } = WorkState.Queued;
    public string? StateReason { get; set; }
    public DateOnly? StartOn { get; set; }
    public string CustomerName { get; set; } = "";
    public string? OrderNumber { get; set; }
    public DateOnly ReceivedOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly DueOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));
    public bool IsPriority { get; set; }
    public long Id { get; set; }
    public required string Code { get; set; }
    public int PlannedQuantity { get; set; }
    public required string InspectionArea { get; set; }
    public long ProductModelId { get; set; }
    public ProductModel ProductModel { get; set; } = null!;
    public long FabricLotId { get; set; }
    public FabricLot FabricLot { get; set; } = null!;
    public long ProductionLineId { get; set; }
    public ProductionLine ProductionLine { get; set; } = null!;
    public ICollection<ProductionUnit> Units { get; } = [];
}

// Kaydedilen plan bir öneridir. Fiili atama ve üretim geçmişinden ayrı tutulur.
public sealed class PlanSnapshot
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateOnly StartDay { get; set; }
    public required string Schedule { get; set; }
}

public sealed class ProductionUnit
{
    public long Id { get; set; }
    public required string SerialNumber { get; set; }
    public DateTime ProducedAt { get; set; }
    public long WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public ICollection<OperationRun> Operations { get; } = [];
}
