using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Application.Sales;

// Dictionary aynı parçanın iki ayrı satırda stok kontrolünü aşmasını önler.
public sealed class SaleCart
{
    private readonly Dictionary<Guid, CartRow> _items = [];
    public IReadOnlyList<CartRow> Items => _items.Values.OrderBy(x => x.Code).ToList();
    public decimal Total => _items.Values.Sum(x => x.LineTotal);

    public void Add(PartRow part, int quantity)
    {
        if (quantity <= 0) throw new BusinessRuleException("Miktar pozitif tam sayı olmalıdır.");
        _items.TryGetValue(part.Id, out var existing);
        if (existing is not null && existing.UnitPrice != part.SalePrice)
            throw new BusinessRuleException("Parça fiyatı değişmiş. İlgili satırı kaldırıp yeniden ekleyiniz.");
        var sum = (long)(existing?.Quantity ?? 0) + quantity;
        if (sum > int.MaxValue || sum > part.StockQuantity)
            throw new BusinessRuleException($"Yetersiz stok. Mevcut: {part.StockQuantity}.");
        if (existing is null && _items.Count >= 100)
            throw new BusinessRuleException("Sepete en fazla 100 farklı parça eklenebilir.");
        var row = new CartRow(part.Id, part.Code, part.Name, (int)sum, part.SalePrice);
        var total = Total - (existing?.LineTotal ?? 0) + row.LineTotal;
        if (total > Sale.MaximumTotal)
            throw new BusinessRuleException("Sepet toplamı desteklenen sınırı aşıyor.");
        _items[part.Id] = row;
    }
    public void Remove(Guid id) => _items.Remove(id);
    public void Clear() => _items.Clear();
    public IReadOnlyList<CheckoutLine> ToRequestLines() => Items.Select(x => new CheckoutLine(x.PartId, x.Quantity, x.UnitPrice)).ToList();
}

public sealed record CartRow(Guid PartId, string Code, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
