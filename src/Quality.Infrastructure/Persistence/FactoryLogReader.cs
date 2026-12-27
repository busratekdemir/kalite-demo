using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using System.Globalization;

namespace Quality.Infrastructure.Persistence;

public sealed class FactoryLogReader(QualityDbContext db)
{
    public async Task<FactoryLog> Read(string section, LogQuery filter, CancellationToken token, Func<string,string>? translate=null)
    {
        var runs=db.OperationRuns.AsNoTracking().Where(r=>r.OperationType=="Kumaş kontrolü");
        // Vardiyanın başladığı gün, gece yarısından sonraki son 15 dakikayı da kapsar.
        var days=await runs.GroupBy(x=>1).Select(g=>new {
            First=g.Min(r=>r.Assignment.StartsAt),Last=g.Max(r=>r.Assignment.StartsAt)
        }).SingleOrDefaultAsync(token);
        DateOnly Local(DateTime date)=>DateOnly.FromDateTime(ProductionReport.Local(date));
        DateTime Utc(DateOnly d)=>TimeZoneInfo.ConvertTimeToUtc(d.ToDateTime(TimeOnly.MinValue),ProductionReport.Zone);
        var to=filter.To??Local(days?.Last??DateTime.UtcNow);
        var from=filter.From??Local(days?.First??DateTime.UtcNow);
        var start=Utc(from);
        var end=Utc(to.AddDays(1));
        var data=await runs.Where(r=>r.Assignment.StartsAt>=start && r.Assignment.StartsAt<end)
            .Select(r=>new {
                r.ProductionUnit.SerialNumber,r.ProductionUnit.WorkOrder.Code,r.ProductionUnit.ProducedAt,
                Product=r.ProductionUnit.WorkOrder.ProductModel.Name,r.ProductionUnit.WorkOrder.ProductModel.Photo,r.ProductionUnit.WorkOrder.ProductModel.ImageKey,
                Lot=r.ProductionUnit.WorkOrder.FabricLot.Code,r.ProductionUnit.WorkOrder.ProductModel.Fabric,r.ProductionUnit.WorkOrder.ProductModel.Color, Line=r.Assignment.ProductionLine.Name,
                r.Assignment.StartsAt,Machine=r.Assignment.Machine.Code, Employee=r.Assignment.Employee.DisplayName,
                Shift=r.Assignment.Shift.Name, r.ProductionUnit.WorkOrder.InspectionArea,
                Checks=r.Inspections.OrderBy(i=>i.Sequence).Select(i=>new {
                    i.InspectedAt,i.Sequence,i.Area,
                    Decision=(Quality.Domain.QualityControl.Decision?)i.Review!.Decision,
                    Defects=i.Review!.Defects.Select(d=>d.DefectType.Name).ToArray(),
                    Action=i.Review.Rework!.ActionTaken,
                    Upload=i.ImageKey==null ? null : i.AnalysisJobs.OrderByDescending(j=>j.Id)
                        .Select(j=>new {j.Id,Regions=j.Prediction==null ? null : j.Prediction.RegionsJson}).FirstOrDefault()
                }).ToArray()
            }).ToArrayAsync(token);
        var records=new List<FactoryRow>();
        foreach(var r in data)
        {
            var checks=section=="quality" ? r.Checks : r.Checks.TakeLast(1).DefaultIfEmpty();
            foreach(var c in checks)
            {
                // Personelin yüklediği görüntü varsa temsilî örneğin yerine geçer. Set görünümünde kusurlu kontrol öncelikli.
                var upload=section=="quality" ? c!.Upload : r.Checks.Where(x=>x.Upload!=null)
                    .OrderByDescending(x=>x.Defects.Length>0).ThenByDescending(x=>x.Sequence).Select(x=>x.Upload).FirstOrDefault();
                records.Add(new(r.SerialNumber,r.Product,r.Photo,r.ImageKey,r.Code,r.Line,r.Machine,r.Employee,r.Shift,
                    Local(r.StartsAt),section=="quality"?c!.InspectedAt:r.ProducedAt,c?.Decision?.ToString()??"Pending",
                    section=="quality"?c!.Defects:r.Checks.SelectMany(x=>x.Defects).ToArray(),c?.Sequence??0,
                    r.Checks.Select(x=>x.Action).FirstOrDefault(x=>x!=null),c?.Area??r.InspectionArea,r.Lot,r.Fabric,
                    r.Color,upload?.Id,upload?.Regions));
            }
        }
        var tr=CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        var rows=records.Where(r=>
            (filter.Code==null||filter.Code==r.Code) && (filter.Shift==null||filter.Shift==r.Shift) &&
            (filter.Machine==null||filter.Machine==r.Machine) && (filter.Line==null||filter.Line==r.Line) &&
            (filter.Status==null||filter.Status==r.Status||filter.Status=="defects" && r.Defects.Length>0) &&
            (filter.Defect==null||r.Defects.Contains(filter.Defect)) &&
            (filter.Q==null||tr.IndexOf($"{r.Serial} {r.Product} {translate?.Invoke(r.Product)} {r.Code} {r.Lot} {r.Employee}",filter.Q.Trim(),
                CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0 || r.Code.Contains(filter.Q,StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(r=>r.Time).ThenBy(r=>r.Serial).ToArray();
        return new(section,filter,from,to,rows,
            await db.WorkOrders.OrderBy(x=>x.Code).Select(x=>x.Code).ToArrayAsync(token),
            await runs.Select(r=>r.Assignment.Machine.Code).Distinct().OrderBy(x=>x).ToArrayAsync(token),
            await db.ProductionLines.OrderBy(x=>x.Name).Select(x=>x.Name).ToArrayAsync(token),
            await db.DefectTypes.OrderBy(x=>x.Name).Select(x=>x.Name).ToArrayAsync(token));
    }
}
