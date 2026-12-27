using Quality.Application.Production;
using static Quality.Web.ViewModels.DashboardViewModel;

namespace Quality.Web.ViewModels;

public record Management(Comparison Data, string Section, long? Expanded = null)
{
    public bool Machines => Section=="machines";
    public bool Overview => Section=="overview";
    public string Title => Pages.Single(x=>x.Key==Section).Label;
    public string From => Data.From.ToString("yyyy-MM-dd");
    public string To => Data.To.ToString("yyyy-MM-dd");
    public string Period => Data.From == Data.To ? Data.To.ToString("d MMMM yyyy",Turkish) :
        Data.From.ToString(Data.From.Year!=Data.To.Year ? "d MMM yyyy" :
            Data.From.Month!=Data.To.Month ? "d MMM" : "%d",Turkish)+" – "+Data.To.ToString("d MMMM yyyy",Turkish);
    public static bool Invalid(DateOnly? from, DateOnly? to) =>
        from.HasValue != to.HasValue || from > to || from?.Year < 1900 || to?.Year > 9998 ||
        to?.DayNumber - from?.DayNumber >= 366;
    public const string DateError = "En fazla 366 günlük geçerli bir tarih aralığı seçin.";
    public static string Number(double n) => n.ToString("0.##",Turkish);
    public static string Initials(string name) => string.Concat(name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Select(x=>x[0]));
}
