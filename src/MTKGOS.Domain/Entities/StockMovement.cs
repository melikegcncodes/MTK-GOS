namespace MTKGOS.Domain.Entities;

public enum StockMovementType { Receipt = 1, Sale = 2, Issue = 3, SaleCancellation = 4 }

public sealed class StockMovement : Entity
{
    public Guid PartId { get; private set; }
    public Guid? SupplierId { get; private set; }
    public Guid? SaleId { get; private set; }
    public StockMovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }

    private StockMovement() { } // EF Core veriyi yüklerken kullanabilir.

    // Hareketleri yalnızca aynı katmandaki Part oluşturur; miktar pozitif saklanır.
    internal StockMovement(Guid partId, StockMovementType type, int quantity, string reference, Guid? saleId = null, Guid? supplierId = null)
    {
        PartId = partId;
        SaleId = saleId;
        SupplierId = supplierId;
        Type = type;
        Quantity = quantity;
        Reference = reference;
        OccurredAtUtc = DateTime.UtcNow;
    }
}
