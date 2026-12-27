using System.Globalization;
using Quality.Application.Production;
using Quality.Domain.QualityControl;
using static Quality.Web.Localization.Texts;

namespace Quality.Web.ViewModels;

public sealed record DashboardViewModel(ProductionReport Report, string Section)
{
    /// <summary>Tarih ve sayı biçimi seçilen dile uyar.</summary>
    public static CultureInfo Culture => CultureInfo.CurrentCulture;
    public static readonly (string Key, string Label, string Icon)[] Pages =
    [
        ("overview", "Genel Bakış", "house"), ("products", "Ürünler", "box"),
        ("orders", "İş Emirleri", "clipboard-list"), ("planning", "Planlama", "calendar"),
        ("production", "Üretim", "factory"), ("quality", "Kalite Kontrol", "circle-check"),
        ("machines", "Makineler", "cog"), ("staff", "Personel", "users"),
        ("reports", "Raporlar", "chart-no-axes-column")
    ];
    public string Title => T(Pages.Single(p => p.Key == Section).Label);
    public string DateValue => Report.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string DayLabel => Report.Day.ToString("d MMMM yyyy", Culture);
    public string Rate => Report.FirstReviewed == 0 ? "—" :
        T("%{0}", (100m * Report.FirstAccepted / Report.FirstReviewed).ToString("0.#", Culture));
    public static string Status(Decision? decision) => decision switch
    {
        Decision.Accept => T("Kabul"), Decision.Rework => T("Düzeltme"), Decision.Hold => T("Ayrıldı"), _ => T("Bekleyen")
    };
    public static string Time(DateTime utc) => ProductionReport.Local(utc).ToString("HH:mm", Culture);
    public Station? StationFor(SetRecord unit) => Report.Stations.FirstOrDefault(a => a.Id == unit.StationId);
    public int Count(Decision? decision) => Report.Units.Count(u => u.Latest?.Decision == decision);
    public object Route(string section) => new { section, code = Report.Order.Code, day = DateValue, shift = Report.Shift };
}
