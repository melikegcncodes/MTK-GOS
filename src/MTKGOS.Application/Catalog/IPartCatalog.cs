namespace MTKGOS.Application.Catalog;

// Form EF Core'u bilmez; yalnızca bu sözleşme üzerinden işlem ister.
public interface IPartCatalog
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryRow>> ListCategoriesAsync(CancellationToken cancellationToken = default);
    Task<Guid> CreateCategoryAsync(string name, CancellationToken cancellationToken = default);
    Task RenameCategoryAsync(Guid id, string name, Guid expectedVersion, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(Guid id, Guid expectedVersion, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PartRow>> ListPartsAsync(CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(PartInput input, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, PartInput input, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

// DTO'lar arayüze gereken verileri taşır; izlenen EF nesneleri forma verilmez.
public sealed record CategoryRow(Guid Id, string Name, Guid Version = default);
public sealed record PartInput(string Code, string Name, Guid CategoryId, decimal SalePrice, int CriticalStockLevel, Guid ExpectedVersion = default);
public sealed record PartRow(Guid Id, string Code, string Name, Guid? CategoryId,
    string CategoryName, decimal SalePrice, int StockQuantity, int CriticalStockLevel)
{
    public Guid Version { get; init; }
    public string StockStatus => StockQuantity == 0 ? "Tükendi" : IsCritical ? "Kritik" : "Yeterli";
    public bool IsCritical => StockQuantity <= CriticalStockLevel;
}
