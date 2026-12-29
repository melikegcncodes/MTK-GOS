using MTKGOS.Application.Catalog;

namespace MTKGOS.Application.AI;

// Yalnız öneri üretir; stok veya satış değiştiren bir metot içermez.
public interface IStockAdvisor
{
    Task<StockAdvice> AdviseAsync(StockAdviceSnapshot snapshot, CancellationToken token = default);
}

public sealed record AdvisorStockRow(string Code, string Name, int Stock, int CriticalLevel)
{
    public int GapToThreshold => Math.Max(0, CriticalLevel - Stock);
}

public sealed record StockAdviceSnapshot(DateTimeOffset CapturedAtUtc, int TotalParts, int CriticalParts,
    IReadOnlyList<AdvisorStockRow> Items)
{
    public string Question { get; init; } = "";
    public const int MaximumItems = 30;

    // Kimlik, müşteri/tedarikçi iletişimi, satış ve fiyat bilgileri modele taşınmaz.
    public static StockAdviceSnapshot Capture(IReadOnlyList<PartRow> parts, string question = "")
    {
        var critical = parts.Where(x => x.IsCritical).ToArray();
        var rows = critical.OrderByDescending(x => (long)x.CriticalStockLevel - x.StockQuantity)
            .ThenBy(x => x.Code, StringComparer.Ordinal).Take(MaximumItems)
            .Select(x => new AdvisorStockRow(x.Code, x.Name, x.StockQuantity, x.CriticalStockLevel)).ToArray();
        return new StockAdviceSnapshot(DateTimeOffset.UtcNow, parts.Count, critical.Length, Array.AsReadOnly(rows)) { Question = question.Trim() };
    }
}

public sealed record StockAdvice(string Text, string Model, DateTimeOffset CompletedAtUtc);

public sealed class StockAdvisorException(string message) : Exception(message);
