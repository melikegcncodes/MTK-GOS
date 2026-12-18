using MTKGOS.Domain.Entities;

namespace MTKGOS.Application.Stock;

public interface IStockService
{
    Task<IReadOnlyList<StockMovementRow>> ListMovementsAsync(CancellationToken cancellationToken = default);
    Task ReceiveAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default);
    Task IssueAsync(Guid partId, int quantity, string reference, CancellationToken cancellationToken = default);
    Task<int> CountTodayAsync(CancellationToken cancellationToken = default);
}

public sealed record StockMovementRow(Guid Id, Guid PartId, string PartCode, string PartName,
    StockMovementType Type, int Quantity, string Reference, DateTime OccurredAtUtc)
{
    public DateTime LocalTime => DateTime.SpecifyKind(OccurredAtUtc, DateTimeKind.Utc).ToLocalTime();
    public int Change => Type == StockMovementType.Receipt ? Quantity : -Quantity;
    public string Operation => Type switch
    {
        StockMovementType.Receipt => "Giriş",
        StockMovementType.Issue => "Çıkış",
        StockMovementType.Sale => "Satış çıkışı",
        _ => "Bilinmeyen"
    };
}
