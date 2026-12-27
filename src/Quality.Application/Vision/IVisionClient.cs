namespace Quality.Application.Vision;

public interface IVisionClient
{
    Task<bool> ReadyAsync(CancellationToken token = default);
    Task<VisionResult> AnalyzeAsync(Guid requestId, ReadOnlyMemory<byte> image,
        string mediaType, string profile, CancellationToken token = default);
}

public sealed record VisionResult(Guid RequestId, string ModelVersion, double Score,
    double Threshold, Region[] Regions, int InferenceMs);
public sealed record Region(double X, double Y, double Width, double Height);
