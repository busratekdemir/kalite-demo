using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;

namespace Quality.Infrastructure.Persistence;

public static partial class DemoData
{
    private static async Task SeedRequestsAsync(QualityDbContext db,CancellationToken token)
    {
        string[] old=["Marmara Giyim","Ege Tekstil","Anadolu Konfeksiyon","Mavi Çizgi Giyim"];
        string[] sites=["Almanya · Filderstadt dağıtım merkezi","Türkiye · İstanbul bölge deposu",
            "Fransa · Paris mağazası","Hollanda · Bölge deposu"];
        var samples=await db.WorkOrders.Where(x=>old.Contains(x.CustomerName)).ToListAsync(token);
        foreach(var o in samples)
            if(Enumerable.Range(1,8).Any(i=>o.Code==$"IE-{i:0000}" && o.OrderNumber==$"SP-2026-{i:000}"))
                o.CustomerName=sites[Array.IndexOf(old,o.CustomerName)];
        var models=await db.ProductModels.Where(p=>p.Code.StartsWith("HB-")).OrderBy(p=>p.Code)
            .Select(p=>p.Id).Take(8).ToArrayAsync(token);
        var existing=await db.SupplyRequests.Select(r=>r.Number).ToListAsync(token);
        for(int i=0;i<models.Length;i++)
        {
            string number=$"SP-2026-{i+9:000}";
            if(existing.Contains(number)) continue;
            db.SupplyRequests.Add(new SupplyRequest { Number=number, Destination=sites[i%4],
                ProductModelId=models[i], ReceivedOn=new DateOnly(2026,12,23+i%4),
                DueOn=new DateOnly(2026,12,31).AddDays(i*2),Quantity=60+i*15 });
        }
        await db.SaveChangesAsync(token);
    }
}
