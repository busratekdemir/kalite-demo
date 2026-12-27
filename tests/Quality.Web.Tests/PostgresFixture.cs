using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Quality.Infrastructure.Persistence;

namespace Quality.Web.Tests;

// Her test çalışması yalnızca kendisine ait geçici şemayı kullanır.
[CollectionDefinition("PostgreSQL")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture> { }

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly string schema = $"test_{Guid.NewGuid():N}";
    private readonly string connectionString;
    /// <summary>Yönetici olarak giriş yapılmış sayılır. X-Role başlığı başka bir rol seçer.</summary>
    public WebApplicationFactory<Program> Factory { get; }
    /// <summary>Gerçek giriş ekranı ve çerezle çalışır.</summary>
    public WebApplicationFactory<Program> SignedOut { get; }

    public PostgresFixture()
    {
        var settings = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("QUALITY_TEST_CONNECTION")
            ?? "Host=/tmp;Database=quality_demo_tests;Username=quality_demo_app");
        if (settings.Database != "quality_demo_tests")
            throw new InvalidOperationException("Testler yalnızca quality_demo_tests üzerinde çalışır.");

        settings.SearchPath = $"{schema},public";
        settings.Pooling = false;
        connectionString = settings.ConnectionString;
        SignedOut = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseSetting("ConnectionStrings:Quality", connectionString);
            // Kuyruk çalışanı kapalı. Testler çalışan bir analiz servisine istek göndermez.
            web.ConfigureTestServices(services => services.Remove(services.Single(x =>
                x.ImplementationType == typeof(Quality.Web.Controllers.AnalysisWorker))));
        });
        Factory = SignedOut.WithWebHostBuilder(web => web.ConfigureTestServices(services => services
            .AddAuthentication("test").AddScheme<AuthenticationSchemeOptions, TestSignIn>("test", null)));
    }

    public QualityDbContext OpenContext() => new(
        new DbContextOptionsBuilder<QualityDbContext>().UseNpgsql(connectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = OpenContext();
        using var builder = new NpgsqlCommandBuilder();
        var createSchema = "CREATE SCHEMA " + builder.QuoteIdentifier(schema);
        await db.Database.ExecuteSqlRawAsync(createSchema);
        await db.Database.MigrateAsync();
        await DemoData.SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await SignedOut.DisposeAsync();
        await using var db = OpenContext();
        using var builder = new NpgsqlCommandBuilder();
        var dropSchema = "DROP SCHEMA " + builder.QuoteIdentifier(schema) + " CASCADE";
        await db.Database.ExecuteSqlRawAsync(dropSchema);
    }
}

public sealed class TestSignIn(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var role = Request.Headers["X-Role"].FirstOrDefault() ?? "Manager";
        var identity = new ClaimsIdentity([new(ClaimTypes.Name, "demo-" + role.ToLowerInvariant()), new(ClaimTypes.Role, role)], "test");
        return Task.FromResult(AuthenticateResult.Success(new(new ClaimsPrincipal(identity), "test")));
    }
}
