using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Quality.Application.Production;
using Quality.Web.Models;
using Quality.Web.ViewModels;
using static Quality.Web.Localization.Texts;

namespace Quality.Web.Controllers;

public class HomeController(IWorkOrderReader orders, Quality.Infrastructure.Persistence.ComparisonService comparison, Quality.Infrastructure.Persistence.FactoryLogReader logs) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken, string? code = null, DateOnly? from = null, DateOnly? to = null,
        DateOnly? day = null, string? shift = null, string section = "overview")
    {
        if (section is "production" or "quality" or "reports")
        {
            if(day.HasValue) from=to=day;
            if(!ModelState.IsValid || Management.Invalid(from,to))
            {
                TempData["Notice"]=Management.DateError;
                return RedirectToAction(nameof(Index),new {section});
            }
            string? Field(string name) => Request.Query[name].FirstOrDefault() is string s && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null;
            var result=await logs.Read(section,new LogQuery(from,to,Field("q"),code,shift,Field("machine"),
                Field("status"),Field("defect"),Field("line")),cancellationToken,D);
            if(Field("download")=="csv")
            {
                var text=new StringBuilder(T("Veri;Seri;Ürün;İş emri;Vardiya günü;Saat;Vardiya;Hat;Makine;Kontrol sırası;Durum;Kusur"));
                foreach(var r in result.Rows)
                {
                    string[] fields=[T("Kurgusal"),r.Serial,D(r.Product),r.Code,r.Day.ToString("dd.MM.yyyy"),
                        DashboardViewModel.Time(r.Time),D(r.Shift),D(r.Line),r.Machine,r.Sequence.ToString(),
                        r.Status=="Pending" ? T("Bekleyen") : DashboardViewModel.Status(Enum.Parse<Quality.Domain.QualityControl.Decision>(r.Status)),
                        D(string.Join(", ",r.Defects))];
                    text.AppendLine().AppendJoin(';',fields.Select(Cell));
                }
                return File(Encoding.UTF8.GetBytes("\uFEFF"+text),"text/csv; charset=utf-8",$"{section}-{result.From:yyyy-MM-dd}.csv");
            }
            return View("Log",result);
        }
        if (section=="overview" && code==null && day==null && shift==null)
        {
            if (!ModelState.IsValid || Management.Invalid(from,to))
            {
                TempData["Notice"]=Management.DateError;
                return RedirectToAction(nameof(Index));
            }
            var data=await comparison.Read(null,from,to,includeProduction:true);
            return View("Summary",new Management(data,section));
        }
        code ??= "IE-0001";
        if (!ModelState.IsValid || day?.Year is < 2 or > 9998) return BadRequest(T("Geçersiz tarih."));
        if (!DashboardViewModel.Pages.Any(p => p.Key == section)) return NotFound();
        if (section is "machines" or "orders" or "products" or "staff" or "planning")
            return RedirectToAction(section, "Operations");
        var report = await orders.ReadAsync(code, day, shift, cancellationToken);
        if (report is null) return NotFound(T("İş emri bulunamadı."));
        return View(new DashboardViewModel(report, section));
    }

    [HttpGet]
    public IActionResult Sample(string group,string kind,int image,bool mask=false)
    {
        if(!FabricSamples.Allowed(group,kind,image)) return NotFound();
        var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Datasets","HugoBoss_Demo",group=="grey"?"wfdd-v1":"wfdd-v1-yellow","WFDD",group+"_cloth");
        var path=Path.Combine(root,mask?"ground_truth":"test",kind,$"{image:000}"+(mask?"_mask":"")+".png");
        if(!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.CacheControl="private, max-age=3600";
        // Gri test kareleri .png uzantılı JPEG, sarı kusurlar gerçek PNG.
        return PhysicalFile(path,mask || group=="yellow"?"image/png":"image/jpeg");
    }

    [HttpGet]
    public IActionResult Boxed(int id,[FromServices] IReadOnlyList<BoxedSample> samples)
    {
        var sample=samples.FirstOrDefault(s=>s.Id==id);
        if(sample==null) return NotFound();
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Datasets","HugoBoss_Demo","fabric-defect-p3-v1","train","images",sample.File);
        if(!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.CacheControl="private, max-age=3600";
        return PhysicalFile(path,"image/jpeg");
    }

    [HttpGet]
    public async Task<IActionResult> Download(CancellationToken token, string code, DateOnly day, string? shift,
        string? section, string? status)
    {
        if (!ModelState.IsValid || day.Year is < 2 or > 9998) return BadRequest();
        var report = await orders.ReadAsync(code, day, shift, token);
        if (report is null) return NotFound();
        var model = new DashboardViewModel(report, "reports");
        bool controls = section == "quality";
        var csv = new StringBuilder(T("Veri;İş emri;Seri no;Ürün;Makine;Vardiya;"));
        csv.AppendLine(T(controls ? "Kontrol tarihi;Kontrol sırası;Durum;Kusurlar" : "Üretim tarihi;Kontrol sayısı;Son durum;Kusurlar"));
        var rows = controls
            ? report.History.Select(x => (x.Unit, Check: (ControlRecord?)x.Check))
            : report.Units.Select(u => (Unit: u, Check: u.Latest));
        foreach (var (unit, check) in rows)
        {
            if (status == "defects" && controls)
            {
                if (check!.Defects.Length == 0) continue;
            }
            else if (!string.IsNullOrEmpty(status) && (check?.Decision?.ToString() ?? "Pending") != status)
                continue;

            var station = model.StationFor(unit);
            string[] fields = [T("Kurgusal"), report.Order.Code, unit.Serial, D(report.Order.ProductName),
                station?.Machine ?? "", D(station?.Shift),
                ProductionReport.Local(controls ? check!.Time : unit.ProducedAt).ToString("dd.MM.yyyy HH:mm"),
                (controls ? check!.Sequence : unit.Checks.Length).ToString(), DashboardViewModel.Status(check?.Decision),
                D(string.Join(", ", controls ? check!.Defects : unit.Checks.SelectMany(c => c.Defects)))];
            csv.AppendJoin(';', fields.Select(Cell)).AppendLine();
        }
        return File(Encoding.UTF8.GetBytes("\uFEFF" + csv), "text/csv; charset=utf-8", $"uretim-{model.DateValue}.csv");
    }

    private static string Cell(string value)
    {
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
