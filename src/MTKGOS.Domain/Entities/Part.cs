using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public sealed class Part : Entity
{
    private readonly List<StockMovement> _movements = [];

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? CategoryId { get; private set; }
    public decimal SalePrice { get; private set; }
    public int CriticalStockLevel { get; private set; }
    public int StockQuantity { get; private set; }
    // EF eski sürümle güncelleme yapılmasını bu değerle fark eder.
    public Guid Version { get; private set; } = Guid.NewGuid();
    public bool IsCritical => StockQuantity <= CriticalStockLevel;

    // AsReadOnly, dışarıdan listeye hareket eklenmesini veya silinmesini engeller.
    public IReadOnlyList<StockMovement> Movements => _movements.AsReadOnly();

    private Part() { }

    public Part(string code, string name, decimal salePrice, int criticalStockLevel)
    {
        Code = RequiredText(code, "Parça kodu", 50).ToUpperInvariant();
        UpdateDetails(name, salePrice, criticalStockLevel);
    }

    public void UpdateDetails(string name, decimal salePrice, int criticalStockLevel)
    {
        // Önce bütün girdileri kontrol et: hatalı güncelleme nesneyi yarım bırakmasın.
        var validName = RequiredText(name, "Parça adı", 150);
        if (salePrice < 0 || salePrice > 999_999_999.99m || decimal.Round(salePrice, 2) != salePrice)
            throw new BusinessRuleException("Fiyat 0–999.999.999,99 arasında ve en fazla iki ondalık basamaklı olmalıdır.");
        if (criticalStockLevel < 0)
            throw new BusinessRuleException("Kritik stok seviyesi negatif olamaz.");

        Name = validName;
        SalePrice = salePrice;
        CriticalStockLevel = criticalStockLevel;
        Version = Guid.NewGuid();
    }

    public void SetCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new BusinessRuleException("Bir kategori seçmelisiniz.");
        CategoryId = categoryId;
        Version = Guid.NewGuid();
    }

    public void ReceiveStock(int quantity, string reference, Guid? supplierId = null)
    {
        ValidateQuantity(quantity);
        var validReference = RequiredText(reference, "İşlem açıklaması", 200);
        if (quantity > int.MaxValue - StockQuantity)
            throw new BusinessRuleException("Stok miktarı desteklenen sınırı aşıyor.");

        _movements.Add(new StockMovement(Id, StockMovementType.Receipt, quantity, validReference, supplierId: supplierId));
        StockQuantity += quantity;
        Version = Guid.NewGuid();
    }

    public void RestoreCancelledSale(int quantity, string reference, Guid saleId)
    {
        ValidateQuantity(quantity);
        var validReference = RequiredText(reference, "İptal açıklaması", 200);
        if (saleId == Guid.Empty || quantity > int.MaxValue - StockQuantity)
            throw new BusinessRuleException("Satış iadesi stok sınırını aşıyor veya satış geçersiz.");
        _movements.Add(new StockMovement(Id, StockMovementType.SaleCancellation, quantity, validReference, saleId));
        StockQuantity += quantity; Version = Guid.NewGuid();
    }

    public void SellStock(int quantity, string reference, Guid? saleId = null) => RemoveStock(quantity, reference, StockMovementType.Sale, saleId);

    // Depo çıkışı finansal satış değildir; hareket türü ayrı tutulur.
    public void IssueStock(int quantity, string reference) => RemoveStock(quantity, reference, StockMovementType.Issue);

    private void RemoveStock(int quantity, string reference, StockMovementType type, Guid? saleId = null)
    {
        ValidateQuantity(quantity);
        var validReference = RequiredText(reference, "İşlem açıklaması", 200);
        if (quantity > StockQuantity)
            throw new BusinessRuleException($"Yetersiz stok. Mevcut: {StockQuantity}, istenen: {quantity}.");

        _movements.Add(new StockMovement(Id, type, quantity, validReference, saleId));
        StockQuantity -= quantity;
        Version = Guid.NewGuid();
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new BusinessRuleException("İşlem miktarı sıfırdan büyük olmalıdır.");
    }

    private static string RequiredText(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength)
            throw new BusinessRuleException($"{label} zorunludur ve en fazla {maxLength} karakter olabilir.");
        return trimmed;
    }
}
