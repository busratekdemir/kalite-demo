using System.ComponentModel.DataAnnotations;
using Quality.Domain.Production;

namespace Quality.Application.Production;

public sealed class ProductInput
{
    public long Id { get; set; }
    [Required(ErrorMessage = "Model kodu gerekli."), StringLength(40), RegularExpression(@"[\p{L}\d._-]+", ErrorMessage = "Kodda boşluk kullanmayın.")]
    public string Code { get; set; } = "";
    [Required(ErrorMessage = "Ürün adı gerekli."), StringLength(100)]
    public string Name { get; set; } = "";
    [Range(1, 420, ErrorMessage = "Süre 1 ile 420 dakika arasında olmalı.")]
    public int MinutesPerSet { get; set; } = 8;
    [StringLength(80)] public string? Fabric { get; set; }
    [StringLength(80)] public string? Color { get; set; }
    [StringLength(80)] public string? Fit { get; set; }
    public Guid? ImageKey { get; set; }
    [Range(1,16)] public int? Photo { get; set; }

}

public sealed class OrderInput : IValidatableObject
{
    public long Id { get; set; }
    [Required(ErrorMessage = "İş emri kodu gerekli."), StringLength(40), RegularExpression(@"[\p{L}\d._-]+", ErrorMessage = "Kodda boşluk kullanmayın.")]
    public string Code { get; set; } = "";
    [Required(ErrorMessage = "Sipariş numarası gerekli."), StringLength(50)]
    public string OrderNumber { get; set; } = "";
    [Required(ErrorMessage = "Sevkiyat noktası gerekli."), StringLength(120)]
    public string CustomerName { get; set; } = "";
    [Required(ErrorMessage = "Kontrol bölgesi gerekli."), StringLength(100)]
    public string InspectionArea { get; set; } = "Ön panel kumaşı";
    public long ProductModelId { get; set; }
    public long FabricLotId { get; set; }
    public long ProductionLineId { get; set; }
    [Range(1, 1000000, ErrorMessage = "Miktar 1 ile 1.000.000 arasında olmalı.")]
    public int PlannedQuantity { get; set; } = 100;
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? StartOn { get; set; }
    public bool IsPriority { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartOn == null || StartOn < ReceivedOn || StartOn > DueOn)
            yield return new ValidationResult("İş başlangıcı sipariş ile teslim tarihi arasında olmalı.");
        if (ReceivedOn.Year < 1900 || DueOn.Year > 9998 || DueOn < ReceivedOn)
            yield return new ValidationResult("Teslim tarihi sipariş tarihinden önce olamaz. Geçerli iki tarih girin.");
    }
}

public record ProductRow(long Id, string Code, string Name, int Minutes, int Uses, string? Fabric, string? Color, string? Fit, int? Photo, Guid? ImageKey);
public record OrderRow(long Id, string Code, string Number, string Customer, string Product, string Line,
    DateOnly Received, DateOnly Due, bool Priority, int Quantity, int Produced, int Minutes, long LineId,
    DateOnly? StartOn=null, string State=WorkState.Queued, string? Reason=null, int? Photo=null, Guid? ImageKey=null)
{
    public int Remaining => Math.Max(0, Quantity - Produced);
}
public record Choice(long Id, string Label);
public record OrderForm(OrderInput Input, Choice[] Products, Choice[] Lines, Choice[] Lots, int Produced, SupplyRequest[] Requests);
public record CatalogPhoto(int? Photo, Guid? Key);
