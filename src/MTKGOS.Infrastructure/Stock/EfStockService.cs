using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Stock;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Stock;

public sealed class EfStockService(string databasePath) : IStockService
{
    public async Task<IReadOnlyList<StockMovementRow>> ListMovementsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await (from movement in db.StockMovements.AsNoTracking()
                      join part in db.Parts.AsNoTracking() on movement.PartId equals part.Id
                      orderby movement.OccurredAtUtc descending, movement.Id
                      select new StockMovementRow(movement.Id, part.Id, part.Code, part.Name,
                          movement.Type, movement.Quantity, movement.Reference, movement.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task ReceiveAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default)
        => ChangeAsync(partId, quantity, reference, receipt: true, cancellationToken);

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

    private async Task ChangeAsync(Guid partId, int quantity, string reference, bool receipt, CancellationToken token)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var part = await db.Parts.SingleOrDefaultAsync(x => x.Id == partId, token)
            ?? throw new BusinessRuleException("İşlem yapılacak parça bulunamadı. Listeden geçerli bir parça seçiniz.");
        // Gerçek miktar DB'den yeniden okunur; ekrandaki eski stok değerine güvenilmez.
        if (receipt) part.ReceiveStock(quantity, reference);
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
