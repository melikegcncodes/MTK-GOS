using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Data;

namespace MTKGOS.Infrastructure.Sales;

public sealed class EfSalesService(string databasePath) : ISalesService
{
    public async Task<SaleSummary> CheckoutAsync(CheckoutRequest request, CancellationToken token = default)
    {
        if (request.Lines is null) throw new BusinessRuleException("Geçerli bir sepet gereklidir.");
        // Bekleme sırasında çağıranın listeyi değiştirmesi kayıt içeriğini değiştirmesin.
        request = request with { Lines = request.Lines.ToArray() };
        if (request.RequestId == Guid.Empty || request.CustomerId == Guid.Empty || request.Lines is null ||
            request.Lines.Count == 0 || request.Lines.Count > 100 ||
            request.Lines.Any(x => x.PartId == Guid.Empty || x.Quantity <= 0) ||
            request.Lines.Select(x => x.PartId).Distinct().Count() != request.Lines.Count)
            throw new BusinessRuleException("Geçerli müşteri ve 1–100 farklı parçadan oluşan sepet gereklidir.");
        var completed = await FindCompletedAsync(request, token);
        if (completed is not null) return completed;

        await using var db = InventoryDatabase.Open(databasePath);
        var customer = await db.Contacts.OfType<Customer>().SingleOrDefaultAsync(x => x.Id == request.CustomerId, token)
            ?? throw new BusinessRuleException("Geçerli bir müşteri seçiniz.");
        customer.ValidateOperation(StockMovementType.Sale);
        var ids = request.Lines.Select(x => x.PartId).ToList();
        var parts = await db.Parts.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, token);
        var items = new List<SaleItem>();
        foreach (var line in request.Lines)
        {
            if (!parts.TryGetValue(line.PartId, out var part))
                throw new BusinessRuleException("Sepetteki bir parça bulunamadı. Sepeti yenileyiniz.");
            if (line.ExpectedUnitPrice != part.SalePrice)
                throw new BusinessRuleException($"{part.Code} fiyatı değişti. Satırı kaldırıp yeniden ekleyiniz.");
            if (part.StockQuantity < line.Quantity)
                throw new BusinessRuleException($"{part.Code}: Yetersiz stok. Mevcut: {part.StockQuantity}, istenen: {line.Quantity}.");
            items.Add(new SaleItem(part.Id, part.Code, part.Name, line.Quantity, part.SalePrice));
        }
        var sale = new Sale(request.RequestId, customer.Id, customer.Name, items);
        foreach (var line in request.Lines)
            parts[line.PartId].SellStock(line.Quantity, $"Satış {sale.Number}", sale.Id);
        db.Sales.Add(sale);
        try
        {
            // Satış başlığı, bütün satırlar, stoklar ve hareketler tek transaction'dadır.
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            // Aynı isteğin başarılı cevabı kaybolduysa ikinci satış oluşturmayız.
            completed = await FindCompletedAsync(request, token);
            if (completed is not null) return completed;
            throw new BusinessRuleException("Satış kaydedilemedi; sepetin tamamı geri alındı. Stok/fiyat değişmiş olabilir. Yenileyip tekrar deneyiniz.");
        }
        return Summary(sale);
    }

    private async Task<SaleSummary?> FindCompletedAsync(CheckoutRequest request, CancellationToken token)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var existing = await db.Sales.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.RequestId == request.RequestId, token);
        if (existing is null) return null;
        var original = existing.Lines.Select(x => new CheckoutLine(x.PartId, x.Quantity, x.UnitPrice)).OrderBy(x => x.PartId);
        if (existing.CustomerId != request.CustomerId || !original.SequenceEqual(request.Lines.OrderBy(x => x.PartId)))
            throw new BusinessRuleException("Bu işlem kimliği daha önce farklı bir sepet için kullanılmış.");
        return Summary(existing);
    }

    public async Task<IReadOnlyList<SaleSummary>> ListAsync(CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.Sales.AsNoTracking().OrderByDescending(x => x.OccurredAtUtc)
            .Select(x => new SaleSummary(x.Id, x.Number, x.CustomerName, x.OccurredAtUtc, x.TotalAmount) { IsCancelled = x.IsCancelled, Version = x.Version, CancellationReason = x.CancellationReason }).ToListAsync(token);
    }
    public async Task<IReadOnlyList<SaleLineRow>> GetLinesAsync(Guid saleId, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.SaleLines.AsNoTracking().Where(x => x.SaleId == saleId).OrderBy(x => x.PartCode)
            .Select(x => new SaleLineRow(x.PartCode, x.PartName, x.Quantity, x.UnitPrice)).ToListAsync(token);
    }
    public async Task<decimal> TodayRevenueAsync(CancellationToken token = default)
    {
        var day = DateTime.Today;
        var start = day.ToUniversalTime();
        var end = day.AddDays(1).ToUniversalTime();
        await using var db = InventoryDatabase.Open(databasePath);
        var amounts = await db.Sales.AsNoTracking().Where(x => x.OccurredAtUtc >= start && x.OccurredAtUtc < end && !x.IsCancelled)
            .Select(x => x.TotalAmount).ToListAsync(token);
        return amounts.Sum();
    }
    public async Task CancelAsync(Guid saleId, string reason, Guid expectedVersion, CancellationToken token = default)
    {
        await using var db = InventoryDatabase.Open(databasePath);
        var sale = await db.Sales.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == saleId, token)
            ?? throw new BusinessRuleException("Satış bulunamadı.");
        if (expectedVersion == Guid.Empty || sale.Version != expectedVersion)
            throw new BusinessRuleException("Satış siz incelerken değişmiş. Listeyi yenileyiniz.");
        sale.Cancel(reason);
        var ids = sale.Lines.Select(x => x.PartId).ToArray();
        var parts = await db.Parts.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, token);
        foreach (var line in sale.Lines)
            parts[line.PartId].RestoreCancelledSale(line.Quantity, "Satış iptali " + sale.Number, sale.Id);
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        { throw new BusinessRuleException("Satış iptali kaydedilemedi; tüm değişiklikler geri alındı. Listeyi yenileyiniz."); }
    }
    private static SaleSummary Summary(Sale sale) => new(sale.Id, sale.Number, sale.CustomerName, sale.OccurredAtUtc, sale.TotalAmount)
    { IsCancelled = sale.IsCancelled, Version = sale.Version, CancellationReason = sale.CancellationReason };
}
