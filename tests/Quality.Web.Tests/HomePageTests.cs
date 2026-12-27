using System.Net;
using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class HomePageTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("/?code=IE-0001")]
    [InlineData("/Home/Index?code=IE-0001")]
    public async Task Index_RendersSampleWorkOrder(string path)
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("IE-0001", html);
        Assert.Contains("Ön panel kumaşı", html);
        Assert.Contains("kurgusaldır", html);
        Assert.Contains("10 adet", html);
    }

    [Theory]
    [InlineData("/", "Günlük üretim", "534")]
    [InlineData("/Home/Index", "Kalite durumu", "Makine verimi")]
    [InlineData("/Operations/Staff", "Tüm çalışanlar (9)", "Deniz Aydın")]
    [InlineData("/Operations/Machines", "Tüm makineler (6)", "Buharlı ütü")]
    [InlineData("/Operations/Staff?from=2026-12-01&to=2026-12-01","Atama yok","Ali Demir")]
    public async Task ManagerViewsShowFactoryData(string path,string label,string value)
    {
        using var client = fixture.Factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync(path));
        Assert.Contains(label,html);
        Assert.Contains(value,html);
    }

    [Fact]
    public async Task DailyCsvMatchesSelectedPeriod()
    {
        using var client = fixture.Factory.CreateClient();
        var csv = await client.GetStringAsync("/Operations/Daily?from=2026-12-22&to=2026-12-26");
        var days = csv.Split('\n').Skip(1).Select(x=>x.Split(';')).ToArray();
        Assert.Equal(5,days.Length);
        Assert.Equal(534,days.Sum(d=>int.Parse(d[2])));
        Assert.All(days,d=>Assert.Equal(int.Parse(d[2]),d.Skip(3).Sum(int.Parse)));
        Assert.DoesNotContain("Demir",csv);
    }

    [Fact]
    public async Task Index_ReadsNewOrderFromTestSchema()
    {
        await using var db = fixture.OpenContext();
        var sample = await db.WorkOrders.SingleAsync(x => x.Code == "IE-0001");
        db.WorkOrders.Add(new WorkOrder
        {
            Code = "TEST-02", ProductModelId = sample.ProductModelId, FabricLotId = sample.FabricLotId,
            ProductionLineId = sample.ProductionLineId, InspectionArea = "Cep", PlannedQuantity = 73
        });
        await db.SaveChangesAsync();
        using var client = fixture.Factory.CreateClient();
        var html = await client.GetStringAsync("/?code=TEST-02");
        db.Remove(await db.WorkOrders.SingleAsync(x=>x.Code=="TEST-02"));
        await db.SaveChangesAsync();
        Assert.Contains("73 adet", html);
        Assert.Contains("Cep", html);
        Assert.Contains("0 adet", html);
    }

    [Fact]
    public async Task MissingOrder_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.GetAsync("/?code=UNKNOWN");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("", "%77,8", "2 farklı sette", "10")]
    [InlineData("Sabah", "%100", "0 farklı sette", "5")]
    [InlineData("Akşam", "%50", "2 farklı sette", "5")]
    public async Task Overview_DistinguishesFirstPassAndCurrentState(string shift, string rate, string defects, string sets)
    {
        using var client = fixture.Factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/?day=2026-12-24&shift=" + shift));
        Assert.Contains($"<strong>{rate}</strong>", html);
        Assert.Contains(defects, html);
        Assert.Contains($"<strong>{sets}</strong>Toplam set", html);
    }

    [Fact]
    public async Task EmptyDay_DoesNotDisplayAnInventedRate()
    {
        using var client = fixture.Factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/?day=2026-12-25"));
        Assert.Contains("Seçilen dönemde üretim kaydı yok", html);
        Assert.Contains("Karar yok", html);
        Assert.DoesNotContain("SET-0008", html);
    }

    [Theory]
    [InlineData("overview", "", "", 10)]
    [InlineData("production", "Akşam", "Pending", 1)]
    [InlineData("quality", "", "", 11)]
    [InlineData("quality", "Akşam", "defects", 2)]
    public async Task Download_RespectsFiltersAndExcludesStaff(string section, string shift, string status, int count)
    {
        using var client = fixture.Factory.CreateClient();
        var text = await client.GetStringAsync($"/Home/Download?code=IE-0001&day=2026-12-24&section={section}&shift={shift}&status={status}");
        var rows = text.Trim().Split('\n').Skip(1).ToArray();
        Assert.Equal(count, rows.Length);
        Assert.All(rows, row => Assert.Contains("Kurgusal", row));
        Assert.DoesNotContain("P01", text);
        Assert.DoesNotContain("P02", text);
        if (shift == "Akşam") Assert.DoesNotContain("SET-0001", text);
    }
}
