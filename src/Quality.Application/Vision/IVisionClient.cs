namespace Quality.Application.Vision;

public interface IVisionClient
{
    Task<bool> ReadyAsync(CancellationToken token = default);
    Task<VisionResult> AnalyzeAsync(Guid requestId, ReadOnlyMemory<byte> image,
        string mediaType, string profile, CancellationToken token = default);
    Task<FabricReference> LearnAsync(Guid id, IReadOnlyList<ReferencePhoto> photos, CancellationToken token = default);
}

public sealed record ReferencePhoto(ReadOnlyMemory<byte> Data, string MediaType);
public sealed record FabricReference(string Profile, int Photos, double Threshold);

/// <summary>Servis fotoğrafları kabul etmedi. Photo, diğerlerinden farklı bulunan karenin sırası.</summary>
public sealed class ReferenceRejectedException(string? reason, int? photo) : Exception
{
    public string? Reason { get; } = reason;
    public int? Photo { get; } = photo;
}

public sealed record VisionResult(Guid RequestId, string ModelVersion, double Score,
    double Threshold, Region[] Regions, int InferenceMs);
public sealed record Region(double X, double Y, double Width, double Height);
