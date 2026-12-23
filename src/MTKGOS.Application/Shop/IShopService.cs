using MTKGOS.Application.Sales;

namespace MTKGOS.Application.Shop;

public interface IShopService
{
    Task<IReadOnlyList<ProductRow>> ListProductsAsync(CancellationToken token = default);
    Task<SaleSummary> PurchaseAsync(Guid requestId, IReadOnlyList<CheckoutLine> lines, CancellationToken token = default);
    Task<IReadOnlyList<SaleSummary>> ListMyOrdersAsync(CancellationToken token = default);
    Task<IReadOnlyList<SaleLineRow>> GetMyOrderLinesAsync(Guid saleId, CancellationToken token = default);
}
public sealed record ProductRow(Guid Id, string Code, string Name, string Category, decimal Price, int Stock);
