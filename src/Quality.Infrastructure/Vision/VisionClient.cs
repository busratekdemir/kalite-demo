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

    private static void Add(MultipartFormDataContent data, string name, ReadOnlyMemory<byte> image, string mediaType)
    {
        var filename = mediaType switch
        {
            "image/jpeg" => "image.jpg",
            "image/png" => "image.png",
            _ => throw new ArgumentException("JPEG veya PNG gerekli.", nameof(mediaType))
        };
        var part = new ReadOnlyMemoryContent(image);
        part.Headers.ContentType = new(mediaType);
        data.Add(part, name, filename);
    }

    public async Task<FabricReference> LearnAsync(Guid id, IReadOnlyList<ReferencePhoto> photos, CancellationToken token = default)
    {
        using var data = new MultipartFormDataContent();
        data.Add(new StringContent(id.ToString("D")), "profile_id");
        foreach (var photo in photos) Add(data, "images", photo.Data, photo.MediaType);
        using var response = await http.PostAsync("v1/profiles", data, token);
        if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(token);
            var detail = body.ValueKind == JsonValueKind.Object && body.TryGetProperty("detail", out var d) ? d : default;
            var known = detail.ValueKind == JsonValueKind.Object;
            throw new ReferenceRejectedException(
                known && detail.TryGetProperty("reason", out var r) ? r.GetString() : null,
                known && detail.TryGetProperty("photo", out var p) ? p.GetInt32() : null);
        }
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FabricReference>(Json, token);
        if (result == null || result.Profile != "ref-" + id.ToString("N") || result.Photos != photos.Count
            || !double.IsFinite(result.Threshold) || result.Threshold <= 0)
            throw new InvalidDataException("Kumaş referansı yanıtı beklenen kurallara uymuyor.");
        return result;
    }

    public async Task<VisionResult> AnalyzeAsync(Guid requestId, ReadOnlyMemory<byte> image,
        string mediaType, string profile, CancellationToken token = default)
    {
        if (requestId == Guid.Empty || image.IsEmpty || string.IsNullOrWhiteSpace(profile))
            throw new ArgumentException("İstek kimliği, görüntü ve profil gerekli.");
        using var data = new MultipartFormDataContent();
        data.Add(new StringContent(requestId.ToString("D")), "request_id");
        data.Add(new StringContent(profile), "model_profile");
        Add(data, "image", image, mediaType);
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
