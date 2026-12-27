using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quality.Application.Vision;

namespace Quality.Infrastructure.Vision;

public sealed class VisionClient(HttpClient http) : IVisionClient
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    public async Task<bool> ReadyAsync(CancellationToken token = default)
    {
        using var response = await http.GetAsync("health/ready",token);
        if (response.StatusCode == HttpStatusCode.ServiceUnavailable) return false;
        response.EnsureSuccessStatusCode();
        return response.StatusCode == HttpStatusCode.OK;
    }

    public async Task<VisionResult> AnalyzeAsync(Guid requestId, ReadOnlyMemory<byte> image,
        string mediaType, string profile, CancellationToken token = default)
    {
        if (requestId == Guid.Empty || image.IsEmpty || string.IsNullOrWhiteSpace(profile))
            throw new ArgumentException("İstek kimliği, görüntü ve profil gerekli.");
        var filename = mediaType switch
        {
            "image/jpeg" => "image.jpg",
            "image/png" => "image.png",
            _ => throw new ArgumentException("JPEG veya PNG gerekli.", nameof(mediaType))
        };
        using var data = new MultipartFormDataContent();
        data.Add(new StringContent(requestId.ToString("D")), "request_id");
        data.Add(new StringContent(profile), "model_profile");
        var part = new ReadOnlyMemoryContent(image);
        part.Headers.ContentType = new(mediaType);
        data.Add(part, "image", filename);
        using var response = await http.PostAsync("v1/inspections/analyze", data, token);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<VisionResult>(Json,token);
        if (result == null || result.RequestId != requestId || string.IsNullOrWhiteSpace(result.ModelVersion)
            || !double.IsFinite(result.Score) || !double.IsFinite(result.Threshold) || result.InferenceMs < 0
            || result.Regions.Any(b => b == null || b.X < 0 || b.Y < 0 || b.Width <= 0 || b.Height <= 0
                || b.X + b.Width > 1 || b.Y + b.Height > 1))
            throw new InvalidDataException("Analiz yanıtı beklenen kimlik, skor veya bölge kurallarına uymuyor.");
        return result;
    }
}
