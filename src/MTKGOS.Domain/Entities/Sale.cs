using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public sealed class Sale : Entity
{
    public const decimal MaximumTotal = 999_999_999_999.99m;
    private readonly List<SaleLine> _lines = [];
    public bool IsCancelled { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string CancellationReason { get; private set; } = "";
    public Guid Version { get; private set; } = Guid.NewGuid();
    public void Cancel(string reason)
    {
        if (IsCancelled) throw new BusinessRuleException("Satış zaten iptal edilmiş.");
        var value = reason?.Trim() ?? "";
        if (value.Length is < 1 or > 200) throw new BusinessRuleException("İptal gerekçesi 1–200 karakter olmalıdır.");
        CancellationReason = value; IsCancelled = true; CancelledAtUtc = DateTime.UtcNow; Version = Guid.NewGuid();
    }
    public Guid RequestId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string Number { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public decimal TotalAmount { get; private set; }
    public IReadOnlyList<SaleLine> Lines => _lines.AsReadOnly();
    private Sale() { }

    public Sale(Guid requestId, Guid customerId, string customerName, IEnumerable<SaleItem> items)
    {
        if (requestId == Guid.Empty || customerId == Guid.Empty)
            throw new BusinessRuleException("Satış isteği ve müşteri bilgisi geçerli olmalıdır.");
        var list = items.ToList();
        if (list.Count == 0 || list.Count > 100 || list.Select(x => x.PartId).Distinct().Count() != list.Count)
            throw new BusinessRuleException("Sepette 1–100 farklı parça olmalıdır.");
        RequestId = requestId;
        CustomerId = customerId;
        if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > 150)
            throw new BusinessRuleException("Satış için geçerli müşteri adı gereklidir.");
        CustomerName = customerName;
        Number = "S-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        OccurredAtUtc = DateTime.UtcNow;
        foreach (var item in list)
            _lines.Add(new SaleLine(Id, item));
        TotalAmount = _lines.Sum(x => x.LineTotal);
        if (TotalAmount > MaximumTotal)
            throw new BusinessRuleException("Sepet toplamı desteklenen tutar sınırını aşıyor.");
    }
}

public sealed record SaleItem(Guid PartId, string PartCode, string PartName, int Quantity, decimal UnitPrice);

public sealed class SaleLine : Entity
{
    public Guid SaleId { get; private set; }
    public Guid PartId { get; private set; }
    public string PartCode { get; private set; } = string.Empty;
    public string PartName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;
    private SaleLine() { }

    internal SaleLine(Guid saleId, SaleItem item)
    {
        if (item.PartId == Guid.Empty || string.IsNullOrWhiteSpace(item.PartCode) ||
            string.IsNullOrWhiteSpace(item.PartName) || item.PartCode.Length > 50 || item.PartName.Length > 150 || item.Quantity <= 0 || item.UnitPrice < 0 ||
            item.UnitPrice > 999_999_999.99m || decimal.Round(item.UnitPrice, 2) != item.UnitPrice)
            throw new BusinessRuleException("Satış satırında geçerli parça, miktar ve fiyat bulunmalıdır.");
        if (item.UnitPrice * item.Quantity > Sale.MaximumTotal)
            throw new BusinessRuleException("Satır tutarı desteklenen sınırı aşıyor.");
        SaleId = saleId;
        PartId = item.PartId;
        // İşlem anındaki ad ve fiyat saklanır; katalog değişince geçmiş satış değişmez.
        PartCode = item.PartCode;
        PartName = item.PartName;
        Quantity = item.Quantity;
        UnitPrice = item.UnitPrice;
    }
}
