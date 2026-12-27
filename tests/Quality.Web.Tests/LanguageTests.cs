using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class LanguageTests(PostgresFixture fixture)
{
    // Kişi adları ve serbest metin alanlarının değerleri çevrilmez.
    private static async Task<string[]> Names(Quality.Infrastructure.Persistence.QualityDbContext db) =>
        [..(await db.Employees.Select(e=>e.DisplayName).ToArrayAsync()).SelectMany(name=>new[]{name,Quality.Web.ViewModels.Management.Initials(name)})];

    /// <summary>Ekranda görünen metin ile okunabilir öznitelikler.</summary>
    private static IEnumerable<string> Visible(string html)
    {
        html=Regex.Replace(html,"<(script|style)[^>]*>.*?</\\1>","",RegexOptions.Singleline);
        foreach(Match m in Regex.Matches(html,"(?:placeholder|aria-label|title|alt|data-title|data-info)=\"([^\"]*)\"")) yield return WebUtility.HtmlDecode(m.Groups[1].Value);
        foreach(var text in Regex.Split(html,"<[^>]*>")) if(!string.IsNullOrWhiteSpace(text)) yield return WebUtility.HtmlDecode(text).Trim();
    }

    [Theory]
    [InlineData("/")] [InlineData("/?section=production&from=2026-12-22&to=2026-12-26")]
    [InlineData("/?section=quality&from=2026-01-01&to=2026-12-31")] [InlineData("/?section=reports&from=2026-12-22&to=2026-12-26")]
    [InlineData("/?code=IE-0001&day=2026-12-24")] [InlineData("/?code=IE-0001&day=2026-12-24&shift=Akşam")] [InlineData("/?code=IE-0001&day=2026-12-01")]
    [InlineData("/Operations/Products")] [InlineData("/Operations/Product")] [InlineData("/Operations/Orders")] [InlineData("/Operations/Order")]
    [InlineData("/Operations/Planning")] [InlineData("/Operations/Proposal?period=week&start=")] [InlineData("/Operations/Staff")]
    [InlineData("/Operations/Machines")] [InlineData("/Operations/Staff?from=2026-12-01&to=2026-12-01")] [InlineData("/Operations/Station")]
    [InlineData("/Operations/Reworks")] [InlineData("/Analysis")] [InlineData("/Analysis/Upload")] [InlineData("/Analysis/Fabrics")]
    public async Task EnglishPagesHaveNoTurkishLeft(string path)
    {
        if(path.EndsWith("start=")) path+=DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2).ToString("yyyy-MM-dd");
        await using var db=fixture.OpenContext();
        using var client=fixture.Factory.CreateClient();
        // Dil seçimi çerezle korunur ve aynı sayfaya döner.
        var html=await client.GetStringAsync("/Account/Language?culture=en&returnUrl="+Uri.EscapeDataString(path));
        Assert.Contains("<html lang=\"en\">",html);
        var people=await Names(db);
        var words=new Regex("[çğışÇĞİŞ]|\\b(Kabul|Bekleyen|Son|Karar|Atama|yok|kontroller|verimi|Yeni|Genel|veya|ve|Makine|Vardiya|Kontrol|Kusur|Toplam|Sabah|Hat|Durum|Kesim|Leke|Delik|Personel|adet|kalan|Planlama|Raporlar|Parti|Seri|Gri|Siyah|Lacivert|Takım|Tarih|Saat|Teslim|Termin|Renk)\\b");
        var left=Visible(html).Select(x=>people.Aggregate(x,(text,name)=>text.Replace(name,"")))
            .Where(x=>x is not "TR" && words.IsMatch(x.Replace("Türkçe","").Replace("Türkiye",""))).Distinct().Take(15).ToArray();
        Assert.True(left.Length==0,string.Join("\n",left));
    }

    [Fact]
    public async Task TurkishIsDefaultAndEveryKeyIsTranslated()
    {
        using var client=fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("Accept-Language","en-GB");
        Assert.Contains("Genel Bakış",WebUtility.HtmlDecode(await client.GetStringAsync("/")));
        using var external=await client.GetAsync("/Account/Language?culture=tr&returnUrl=https://example.com/");
        Assert.Equal("localhost",external.RequestMessage!.RequestUri!.Host);

        // Kaynakta T("…") ile yazılan her metnin İngilizcesi bulunmalı.
        var folder=new DirectoryInfo(AppContext.BaseDirectory);
        while(folder!=null && !File.Exists(Path.Combine(folder.FullName,"Quality.slnx"))) folder=folder.Parent;
        if(folder==null) return;
        var web=Path.Combine(folder.FullName,"src","Quality.Web");
        var missing=Directory.EnumerateFiles(web,"*.cs*",SearchOption.AllDirectories)
            .Where(f=>!f.Contains("/obj/") && !f.Contains("/bin/"))
            .SelectMany(f=>Regex.Matches(File.ReadAllText(f),"\\bT\\(\"([^\"]+)\"").Select(m=>m.Groups[1].Value))
            .Where(text=>!Quality.Web.Localization.Texts.Known(text)).Distinct().ToArray();
        Assert.True(missing.Length==0,string.Join("\n",missing));
    }

    [Fact]
    public async Task EnglishCsvAndFiltersKeepStoredValues()
    {
        using var client=fixture.Factory.CreateClient();
        await client.GetStringAsync("/Account/Language?culture=en&returnUrl=/Operations/Station");
        var csv=await client.GetStringAsync("/?section=quality&defect=Leke&from=2026-01-01&to=2026-12-31&download=csv");
        Assert.StartsWith("Data;Serial;Product",csv.TrimStart('\uFEFF'));
        Assert.Contains("Stain",csv);
        Assert.DoesNotContain("Leke",csv);
        var form=await client.GetStringAsync("/Operations/Station");
        Assert.Contains("value=\"&#xC7;al&#x131;&#x15F;&#x131;yor\">Running",form);
        Assert.Contains("77.8%",await client.GetStringAsync("/?code=IE-0001&day=2026-12-24"));
    }
}
