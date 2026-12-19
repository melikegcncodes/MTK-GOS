using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Compatibility;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Compatibility;

public sealed class EfCompatibilityService(string databasePath) : ICompatibilityService
{
    public async Task<IReadOnlyList<VehicleModelRow>> ListVehiclesAsync(CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.VehicleModels.AsNoTracking().OrderBy(x => x.Brand).ThenBy(x => x.Model)
            .Select(x => new VehicleModelRow(x.Id, x.Brand, x.Model, x.Version)).ToListAsync(token);
    }

    public async Task<Guid> CreateVehicleAsync(VehicleModelInput input, CancellationToken token = default)
    {
        var vehicle = new VehicleModel(input.Brand, input.Model);
        await using var db = InventoryDatabase.Open(databasePath);
        await CheckVehicleUniqueAsync(db, vehicle, token);
        db.VehicleModels.Add(vehicle);
        await SaveAsync(db, token);
        return vehicle.Id;
    }

    public async Task UpdateVehicleAsync(Guid id, VehicleModelInput input, Guid expectedVersion, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var vehicle = await db.VehicleModels.SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Araç modeli bulunamadı. Listeyi yenileyiniz.");
        CheckVersion(vehicle.Version, expectedVersion);
        vehicle.UpdateDetails(input.Brand, input.Model);
        await CheckVehicleUniqueAsync(db, vehicle, token);
        await SaveAsync(db, token);
    }

    public async Task DeleteVehicleAsync(Guid id, Guid expectedVersion, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var vehicle = await db.VehicleModels.SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Araç modeli bulunamadı. Listeyi yenileyiniz.");
        CheckVersion(vehicle.Version, expectedVersion);
        if (await db.PartVehicleCompatibilities.AnyAsync(x => x.VehicleModelId == id, token))
            throw new BusinessRuleException("Bu araca bağlı uyumluluk kayıtları var. Önce bu ilişkileri kaldırınız.");
        db.VehicleModels.Remove(vehicle);
        await SaveAsync(db, token);
    }

    public async Task<IReadOnlyList<CompatibilityRow>> ListLinksAsync(CompatibilityFilter? filter = null, CancellationToken token = default)
    {
        filter ??= new CompatibilityFilter();
        if (filter.Year < 0 || filter.Year > PartVehicleCompatibility.MaximumYear)
            throw new BusinessRuleException("Yıl filtresi 0–2100 arasında olmalıdır. 0, tüm yılları gösterir.");
        await using var db = InventoryDatabase.Open(databasePath);
        var query = db.PartVehicleCompatibilities.AsNoTracking().AsQueryable();
        if (filter.VehicleModelId is Guid vehicleId) query = query.Where(x => x.VehicleModelId == vehicleId);
        if (filter.Year != 0) query = query.Where(x => x.YearFrom <= filter.Year && x.YearTo >= filter.Year);
        var rows = await (from link in query
            join part in db.Parts on link.PartId equals part.Id
            join vehicle in db.VehicleModels on link.VehicleModelId equals vehicle.Id
            orderby part.Code, vehicle.Brand, vehicle.Model, link.YearFrom
            select new CompatibilityRow(link.Id, link.PartId, link.VehicleModelId, part.Code, part.Name,
                vehicle.Brand, vehicle.Model, link.Engine, link.YearFrom, link.YearTo, link.Version)).ToListAsync(token);
        // SQLite'ın yerleşik büyük/küçük harf dönüşümüne bağlı kalmadan Türkçe metinde de arama yapılır.
        return rows.Where(filter.Matches).ToList();
    }

    public async Task<Guid> CreateLinkAsync(CompatibilityInput input, CancellationToken token = default)
    {
        var link = new PartVehicleCompatibility(input.PartId, input.VehicleModelId, input.Engine, input.YearFrom, input.YearTo);
        await using var db = InventoryDatabase.Open(databasePath);
        await ValidateLinkAsync(db, link, token);
        db.PartVehicleCompatibilities.Add(link);
        await SaveAsync(db, token);
        return link.Id;
    }

    public async Task UpdateLinkAsync(Guid id, CompatibilityInput input, Guid expectedVersion, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var link = await db.PartVehicleCompatibilities.SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Uyumluluk kaydı bulunamadı. Listeyi yenileyiniz.");
        CheckVersion(link.Version, expectedVersion);
        link.UpdateDetails(input.PartId, input.VehicleModelId, input.Engine, input.YearFrom, input.YearTo);
        await ValidateLinkAsync(db, link, token);
        await SaveAsync(db, token);
    }

    public async Task DeleteLinkAsync(Guid id, Guid expectedVersion, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var link = await db.PartVehicleCompatibilities.SingleOrDefaultAsync(x => x.Id == id, token)
            ?? throw new BusinessRuleException("Uyumluluk kaydı bulunamadı. Listeyi yenileyiniz.");
        CheckVersion(link.Version, expectedVersion);
        db.PartVehicleCompatibilities.Remove(link);
        await SaveAsync(db, token);
    }

    private static void CheckVersion(Guid actual, Guid expected)
    {
        if (expected == Guid.Empty || actual != expected)
            throw new BusinessRuleException("Kayıt siz düzenlerken değişmiş. Listeyi yenileyip tekrar seçiniz.");
    }

    private static async Task CheckVehicleUniqueAsync(InventoryDbContext db, VehicleModel vehicle, CancellationToken token)
    {
        if (await db.VehicleModels.AnyAsync(x => x.Id != vehicle.Id && x.BrandKey == vehicle.BrandKey && x.ModelKey == vehicle.ModelKey, token))
            throw new BusinessRuleException("Aynı marka ve model zaten kayıtlı. Listeden mevcut aracı seçiniz.");
    }

    private static async Task ValidateLinkAsync(InventoryDbContext db, PartVehicleCompatibility link, CancellationToken token)
    {
        if (!await db.Parts.AnyAsync(x => x.Id == link.PartId, token))
            throw new BusinessRuleException("Seçilen parça artık bulunamıyor. Listeyi yenileyiniz.");
        if (!await db.VehicleModels.AnyAsync(x => x.Id == link.VehicleModelId, token))
            throw new BusinessRuleException("Seçilen araç modeli artık bulunamıyor. Listeyi yenileyiniz.");
        if (await db.PartVehicleCompatibilities.AnyAsync(x => x.Id != link.Id && x.PartId == link.PartId &&
            x.VehicleModelId == link.VehicleModelId && x.EngineKey == link.EngineKey &&
            x.YearFrom <= link.YearTo && x.YearTo >= link.YearFrom, token))
            throw new BusinessRuleException("Aynı parça, araç ve motor için çakışan bir yıl aralığı zaten kayıtlı.");
    }

    private static async Task SaveAsync(InventoryDbContext db, CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException)
        { throw new BusinessRuleException("Kayıt başka bir işlemde değişti. Listeyi yenileyip tekrar seçiniz."); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 } sqlite)
        {
            if (sqlite.Message.Contains("CompatibilityYearOverlap", StringComparison.Ordinal))
                throw new BusinessRuleException("Aynı parça, araç ve motor için çakışan bir yıl aralığı zaten kayıtlı.");
            throw new BusinessRuleException("Yinelenen veya ilişkili kayıt nedeniyle işlem yapılamadı. Listeyi yenileyiniz.");
        }
    }
}
