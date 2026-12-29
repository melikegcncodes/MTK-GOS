using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Catalog;

// Interface uygulaması: ekranda seçilen veriyi kalıcı veritabanına bağlar.
public sealed class EfPartCatalog(string databasePath) : IPartCatalog
{
    private static readonly StringComparer CategoryNames = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        await db.Database.MigrateAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CategoryRow>> ListCategoriesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.Categories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CategoryRow(x.Id, x.Name, x.Version)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PartRow>> ListPartsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var categories = await db.Categories.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var parts = await db.Parts.AsNoTracking().OrderBy(x => x.Code).ToListAsync(cancellationToken);
        return parts.Select(x => new PartRow(x.Id, x.Code, x.Name, x.CategoryId,
            x.CategoryId is Guid id && categories.TryGetValue(id, out var name) ? name : "Kategorisiz",
            x.SalePrice, x.StockQuantity, x.CriticalStockLevel) { Version = x.Version }).ToList();
    }

    public async Task<Guid> CreateAsync(PartInput input, CancellationToken cancellationToken = default)
    {
        var part = new Part(input.Code, input.Name, input.SalePrice, input.CriticalStockLevel);
        part.SetCategory(input.CategoryId);
        await using var db = InventoryDatabase.Open(databasePath);
        await ValidateCategoryAsync(db, input.CategoryId, cancellationToken);
        if (await db.Parts.AnyAsync(x => x.Code == part.Code, cancellationToken))
            throw new BusinessRuleException("Bu parça kodu zaten kayıtlı. Başka bir kod giriniz.");
        db.Parts.Add(part);
        await SaveAsync(db, cancellationToken);
        return part.Id;
    }

    public async Task UpdateAsync(Guid id, PartInput input, CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var part = await db.Parts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessRuleException("Güncellenecek parça bulunamadı. Listeyi yenileyiniz.");
        if (input.ExpectedVersion == Guid.Empty || input.ExpectedVersion != part.Version)
            throw new BusinessRuleException("Parça siz düzenlerken değişmiş. Listeyi yenileyip tekrar seçiniz.");
        // Kimlik olan parça kodu bu ekranda değişmez; geçmiş kayıtların okunabilirliği korunur.
        if (!string.Equals(part.Code, input.Code?.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Mevcut parçanın kodu değiştirilemez.");
        await ValidateCategoryAsync(db, input.CategoryId, cancellationToken);
        part.UpdateDetails(input.Name, input.SalePrice, input.CriticalStockLevel);
        part.SetCategory(input.CategoryId);
        await SaveAsync(db, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var part = await db.Parts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessRuleException("Silinecek parça bulunamadı. Listeyi yenileyiniz.");
        if (part.StockQuantity != 0 || await db.StockMovements.AnyAsync(x => x.PartId == id, cancellationToken))
            throw new BusinessRuleException("Stoğu veya hareket geçmişi olan parça silinemez.");
        if (await db.PartVehicleCompatibilities.AnyAsync(x => x.PartId == id, cancellationToken))
            throw new BusinessRuleException("Araç uyumluluk kaydı olan parçayı silmeden önce bu ilişkileri kaldırınız.");
        db.Parts.Remove(part);
        await SaveAsync(db, cancellationToken);
    }

    public async Task<Guid> CreateCategoryAsync(string name, CancellationToken cancellationToken = default)
    {
        var category = new Category(name);
        await using var db = InventoryDatabase.Open(databasePath);
        // SQLite upper() yalnız ASCII dönüştürür. Türkçe karşılaştırmayı aynı
        // kuralla yapar, kontrol ve yazmayı seri transaction içinde tutarız.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await ValidateCategoryNameAsync(db, category.Name, null, cancellationToken);
        db.Categories.Add(category);
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return category.Id;
    }
    public async Task RenameCategoryAsync(Guid id, string name, Guid expectedVersion, CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessRuleException("Kategori bulunamadı.");
        if (expectedVersion == Guid.Empty || category.Version != expectedVersion) throw new BusinessRuleException("Kategori değişmiş. Listeyi yenileyiniz.");
        category.Rename(name);
        await ValidateCategoryNameAsync(db, category.Name, id, cancellationToken);
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
    public async Task DeleteCategoryAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BusinessRuleException("Kategori bulunamadı.");
        if (expectedVersion == Guid.Empty || category.Version != expectedVersion) throw new BusinessRuleException("Kategori değişmiş. Listeyi yenileyiniz.");
        if (await db.Parts.AnyAsync(x => x.CategoryId == id, cancellationToken)) throw new BusinessRuleException("Ürüne bağlı kategori silinemez.");
        db.Categories.Remove(category); await SaveAsync(db, cancellationToken);
    }
    private static async Task ValidateCategoryNameAsync(InventoryDbContext db, string name, Guid? exceptId, CancellationToken token)
    {
        var query = db.Categories.AsNoTracking();
        if (exceptId.HasValue) query = query.Where(x => x.Id != exceptId.Value);
        var names = await query.Select(x => x.Name).ToListAsync(token);
        if (names.Any(existing => CategoryNames.Equals(existing, name)))
            throw new BusinessRuleException("Kategori adı zaten kullanılıyor.");
    }

    private static async Task ValidateCategoryAsync(InventoryDbContext db, Guid id, CancellationToken token)
    {
        if (id == Guid.Empty || !await db.Categories.AnyAsync(x => x.Id == id, token))
            throw new BusinessRuleException("Listeden geçerli bir kategori seçiniz.");
    }

    private static async Task SaveAsync(InventoryDbContext db, CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException("Parça başka bir işlemde değişti. Listeyi yenileyip tekrar deneyiniz.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            // Veritabanı kısıtları, aynı anda gelen yinelenen kayıtları da engeller.
            throw new BusinessRuleException("Kayıt başka bir işlemle çakıştı veya ilişkili veri değişti. Listeyi yenileyip tekrar deneyiniz.");
        }
    }
}
