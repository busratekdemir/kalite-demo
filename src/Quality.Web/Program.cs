using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Infrastructure.Persistence;
using Quality.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddLocalizationOptions();
builder.Services.AddAccess(builder.Environment);
builder.Services.AddHostedService<Quality.Web.Controllers.AnalysisWorker>();
builder.Services.AddDbContext<QualityDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Quality")
        ?? throw new InvalidOperationException("ConnectionStrings:Quality tanımlanmalı.")));
builder.Services.AddScoped<IWorkOrderReader, WorkOrderReader>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<PlanningService>();
builder.Services.AddScoped<ComparisonService>();
builder.Services.AddScoped<FactoryLogReader>();

builder.Services.AddHttpClient<Quality.Application.Vision.IVisionClient, Quality.Infrastructure.Vision.VisionClient>(http =>
{
    var uri = new Uri(builder.Configuration["Vision:BaseUrl"] ?? "http://127.0.0.1:8000/");
    if (!uri.IsLoopback || uri.Scheme is not ("http" or "https"))
        throw new InvalidOperationException("Vision:BaseUrl yerel bir HTTP adresi olmalı.");
    http.BaseAddress = uri;
    http.Timeout = TimeSpan.FromSeconds(15);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

builder.Services.AddSingleton<IReadOnlyList<Quality.Application.Production.BoxedSample>>(
    System.Text.Json.JsonSerializer.Deserialize<Quality.Application.Production.BoxedSample[]>(
        File.ReadAllText(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "fabric-samples.json")),
        System.Text.Json.JsonSerializerOptions.Web)!);

var app = builder.Build();

if (args.Contains("--seed-demo"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Örnek veri yalnızca Development ortamında yüklenebilir.");

    await using var scope = app.Services.CreateAsyncScope();
    await DemoData.SeedAsync(scope.ServiceProvider.GetRequiredService<QualityDbContext>());
    Console.WriteLine("Örnek iş emri hazır.");
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Yerel HTTP profili geliştirme sertifikası gerektirmeden çalışır.
if (!app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("RedirectToHttps"))
{
    app.UseHttpsRedirection();
}

app.UseSecurityHeaders();
app.UseRequestLocalization();

app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

// demo.sh, veritabanı değiştikten sonra bağlantının hazır olduğunu buradan anlar.
app.MapGet("/health/ready", async (QualityDbContext db) =>
    await db.Database.CanConnectAsync() && await db.Shifts.AnyAsync() ? Results.Ok() : Results.StatusCode(503)).AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Entegrasyon testleri, uygulamayı bu giriş noktası üzerinden başlatır.
public partial class Program { }
