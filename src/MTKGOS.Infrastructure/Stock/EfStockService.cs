using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Stock;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Domain.Entities;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Stock;

public sealed class EfStockService(string databasePath) : IStockService
{
    public async Task<IReadOnlyList<StockMovementRow>> ListMovementsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await (from movement in db.StockMovements.AsNoTracking()
                      join part in db.Parts.AsNoTracking() on movement.PartId equals part.Id
                      join contact in db.Contacts.OfType<Supplier>() on movement.SupplierId equals contact.Id into suppliers
                      from supplier in suppliers.DefaultIfEmpty()
                      orderby movement.OccurredAtUtc descending, movement.Id
                      select new StockMovementRow(movement.Id, part.Id, part.Code, part.Name,
                          movement.Type, movement.Quantity, movement.Reference, movement.OccurredAtUtc, movement.SupplierId, supplier == null ? "" : supplier.Name))
            .ToListAsync(cancellationToken);
    }

    public Task ReceiveAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default)
        => ChangeAsync(partId, quantity, reference, receipt: true, cancellationToken);

    public Task ReceiveFromSupplierAsync(Guid partId, int quantity, string reference, Guid supplierId, CancellationToken cancellationToken = default)
        => ChangeAsync(partId, quantity, reference, true, cancellationToken, supplierId);

    public Task IssueAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default)
        => ChangeAsync(partId, quantity, reference, receipt: false, cancellationToken);

    private static async Task SaveAsync(InventoryDbContext db, CancellationToken token)
    {
        try
        {
            // UPDATE stok + INSERT hareket tek SaveChanges transaction'ında kaydedilir.
            // Herhangi biri başarısızsa diğeri de geri alınır.
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException("Bu parçanın stoğu başka bir işlemde değişti. Yenile düğmesine basıp tekrar deneyiniz.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new BusinessRuleException("Stok hareketi kaydedilemedi. Stok ve hareket kaydı birlikte geri alındı. Listeyi yenileyiniz.");
        }
    }

    private async Task ChangeAsync(Guid partId, int quantity, string reference, bool receipt, CancellationToken token, Guid? supplierId = null)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var part = await db.Parts.SingleOrDefaultAsync(x => x.Id == partId, token)
            ?? throw new BusinessRuleException("İşlem yapılacak parça bulunamadı. Listeden geçerli bir parça seçiniz.");
        // Gerçek miktar DB'den yeniden okunur; ekrandaki eski stok değerine güvenilmez.
        if (supplierId is Guid supplier)
        {
            BusinessContact contact = await db.Contacts.SingleOrDefaultAsync(x => x.Id == supplier, token)
                ?? throw new BusinessRuleException("Tedarikçi bulunamadı. Listeyi yenileyiniz.");
            contact.ValidateOperation(StockMovementType.Receipt);
        }
        if (receipt) part.ReceiveStock(quantity, reference, supplierId);
        else part.IssueStock(quantity, reference);
        await SaveAsync(db, token);
    }

    public async Task<int> CountTodayAsync(CancellationToken cancellationToken = default)
    {
        // Yerel günün sınırlarını UTC'ye çeviririz; veritabanındaki zamanlar UTC'dir.
        var localDay = DateTime.Today;
        var start = localDay.ToUniversalTime();
        var end = localDay.AddDays(1).ToUniversalTime();
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.StockMovements.CountAsync(x => x.OccurredAtUtc >= start && x.OccurredAtUtc < end, cancellationToken);
    }
}
