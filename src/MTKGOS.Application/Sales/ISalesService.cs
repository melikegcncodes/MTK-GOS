namespace MTKGOS.Application.Sales;

public interface ISalesService
{
    Task<SaleSummary> CheckoutAsync(CheckoutRequest request, CancellationToken token = default);
    Task<IReadOnlyList<SaleSummary>> ListAsync(CancellationToken token = default);
    Task<IReadOnlyList<SaleLineRow>> GetLinesAsync(Guid saleId, CancellationToken token = default);
    Task<decimal> TodayRevenueAsync(CancellationToken token = default);
}
public sealed record CheckoutLine(Guid PartId, int Quantity, decimal ExpectedUnitPrice);
public sealed record CheckoutRequest(Guid RequestId, Guid CustomerId, IReadOnlyList<CheckoutLine> Lines);
public sealed record SaleSummary(Guid Id, string Number, string CustomerName, DateTime OccurredAtUtc, decimal TotalAmount)
{
    public DateTime LocalTime => DateTime.SpecifyKind(OccurredAtUtc, DateTimeKind.Utc).ToLocalTime();
}
public sealed record SaleLineRow(string PartCode, string PartName, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
