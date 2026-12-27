using Microsoft.EntityFrameworkCore;
using Quality.Application.Production;
using Quality.Domain.Production;

namespace Quality.Infrastructure.Persistence;

public sealed class CatalogService(QualityDbContext db)
{
    public Task<ProductRow[]> Products() => db.ProductModels.OrderBy(x => x.Code)
        .Select(x => new ProductRow(x.Id, x.Code, x.Name, x.MinutesPerSet,
            db.WorkOrders.Count(o => o.ProductModelId == x.Id),x.Fabric,x.Color,x.Fit,x.Photo,x.ImageKey)).ToArrayAsync();

    public Task<OrderRow[]> Orders() => db.WorkOrders.OrderBy(o => o.DueOn).ThenByDescending(o => o.IsPriority).ThenBy(o => o.Code)
        .Select(o => new OrderRow(o.Id, o.Code, o.OrderNumber ?? o.Code, o.CustomerName, o.ProductModel.Name,
            o.ProductionLine.Name, o.ReceivedOn, o.DueOn, o.IsPriority, o.PlannedQuantity, o.Units.Count,
            o.ProductModel.MinutesPerSet, o.ProductionLineId,o.StartOn,o.State,o.StateReason,o.ProductModel.Photo,o.ProductModel.ImageKey)).ToArrayAsync();

    public Task<ProductInput?> Product(long id) => db.ProductModels.Where(x => x.Id == id)
        .Select(x => new ProductInput { Id=x.Id, Code=x.Code, Name=x.Name, Fabric=x.Fabric, Color=x.Color, Fit=x.Fit, Photo=x.Photo, ImageKey=x.ImageKey, MinutesPerSet=x.MinutesPerSet }).SingleOrDefaultAsync();

    public Task<OrderInput?> Order(long id) => db.WorkOrders.Where(x => x.Id == id)
        .Select(x => new OrderInput {
            Id=x.Id, Code=x.Code, OrderNumber=x.OrderNumber ?? "", CustomerName=x.CustomerName,
            ProductModelId=x.ProductModelId, FabricLotId=x.FabricLotId, ProductionLineId=x.ProductionLineId,
            PlannedQuantity=x.PlannedQuantity, InspectionArea=x.InspectionArea, ReceivedOn=x.ReceivedOn,
            DueOn=x.DueOn, StartOn=x.StartOn??x.ReceivedOn, IsPriority=x.IsPriority
        }).SingleOrDefaultAsync();

    public async Task<string> NextCode()
    {
        var codes=await db.WorkOrders.Where(x=>x.Code.StartsWith("IE-")).Select(x=>x.Code).ToArrayAsync();
        var last=codes.Select(x=>int.TryParse(x.AsSpan(3),out var n)?n:0).DefaultIfEmpty().Max();
        return $"IE-{last+1:0000}";
    }

    public async Task<OrderForm> Form(OrderInput input) => new(input,
        await db.ProductModels.OrderBy(p => p.Name).Select(p => new Choice(p.Id,p.Name+" · "+p.Code)).ToArrayAsync(),
        await db.ProductionLines.OrderBy(l => l.Name).Select(l => new Choice(l.Id,l.Name+" · "+(db.OperationRuns
            .Where(r=>r.Assignment.ProductionLineId==l.Id && r.OperationType=="Kumaş kontrolü")
            .OrderByDescending(r=>r.PerformedAt).Select(r=>r.Assignment.Machine.Code).FirstOrDefault()??"Makine bekleniyor"))).ToArrayAsync(),
        await db.FabricLots.OrderBy(l => l.Code).Select(l => new Choice(l.Id,l.Code+" · "+l.Description)).ToArrayAsync(),
        await db.ProductionUnits.CountAsync(u => u.WorkOrderId == input.Id),
        await db.SupplyRequests.AsNoTracking().Include(r=>r.ProductModel)
            .Where(r=>!db.WorkOrders.Any(o=>o.OrderNumber==r.Number && o.Id!=input.Id))
            .OrderBy(r=>r.DueOn).ToArrayAsync());

    public async Task<string?> SaveProduct(ProductInput input, byte[]? image=null)
    {
        var code = input.Code.Trim().ToUpperInvariant();
        if (await db.ProductModels.AnyAsync(p => p.Id != input.Id && p.Code == code))
            return "Bu model kodu zaten kullanılıyor.";
        var p = input.Id == 0 ? new ProductModel { Code=code, Name=input.Name } :
            await db.ProductModels.FindAsync(input.Id);
        if (p == null) return "Ürün bulunamadı.";
        p.Code=code;
        p.Name=input.Name.Trim();
        p.Fabric=input.Fabric?.Trim();
        p.Color=input.Color?.Trim();
        p.Fit=input.Fit?.Trim();
        if(image!=null)
        {
            p.ImageData=image;
            p.ImageKey=Guid.NewGuid();
            p.Photo=null;
        }
        p.MinutesPerSet=input.MinutesPerSet;
        if (input.Id == 0) db.ProductModels.Add(p);
        return await Commit();
    }

    public async Task<string?> SaveOrder(OrderInput input)
    {
        var code = input.Code.Trim().ToUpperInvariant();
        var number = input.OrderNumber.Trim().ToUpperInvariant();
        if (await db.WorkOrders.AnyAsync(o => o.Id != input.Id && (o.Code == code || o.OrderNumber == number)))
            return "İş emri kodu veya sipariş numarası zaten kullanılıyor.";
        if (!await db.ProductModels.AnyAsync(p => p.Id == input.ProductModelId) ||
            !await db.FabricLots.AnyAsync(p => p.Id == input.FabricLotId) ||
            !await db.ProductionLines.AnyAsync(p => p.Id == input.ProductionLineId))
            return "Geçerli ürün, hat ve kumaş partisi seçin.";
        var order = input.Id == 0 ? new WorkOrder { Code=code, InspectionArea=input.InspectionArea } :
            await db.WorkOrders.FindAsync(input.Id);
        if (order == null) return "İş emri bulunamadı.";
        var produced = await db.ProductionUnits.CountAsync(u => u.WorkOrderId == input.Id);
        if (input.PlannedQuantity < produced) return $"Miktar üretilmiş {produced} setten az olamaz.";
        if (produced > 0 && (order.ProductModelId != input.ProductModelId || order.FabricLotId != input.FabricLotId ||
            order.ProductionLineId != input.ProductionLineId || code != order.Code))
            return "Üretim başladıktan sonra kod, ürün, hat ve parti değiştirilemez.";
        if (input.StartOn==null || input.StartOn<input.ReceivedOn || input.StartOn>input.DueOn)
            return "Başlangıç tarihini kontrol edin.";
        if (produced>0 && await db.ProductionUnits.AnyAsync(u=>u.WorkOrderId==input.Id &&
            u.ProducedAt<TimeZoneInfo.ConvertTimeToUtc(input.StartOn.Value.ToDateTime(TimeOnly.MinValue),Quality.Application.Production.ProductionReport.Zone)))
            return "Başlangıç ilk üretimden sonra olamaz.";
        order.StartOn=input.StartOn;
        // Operatör durumunu yönetici formu değiştiremez.
        order.Code=code;
        order.OrderNumber=number;
        order.CustomerName=input.CustomerName.Trim();
        order.ProductModelId=input.ProductModelId;
        order.FabricLotId=input.FabricLotId;
        order.ProductionLineId=input.ProductionLineId;
        order.PlannedQuantity=input.PlannedQuantity;
        order.InspectionArea=input.InspectionArea.Trim();
        order.ReceivedOn=input.ReceivedOn;
        order.DueOn=input.DueOn;
        order.IsPriority=input.IsPriority;
        if (input.Id == 0) db.WorkOrders.Add(order);
        return await Commit();
    }

    public async Task<string?> Delete(long id, bool product)
    {
        if (product)
        {
            var model = await db.ProductModels.FindAsync(id);
            if (model == null) return "Ürün bulunamadı.";
            if (await db.WorkOrders.AnyAsync(o => o.ProductModelId == id)) return "İş emrine bağlı ürün silinemez.";
            db.Remove(model);
        }
        else
        {
            var order = await db.WorkOrders.FindAsync(id);
            if (order == null) return "İş emri bulunamadı.";
            if (await db.ProductionUnits.AnyAsync(u => u.WorkOrderId == id)) return "Üretim geçmişi bulunan iş emri silinemez.";
            db.Remove(order);
        }
        return await Commit();
    }

    public async Task<string?> SetStaffState(long id,string state,string? reason)
    {
        var row=await db.Employees.FindAsync(id);
        if(row==null || !WorkState.Options.Contains(state)) return "Geçersiz personel veya durum.";
        if(WorkState.NeedsReason(state) && (string.IsNullOrWhiteSpace(reason) || reason.Length>120))
            return "Mola veya duraklatma için kısa bir neden girin.";
        row.State=state;
        row.StateReason=WorkState.NeedsReason(state)?reason?.Trim():null;
        return await Commit();
    }

    private async Task<string?> Commit()
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException e) when (e is DbUpdateConcurrencyException ||
            e.InnerException is Npgsql.PostgresException { SqlState: "23505" or "23503" or "23001" })
        {
            return "Kayıt değişti veya başka bir kayda bağlı. Listeyi yenileyip tekrar deneyin.";
        }
    }
}
