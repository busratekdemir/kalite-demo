using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Quality.Application.Vision;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;
using Quality.Infrastructure.Persistence;
using System.Net;
using System.Text.Json;

using static Quality.Web.Localization.Texts;

namespace Quality.Web.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class AnalysisController(QualityDbContext db, IWebHostEnvironment env) : Controller
{
    private IQueryable<Inspection> Available => db.Inspections.Where(i =>
        (i.OperationRun.ProductionUnit.WorkOrder.FabricLot.Code == FabricLot.PreparedCode ||
            i.OperationRun.ProductionUnit.WorkOrder.FabricLot.ReferenceProfile != null) &&
        i.ImageKey == null && i.Review == null && !i.AnalysisJobs.Any());

    // Düzeltmeden dönen setler. Fotoğraf yüklenirse karar analiz kartından verilir.
    private IQueryable<Inspection> Rechecks => db.Inspections.Where(i =>
        i.PreviousReworkId != null && i.Review == null && !i.AnalysisJobs.Any());

    [Authorize(Policy=Access.Floor)]
    public async Task<IActionResult> Upload()
    {
        ViewBag.Options = (await Available.OrderBy(i=>i.Id).Select(i=>new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
            i.OperationRun.ProductionUnit.WorkOrder.Code+" · "+i.OperationRun.ProductionUnit.SerialNumber+" · "+i.OperationRun.ProductionUnit.WorkOrder.FabricLot.Code+" · "+i.Area,
            i.Id.ToString())).ToListAsync()).Select(x=>new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(D(x.Text),x.Value)).ToList();
        // Liste boşsa personel nedenini görsün: kumaşı tanıtılmamış partilerde bekleyen kontroller.
        ViewBag.Blocked = await db.Inspections.Where(i=>i.Review==null && i.ImageKey==null && !i.AnalysisJobs.Any() &&
                i.OperationRun.ProductionUnit.WorkOrder.FabricLot.Code!=FabricLot.PreparedCode &&
                i.OperationRun.ProductionUnit.WorkOrder.FabricLot.ReferenceProfile==null)
            .GroupBy(i=>i.OperationRun.ProductionUnit.WorkOrder.FabricLot.Code).OrderBy(g=>g.Key)
            .Select(g=>g.Key+" ("+g.Count()+")").ToListAsync();
        return View();
    }

    public async Task<IActionResult> Fabrics() =>
        View(await db.FabricLots.AsNoTracking().OrderBy(l=>l.Code).ToListAsync());

    [HttpPost,RequestSizeLimit(56_000_000)]
    public async Task<IActionResult> Learn(long id, List<IFormFile> images, [FromServices] IVisionClient client, CancellationToken token)
    {
        var lot=await db.FabricLots.SingleOrDefaultAsync(l=>l.Id==id && l.Code!=FabricLot.PreparedCode,token);
        if(lot==null) return Notice(T("Tanıtılacak kumaşı seçin."),nameof(Fabrics));
        if(images.Count is <3 or >10) return Notice(T("3 ile 10 arasında sağlam kumaş fotoğrafı seçin."),nameof(Fabrics));
        var photos=new List<ReferencePhoto>();
        foreach(var image in images)
        {
            using var stream=new MemoryStream();
            if(image.Length<=5242880) await image.CopyToAsync(stream,token);
            var bytes=stream.ToArray();
            var mime=OperationsController.Mime(bytes);
            if(mime is not ("image/png" or "image/jpeg"))
                return Notice(T("{0}. dosya kullanılamıyor. En fazla 5 MB boyutunda PNG veya JPEG seçin.",photos.Count+1),nameof(Fabrics));
            photos.Add(new(bytes,mime));
        }
        FabricReference learned;
        try { learned=await client.LearnAsync(Guid.NewGuid(),photos,token); }
        catch(ReferenceRejectedException e)
        {
            return Notice(e switch {
                { Reason:"outlier", Photo:int n }=>T("{0}. fotoğraf diğerlerinden çok farklı. Kusur, kırışıklık veya bulanıklık olabilir. Değiştirip yeniden deneyin.",n),
                { Reason:"duplicate" }=>T("Aynı fotoğraf birden fazla seçilmiş. Kumaşın farklı yerlerini çekin."),
                _=>T("Fotoğraflar okunamadı veya çok küçük. Başka fotoğraflarla deneyin.")
            },nameof(Fabrics));
        }
        catch(Exception e) when(!token.IsCancellationRequested && e is (HttpRequestException or OperationCanceledException or InvalidDataException or JsonException))
        { return Notice(T("Analiz servisine ulaşılamadı. Kumaş tanıtılmadı, önceki durum korunuyor."),nameof(Fabrics)); }
        lot.ReferenceProfile=learned.Profile;
        lot.ReferencePhotos=learned.Photos;
        lot.ReferencedAt=DateTime.UtcNow;
        await db.SaveChangesAsync(token);
        return Notice(T("{0} {1} fotoğrafla tanıtıldı. Bu partinin görüntüleri artık yüklenebilir.",lot.Code,learned.Photos),nameof(Fabrics));
    }

    IActionResult Notice(string message, string action)
    {
        TempData["Notice"] = message;
        return RedirectToAction(action);
    }

    [Authorize(Policy=Access.Floor)]
    [HttpPost,RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Send(long id, IFormFile? image)
    {
        if (image is null || image.Length is 0 or > 5242880)
            return Notice(T("En fazla 5 MB boyutunda bir görüntü seçin."),nameof(Upload));
        using var stream = new MemoryStream();
        await image.CopyToAsync(stream);
        var bytes = stream.ToArray();
        var mime = OperationsController.Mime(bytes);
        if (mime is not ("image/png" or "image/jpeg"))
            return Notice(T("Geçerli bir PNG veya JPEG seçin."),nameof(Upload));

        var job = new AnalysisJob { InspectionId=id, CreatedAt=DateTime.UtcNow };
        var key = job.RequestId.ToString("N") + (mime=="image/png"?".png":".jpg");
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Satırı önce kilitle. Aksi halde aynı anda gelen iki gönderim de boş kaydı görüp ayrı iş açar.
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Inspections" WHERE "Id"={id} FOR UPDATE""");
        var changed = await Available.Where(i=>i.Id==id).ExecuteUpdateAsync(s=>s.SetProperty(i=>i.ImageKey,key));
        if (changed!=1) return Notice(T("Kontrol artık yüklemeye açık değil."),nameof(Upload));
        Directory.CreateDirectory(Path.Combine(env.ContentRootPath,"uploads"));
        var path = Path.Combine(env.ContentRootPath,"uploads",key);
        try
        {
            await System.IO.File.WriteAllBytesAsync(path,bytes);
            db.AnalysisJobs.Add(job);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            System.IO.File.Delete(path);
            throw;
        }
        return Notice(T("Görüntü alındı ve analize gönderildi. Sonucu yönetici inceleyecek."),nameof(Upload));
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Types = await db.DefectTypes.OrderBy(t=>t.Name).ToListAsync();
        ViewBag.Rechecks = await Rechecks.AsNoTracking().OrderBy(i=>i.InspectedAt)
            .Include(i=>i.PreviousRework!.Review)
            .Include(i=>i.OperationRun).ThenInclude(r=>r.ProductionUnit).ThenInclude(u=>u.WorkOrder).ToListAsync();
        return View(await db.AnalysisJobs.AsNoTracking().Include(j=>j.Prediction)
            .Include(j=>j.Inspection).ThenInclude(i=>i.Review)
            .Include(j=>j.Inspection).ThenInclude(i=>i.OperationRun).ThenInclude(r=>r.ProductionUnit).ThenInclude(u=>u.WorkOrder).ThenInclude(w=>w.FabricLot)
            .OrderBy(j=>j.Inspection.Review!=null).ThenByDescending(j=>j.Id).Take(50).ToListAsync());
    }

    [ResponseCache(NoStore=true)]
    public async Task<IActionResult> Photo(long id)
    {
        var key = await db.AnalysisJobs.Where(j=>j.Id==id).Select(j=>j.Inspection.ImageKey).SingleOrDefaultAsync();
        if (key==null || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(key),"N",out _) || Path.GetFileName(key)!=key)
            return NotFound();
        Response.Headers["X-Content-Type-Options"]="nosniff";
        return PhysicalFile(Path.Combine(env.ContentRootPath,"uploads",key),key.EndsWith(".jpg")?"image/jpeg":"image/png");
    }

    [HttpPost]
    public async Task<IActionResult> Approve(long id, long? seen, Decision? decision, long? defect)
    {
        var job = await db.AnalysisJobs.Include(j=>j.Prediction).Include(j=>j.Inspection).ThenInclude(i=>i.Review)
            .SingleOrDefaultAsync(j=>j.Id==id);
        if (job==null || job.Inspection.Review!=null || seen!=job.Prediction?.Id ||
            (job.Status!=AnalysisStatus.Failed && job.Attempts==0 && job.Prediction==null))
            return Notice(T("Kayıt değişti. Son durumu kontrol edin."),nameof(Index));
        return await Decide(job.InspectionId,seen,decision,defect);
    }

    [HttpPost]
    public async Task<IActionResult> Recheck(long id, Decision? decision, long? defect)
    {
        await using var transaction=await db.Database.BeginTransactionAsync();
        // Aynı anda fotoğraf yüklenirse kararı analiz kartına bırak.
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Inspections" WHERE "Id"={id} FOR UPDATE""");
        if(!await Rechecks.AnyAsync(i=>i.Id==id))
            return Notice(T("Kayıt değişti. Son durumu kontrol edin."),nameof(Index));
        var result=await Decide(id,null,decision,defect);
        await transaction.CommitAsync();
        return result;
    }

    private async Task<IActionResult> Decide(long inspection, long? seen, Decision? decision, long? defect)
    {
        if (!ModelState.IsValid || decision==null || !Enum.IsDefined(decision.Value) ||
            (decision==Decision.Accept) != (defect==null))
            return Notice(T("Kabulde kusuru boş bırakın. Düzeltme veya ayırma için kusur seçin."),nameof(Index));
        var now=DateTime.UtcNow;
        var review=new Review { InspectionId=inspection, PredictionId=seen, ReviewerKey=User.Identity!.Name!,
            ReviewedAt=now,Decision=decision.Value };
        if (defect.HasValue)
        {
            var type=await db.DefectTypes.FindAsync(defect.Value);
            if(type==null) return BadRequest();
            review.Reason=type.Name;
            review.Defects.Add(new ConfirmedDefect { DefectTypeId=type.Id });
            if(decision==Decision.Rework) review.Rework=new Rework { OpenedAt=now };
        }
        db.Reviews.Add(review);
        db.AuditEvents.Add(new AuditEvent { InspectionId=inspection,ActorKey=review.ReviewerKey,
            Action=decision.ToString()!,OccurredAt=now });
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateException ex) when(ex.InnerException is Npgsql.PostgresException { SqlState:"23505" })
        { return Notice(T("Bu kontrol daha önce onaylandı."),nameof(Index)); }
        return Notice(T("Yönetici kararı kaydedildi."),nameof(Index));
    }
}

public sealed class AnalysisWorker(IServiceScopeFactory scopes,IWebHostEnvironment env,ILogger<AnalysisWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while(await timer.WaitForNextTickAsync(token))
        {
            try { await Process(token); }
            catch(Exception e) when(!token.IsCancellationRequested) { log.LogError(e,"Analiz kuyruğu okunamadı"); }
        }
    }

    private async Task Process(CancellationToken token)
    {
        await using var scope=scopes.CreateAsyncScope();
        var db=scope.ServiceProvider.GetRequiredService<QualityDbContext>();
        await using var transaction=await db.Database.BeginTransactionAsync(token);
        var job=await db.AnalysisJobs.FromSqlRaw("""
            SELECT * FROM "AnalysisJobs" WHERE "Status"='Pending'
                AND "CreatedAt"+"Attempts"*interval '20 seconds'<=now()
            ORDER BY "Attempts","CreatedAt" LIMIT 1 FOR UPDATE SKIP LOCKED
            """).AsTracking().SingleOrDefaultAsync(token);
        if(job==null) return;
        job.Attempts++;
        try
        {
            var source=await db.Inspections.Where(i=>i.Id==job.InspectionId).Select(i=>new {
                i.ImageKey,i.OperationRun.ProductionUnit.WorkOrder.FabricLot.ReferenceProfile}).SingleAsync(token);
            var key=source.ImageKey;
            if(key==null || Path.GetFileName(key)!=key) throw new InvalidDataException();
            var bytes=await File.ReadAllBytesAsync(Path.Combine(env.ContentRootPath,"uploads",key),token);
            var client=scope.ServiceProvider.GetRequiredService<IVisionClient>();
            var result=await client.AnalyzeAsync(job.RequestId,bytes,key.EndsWith(".jpg")?"image/jpeg":"image/png",source.ReferenceProfile??"fabric",token);
            job.Prediction=new Prediction { ModelVersion=result.ModelVersion,Score=result.Score,Threshold=result.Threshold,
                RegionsJson=JsonSerializer.Serialize(result.Regions),InferenceMs=result.InferenceMs };
            job.Status=AnalysisStatus.Completed;
        }
        catch(Exception e) when(!token.IsCancellationRequested)
        {
            log.LogWarning(e,"Analiz alınamadı {Job}",job.Id);
            // Geçersiz görüntü veya yanıt yeniden denenmez. Kesinti ve zaman aşımı aynı istek kimliğiyle denenir.
            var transient=e is OperationCanceledException or HttpRequestException { StatusCode: null
                or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >=HttpStatusCode.InternalServerError };
            job.Status=transient && job.Attempts<AnalysisJob.MaxAttempts ? AnalysisStatus.Pending : AnalysisStatus.Failed;
        }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
}
