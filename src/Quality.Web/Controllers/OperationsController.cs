using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;
using Quality.Application.Production;
using Quality.Infrastructure.Persistence;
using Quality.Web.ViewModels;
using static Quality.Web.Localization.Texts;

namespace Quality.Web.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class OperationsController(CatalogService catalog, PlanningService planning, ComparisonService comparison, QualityDbContext db) : Controller
{
    private static DateOnly Today => DateOnly.FromDateTime(ProductionReport.Local(DateTime.UtcNow));

    [HttpGet]
    public async Task<IActionResult> Picture(Guid key)
    {
        var data=await db.ProductModels.Where(p=>p.ImageKey==key).Select(p=>p.ImageData).SingleOrDefaultAsync();
        if(data==null || Mime(data)==null) return NotFound();
        Response.Headers.CacheControl="private, max-age=3600";
        Response.Headers.XContentTypeOptions="nosniff";
        return File(data,Mime(data)!);
    }

    internal static string? Mime(byte[] bytes)
    {
        var s=bytes.AsSpan();
        if(s.Length<24) return null;
        if(s.StartsWith(new byte[]{137,80,78,71,13,10,26,10}) && s[12..16].SequenceEqual("IHDR"u8)
            && s[^8..^4].SequenceEqual("IEND"u8)) return "image/png";
        if(s[0]==255 && s[1]==216 && s[2]==255 && s[^2]==255 && s[^1]==217) return "image/jpeg";
        if(s[..4].SequenceEqual("RIFF"u8) && s[8..12].SequenceEqual("WEBP"u8) && s[12..15].SequenceEqual("VP8"u8)) return "image/webp";
        return null;
    }

    [HttpGet]
    [Authorize(Policy=Access.Floor)]
    public async Task<IActionResult> Station()
    {
        ViewData["Staff"]=await db.Employees.OrderBy(e=>e.DisplayName).AsNoTracking().ToArrayAsync();
        return View((await catalog.Orders()).Where(o=>o.Remaining>0).ToArray());
    }

    [HttpPost]
    [Authorize(Policy=Access.Floor)]
    public async Task<IActionResult> ReportState(long person,long order,string state,string? reason)
    {
        var job=await db.WorkOrders.SingleOrDefaultAsync(o=>o.Id==order && o.Units.Count<o.PlannedQuantity);
        if(job==null || state is not (WorkState.Active or WorkState.Break or WorkState.Paused))
            return Notice(T("Açık iş emri ve geçerli bir durum seçin."),nameof(Station));
        if(WorkState.NeedsReason(state) && (string.IsNullOrWhiteSpace(reason) || reason.Length>120))
            return Notice(T("Mola veya duruş nedenini girin."),nameof(Station));
        job.State=state;
        job.StateReason=WorkState.NeedsReason(state)?reason!.Trim():null;
        var error=await catalog.SetStaffState(person,state,reason);
        return Notice(error is null ? T("{0} · {1} bildirildi.",job.Code,D(state)) : T(error),nameof(Station));
    }

    private IQueryable<Rework> OpenReworks => db.Reworks.Where(r=>r.CompletedAt==null && r.FollowUp==null);

    [HttpGet]
    [Authorize(Policy=Access.Floor)]
    public async Task<IActionResult> Reworks() => View((await OpenReworks.OrderBy(r=>r.OpenedAt).ThenBy(r=>r.Id)
        .Select(r=>new SelectListItem(r.Review.Inspection.OperationRun.ProductionUnit.WorkOrder.Code+" · "+
            r.Review.Inspection.OperationRun.ProductionUnit.SerialNumber+" · "+r.Review.Reason,r.Id.ToString())).ToListAsync())
        .Select(x=>new SelectListItem(D(x.Text),x.Value)).ToList());

    [HttpPost]
    [Authorize(Policy=Access.Floor)]
    public async Task<IActionResult> CompleteRework(long id,string? work)
    {
        work=work?.Trim();
        if(!ModelState.IsValid || string.IsNullOrEmpty(work) || work.Length>200)
            return Notice(T("Yapılan düzeltmeyi en fazla 200 karakterle yazın."),nameof(Reworks));
        await using var transaction=await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Reworks" WHERE "Id"={id} FOR UPDATE""");
        var rework=await OpenReworks.Include(r=>r.Review.Inspection.OperationRun.ProductionUnit).SingleOrDefaultAsync(r=>r.Id==id);
        if(rework==null) return Notice(T("Bu düzeltme daha önce tamamlandı."),nameof(Reworks));
        var previous=rework.Review.Inspection;
        var now=DateTime.UtcNow;
        rework.ActionTaken=work;
        rework.CompletedAt=now;
        // Veritabanı kuralı, düzeltmenin tekrar kontrolünden önce tamamlanmış olmasını ister.
        await db.SaveChangesAsync();
        db.Inspections.Add(new Inspection { OperationRunId=previous.OperationRunId,Sequence=previous.Sequence+1,
            Area=previous.Area,InspectedAt=now,PreviousReworkId=rework.Id });
        db.AuditEvents.Add(new AuditEvent { InspectionId=previous.Id,ActorKey=User.Identity!.Name!,Action="ReworkCompleted",OccurredAt=now });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Notice(T("{0} tekrar kontrole gönderildi.",previous.OperationRun.ProductionUnit.SerialNumber),nameof(Reworks));
    }

    public async Task<IActionResult> Products() => View(await catalog.Products());
    public async Task<IActionResult> Orders(DateOnly? from,DateOnly? to)
    {
        if(!ModelState.IsValid || Management.Invalid(from,to)) return Notice(Management.DateError,nameof(Orders));
        var orders=await catalog.Orders();
        ViewData["Range"]=new DateRange(from??Today,to??Today);
        return View(orders.Where(o=>from==null || (o.StartOn??o.Received)<=to && o.Due>=from).ToArray());
    }

    [HttpGet]
    public async Task<IActionResult> Product(long id = 0)
    {
        var input = id == 0 ? new ProductInput() : await catalog.Product(id);
        return input == null ? NotFound() : View(input);
    }

    [HttpPost]
    [RequestSizeLimit(6*1024*1024)]
    public async Task<IActionResult> Product(ProductInput input,IFormFile? picture)
    {
        byte[]? image=null;
        if(picture!=null)
        {
            if(picture.Length is <=0 or >5242880) ModelState.AddModelError("",T("Görsel en fazla 5 MB olabilir."));
            else
            {
                using var buffer=new MemoryStream();
                await picture.CopyToAsync(buffer);
                image=buffer.ToArray();
                if(Mime(image)==null) ModelState.AddModelError("",T("PNG, JPEG veya WebP görseli seçin."));
            }
        }
        if (ModelState.IsValid)
        {
            var error = await catalog.SaveProduct(input,image);
            if (error == null) return Notice(T("Ürün kaydedildi."), nameof(Products));
            ModelState.AddModelError("", T(error));
        }
        TranslateErrors();
        var old=await catalog.Product(input.Id);
        input.ImageKey=old?.ImageKey;
        input.Photo=old?.Photo;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Order(long id = 0)
    {
        var input = id == 0 ? new OrderInput { Code=await catalog.NextCode(), ReceivedOn = Today, StartOn = Today, DueOn = Today.AddDays(7) } : await catalog.Order(id);
        return input == null ? NotFound() : View(await catalog.Form(input));
    }

    [HttpPost]
    public async Task<IActionResult> Order([Bind(Prefix="Input")] OrderInput input)
    {
        var source=input.Id==0 ? null : await catalog.Order(input.Id);
        if(input.Id!=0 && source==null) return NotFound();
        input.Code=source?.Code??await catalog.NextCode();
        ModelState.Remove("Input.Code");
        var request=await db.SupplyRequests.AsNoTracking().SingleOrDefaultAsync(r=>r.Number==input.OrderNumber);
        if(source!=null && source.OrderNumber==input.OrderNumber)
            input.CustomerName=source.CustomerName;
        else if(request!=null && (source==null || !await db.ProductionUnits.AnyAsync(u=>u.WorkOrderId==input.Id)))
            input.CustomerName=request.Destination;
        else ModelState.AddModelError("",T("Listeden kullanılabilir bir sipariş seçin."));
        ModelState.Remove("Input.CustomerName");
        if(request!=null && (input.ReceivedOn!=request.ReceivedOn || input.ProductModelId!=request.ProductModelId))
            ModelState.AddModelError("",T("Ürün ve sipariş tarihi seçilen siparişle eşleşmeli."));
        if (ModelState.IsValid)
        {
            var error = await catalog.SaveOrder(input);
            if (error == null) return Notice(T("{0} iş emri kaydedildi.",input.Code), nameof(Orders));
            ModelState.AddModelError("", T(error));
        }
        TranslateErrors();
        return View(await catalog.Form(input));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(long id, string kind)
    {
        if (kind is not ("product" or "order")) return BadRequest();
        bool product = kind == "product";
        var error = await catalog.Delete(id,product);
        return Notice(T(error ?? "Kayıt silindi."), product ? nameof(Products) : nameof(Orders));
    }

    [HttpGet]
    public Task<IActionResult> Staff(long? machine, DateOnly? from, DateOnly? to, long? person, long? expand)
        => Performance("staff",machine,from,to,person,expand);

    [HttpGet]
    public Task<IActionResult> Machines(long? machine, DateOnly? from, DateOnly? to, long? person, long? expand)
        => Performance("machines",machine,from,to,person,expand);

    private async Task<IActionResult> Performance(string section,long? machine,DateOnly? from,DateOnly? to,long? person,long? expand)
    {
        if (!ModelState.IsValid || Management.Invalid(from,to))
            return Notice(Management.DateError, section);
        return View("Staff",new Management(await comparison.Read(machine,from,to,person),section,expand));
    }

    [HttpGet]
    public async Task<IActionResult> Daily(DateOnly from, DateOnly to)
    {
        if (!ModelState.IsValid || Management.Invalid(from,to)) return BadRequest(Management.DateError);
        var report = await comparison.Read(null,from,to,includeProduction:true);
        var csv = new System.Text.StringBuilder(T("Veri;Gün;Üretilen set;Kabul;Bekleyen;Düzeltme;Ayrılan"));
        foreach (var d in report.Days)
            csv.AppendLine().Append($"{T("Kurgusal")};{d.Date:dd.MM.yyyy};{d.Sets};{d.Accepted};{d.Waiting};{d.Rework};{d.Hold}");
        return File(System.Text.Encoding.UTF8.GetBytes("\uFEFF"+csv),"text/csv; charset=utf-8","gunluk-uretim.csv");
    }

    [HttpGet]
    public async Task<IActionResult> Planning(bool? approved=null)
    {
        var (saved,created)=await planning.Latest();
        var orders=(await catalog.Orders()).Where(o=>o.Remaining>0).ToArray();
        var start=saved?.Start>=Today?saved.Start:Today.AddDays(1);
        var model=new PlanningViewModel(orders,saved,created,start,saved?.ByArrival??false);
        if(approved==true && saved!=null) return View(model);
        return View("Unplanned",model);
    }

    private static int Horizon(DateOnly start,string period) => period switch {
        "month"=>start.AddMonths(1).DayNumber-start.DayNumber,
        "year"=>start.AddYears(1).DayNumber-start.DayNumber,
        "day"=>1,"week"=>7,_=>0 };

    [HttpGet]
    public async Task<IActionResult> Proposal(DateOnly start,string period="week",bool arrival=false,bool alternate=false)
    {
        if(!ModelState.IsValid || start<Today || start.Year>9997 || Horizon(start,period)==0)
            return Notice(T("Geçerli bir başlangıç ve süre seçin."),nameof(Planning));
        var (previous,created)=await planning.Latest();
        var plan=await planning.Calculate(start,DateTime.UtcNow,Horizon(start,period),alternate);
        var stamp=PlanningService.Stamp(plan with {ByArrival=arrival},created);
        ViewData["Period"]=period;
        return View("Planning",new PlanningViewModel(plan.Orders,plan,null,start,arrival,stamp,previous));
    }

    [HttpPost]
    public async Task<IActionResult> Approve(DateOnly start,string period,bool alternate,bool arrival,string stamp)
    {
        if(!ModelState.IsValid || start<Today || start.Year>9997 || Horizon(start,period)==0 ||
            !await planning.Approve(start,Horizon(start,period),alternate,arrival,stamp,DateTime.UtcNow))
            return Notice(T("Plan veya kaynaklar değişti. Güncel öneriyi inceleyin."),nameof(Planning));
        TempData["Notice"]=T("Plan onaylandı. Vardiya ve makine dağılımı kaydedildi.");
        return RedirectToAction(nameof(Planning),new {approved=true});
    }

    /// <summary>Model sınıflarındaki doğrulama iletileri Türkçe tanımlı. Ekrana seçilen dilde çıkar.</summary>
    private void TranslateErrors()
    {
        foreach(var entry in ModelState.Values)
        {
            var messages=entry.Errors.Select(e=>e.ErrorMessage).ToArray();
            entry.Errors.Clear();
            foreach(var message in messages) entry.Errors.Add(T(message));
        }
    }

    private IActionResult Notice(string text, string page)
    {
        TempData["Notice"] = text;
        return RedirectToAction(page);
    }
}
