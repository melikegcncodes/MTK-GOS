using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.Sales;
using MTKGOS.Application.Shop;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Sales;

namespace MTKGOS.Infrastructure.Shop;

public sealed class EfShopService(string databasePath, EfAccountService accounts, UserSession session) : IShopService
{
    public async Task<IReadOnlyList<ProductRow>> ListProductsAsync(CancellationToken token = default)
    {
        await accounts.RequireSessionAsync(session, AccountRole.User, token);
        var parts = await new EfPartCatalog(databasePath).ListPartsAsync(token);
        return parts.Select(x => new ProductRow(x.Id, x.Code, x.Name, x.CategoryName, x.SalePrice, x.StockQuantity)).ToList();
    }
    public async Task<SaleSummary> PurchaseAsync(Guid requestId, IReadOnlyList<CheckoutLine> lines, CancellationToken token = default)
    {
        await accounts.RequireSessionAsync(session, AccountRole.User, token);
        // The authenticated account determines the customer; no customer selection
        // or client-supplied prices can charge another person's account.
        return await new EfSalesService(databasePath).CheckoutAsync(new CheckoutRequest(requestId, session.CustomerId!.Value, lines), token);
    }
    public async Task<IReadOnlyList<SaleSummary>> ListMyOrdersAsync(CancellationToken token = default)
    {
        await accounts.RequireSessionAsync(session, AccountRole.User, token);
        await using var db = InventoryDatabase.Open(databasePath);
        return await db.Sales.AsNoTracking().Where(x => x.CustomerId == session.CustomerId)
            .OrderByDescending(x => x.OccurredAtUtc)
            .Select(x => new SaleSummary(x.Id, x.Number, x.CustomerName, x.OccurredAtUtc, x.TotalAmount) { IsCancelled = x.IsCancelled, Version = x.Version, CancellationReason = x.CancellationReason }).ToListAsync(token);
    }
    public async Task<IReadOnlyList<SaleLineRow>> GetMyOrderLinesAsync(Guid saleId, CancellationToken token = default)
    {
        await accounts.RequireSessionAsync(session, AccountRole.User, token);
        await using var db = InventoryDatabase.Open(databasePath);
        if (!await db.Sales.AnyAsync(x => x.Id == saleId && x.CustomerId == session.CustomerId, token))
            throw new BusinessRuleException("Satın alma kaydı bulunamadı.");
        return await db.SaleLines.AsNoTracking().Where(x => x.SaleId == saleId)
            .OrderBy(x => x.PartCode).Select(x => new SaleLineRow(x.PartCode, x.PartName, x.Quantity, x.UnitPrice)).ToListAsync(token);
    }
}
