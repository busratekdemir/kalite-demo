using static Quality.Web.ViewModels.DashboardViewModel;

namespace Quality.Web.ViewModels;

public record DateRange(DateOnly From, DateOnly To, string? Section=null)
{
    public string Label => From==To ? From.ToString("d MMMM yyyy",Turkish) :
        From.ToString(From.Year!=To.Year?"d MMM yyyy":From.Month!=To.Month?"d MMM":"%d",Turkish)
        +" – "+To.ToString("d MMM yyyy",Turkish);
}

public record Trend(string Label,int Value)
{
    public static Trend[] Make(DateOnly start,DateOnly end,IEnumerable<(DateOnly Date,int Value)> values)
    {
        var totals=values.GroupBy(x=>x.Date).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Value));
        int length=end.DayNumber-start.DayNumber+1;
        var days=Enumerable.Range(0,length).Select(start.AddDays);
        DateOnly Bucket(DateOnly d)=>length>62 ? new(d.Year,d.Month,1)
            : length>14 ? d.AddDays(-(((int)d.DayOfWeek+6)%7)) : d;
        return days.GroupBy(Bucket).Select(g=>new Trend(g.First().ToString(length>62?"MMM":"d MMM",Turkish),
            g.Sum(day=>totals.GetValueOrDefault(day)))).ToArray();
    }
}
