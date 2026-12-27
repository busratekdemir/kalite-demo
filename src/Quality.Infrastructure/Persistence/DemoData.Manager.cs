using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    private static async Task SeedManagerAsync(QualityDbContext db, CancellationToken token)
    {
        await using var tx=await db.Database.BeginTransactionAsync(token);
        await UpdateDemoShifts(db,token);
        db.ChangeTracker.Clear();
        if (await db.WorkOrders.AnyAsync(o=>o.Code=="IE-0001" && o.StartOn.HasValue,token))
        {
            await tx.CommitAsync(token);
            return;
        }
        var products=await db.ProductModels.ToDictionaryAsync(p=>p.Code,token);
        (string code,string name,string fabric,string color,string fit,int minutes)[] models=[
            ("PT-01","Pileli takım pantolonu","Melanj yün","Gri","Regular",8),
            ("PT-02","Streç chino","Pamuk saten","Lacivert","Slim",9),
            ("PT-03","Geniş paça pantolon","Pamuk gabardin","Siyah","Relaxed",11),
            ("HB-CH04","Saten chino","Esnek pamuk","Açık bej","Regular",9),
            ("HB-CH05","Dar paça chino","Pamuk dimi","Haki","Tapered",10),
            ("HB-LN06","Bağcıklı keten pantolon","Keten karışımı","Taş","Relaxed",12),
            ("HB-DN07","Beş cepli jean","Streç denim","İndigo","Straight",13),
            ("HB-WL08","Takım pantolonu","Yün serj","Antrasit","Slim",9),
            ("HB-CR09","Fitilli kadife pantolon","Pamuklu kadife","Vizon","Regular",12),
            ("HB-LN10","Pileli keten pantolon","Keten ve yün","Beyaz","Regular",11),
            ("HB-WL11","Ekose takım pantolonu","Desenli yün","Gece mavisi","Slim",14),
            ("HB-JG12","Manşetli jogger","Pamuklu jarse","Koyu gri","Tapered",8),
            ("HB-TR13","Seyahat pantolonu","Streç poplin","Kum","Tapered",10),
            ("HB-CG14","Cep detaylı kargo","Pamuk ripstop","Zeytin","Relaxed",15),
            ("HB-DN15","Yıkamalı jean","Denim","Açık mavi","Regular",13),
            ("HB-WL16","Düz paça takım pantolonu","Yün karışımı","Kahve","Straight",10)
        ];
        int photo=0;
        foreach(var item in models)
        {
            photo++;
            if(!products.TryGetValue(item.code,out var p))
            {
                p=new ProductModel {Code=item.code,Name=item.name,MinutesPerSet=item.minutes};
                db.ProductModels.Add(p);
            }
            else if(p.Name is not ("Klasik pantolon" or "Dar kesim pantolon" or "Rahat kesim pantolon")) continue;
            p.Photo=photo;
            p.Name=item.name;
            p.Fabric=item.fabric;
            p.Color=item.color;
            p.Fit=item.fit;
        }
        var dates=new[]{24,22,22,22,28,28,29,30};
        for(int i=1;i<=8;i++)
        {
            var code=$"IE-{i:0000}";
            var o=await db.WorkOrders.SingleOrDefaultAsync(o=>o.Code==code,token);
            if(o==null || o.StartOn.HasValue) continue;
            var day=new DateOnly(2026,12,dates[i-1]);
            o.StartOn=day>=o.ReceivedOn && day<=o.DueOn ? day : o.ReceivedOn;
            o.State=i switch {1=>WorkState.Break,2 or 3 or 4=>WorkState.Active,7=>WorkState.Paused,_=>WorkState.Queued};
            o.StateReason=i switch {1=>"Yemek molası",7=>"Kumaş partisi onay bekliyor",_=>null};
        }
        foreach(var p in await db.Employees.Where(p=>p.Code.StartsWith("P0")).ToArrayAsync(token))
        {
            p.State=p.Code switch {"P01"=>WorkState.Break,"P08"=>WorkState.Paused,_=>WorkState.Active};
            p.StateReason=p.Code switch {"P01"=>"Yemek molası","P08"=>"Makine bakımı",_=>null};
        }
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
    }

    // Eski örneğin saatlerini FK ve vardiya denetimlerini kapatmadan taşı.
    private static async Task UpdateDemoShifts(QualityDbContext db,CancellationToken token)
    {
        var first=new DateTime(2026,12,22,5,0,0,DateTimeKind.Utc);
        for(var i=0;i<10;i++)
        {
            var morning=i%2==0;
            var old=first.AddDays(i/2).AddHours(morning?0:8);
            var start=old.AddMinutes(morning?-120:-105);
            var end=start.AddMinutes(morning?495:600);
            var shifts=db.Shifts.Where(s=>s.StartsAt==old && s.EndsAt==old.AddHours(8)
                && s.Name==(morning?"Sabah":"Akşam"));
            var ids=await shifts.Select(s=>s.Id).ToArrayAsync(token);
            if(ids.Length==0) continue;
            var jobs=db.Assignments.Where(a=>ids.Contains(a.ShiftId));
            if(await jobs.AnyAsync(a=>a.StartsAt!=old || a.EndsAt!=old.AddHours(8) ||
                !a.Machine.Code.StartsWith("MK-0"),token)) throw new InvalidOperationException("Örnek vardiya değiştirilmiş.");
            await shifts.ExecuteUpdateAsync(u=>u.SetProperty(s=>s.StartsAt,start),token);
            await jobs.ExecuteUpdateAsync(u=>u.SetProperty(a=>a.StartsAt,start),token);
            var runs=db.OperationRuns.Where(r=>ids.Contains(r.Assignment.ShiftId));
            var delta=start-old;
            var checks=db.Inspections.Where(c=>ids.Contains(c.OperationRun.Assignment.ShiftId));
            await db.ProductionUnits.Where(p=>runs.Any(r=>r.ProductionUnitId==p.Id && r.OperationType=="Kumaş kontrolü"))
                .ExecuteUpdateAsync(u=>u.SetProperty(p=>p.ProducedAt,p=>p.ProducedAt+delta),token);
            await runs.ExecuteUpdateAsync(u=>u.SetProperty(r=>r.PerformedAt,r=>r.PerformedAt+delta),token);
            await db.Reworks.Where(r=>checks.Any(c=>c.Id==r.Review.InspectionId))
                .ExecuteUpdateAsync(u=>u.SetProperty(r=>r.OpenedAt,r=>r.OpenedAt+delta)
                    .SetProperty(r=>r.CompletedAt,r=>r.CompletedAt+delta),token);
            await checks.ExecuteUpdateAsync(u=>u.SetProperty(c=>c.InspectedAt,c=>c.InspectedAt+delta),token);
            await db.Reviews.Where(r=>checks.Any(c=>c.Id==r.InspectionId))
                .ExecuteUpdateAsync(u=>u.SetProperty(r=>r.ReviewedAt,r=>r.ReviewedAt+delta),token);
            await db.AuditEvents.Where(r=>checks.Any(c=>c.Id==r.InspectionId))
                .ExecuteUpdateAsync(u=>u.SetProperty(r=>r.OccurredAt,r=>r.OccurredAt+delta),token);
            await db.Shifts.Where(s=>ids.Contains(s.Id)).ExecuteUpdateAsync(u=>u.SetProperty(s=>s.EndsAt,end),token);
            await jobs.ExecuteUpdateAsync(u=>u.SetProperty(a=>a.EndsAt,end),token);
        }
    }
}
