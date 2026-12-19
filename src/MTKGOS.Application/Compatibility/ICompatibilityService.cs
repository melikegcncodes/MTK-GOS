namespace MTKGOS.Application.Compatibility;

public interface ICompatibilityService
{
    Task<IReadOnlyList<VehicleModelRow>> ListVehiclesAsync(CancellationToken token = default);
    Task<Guid> CreateVehicleAsync(VehicleModelInput input, CancellationToken token = default);
    Task UpdateVehicleAsync(Guid id, VehicleModelInput input, Guid expectedVersion, CancellationToken token = default);
    Task DeleteVehicleAsync(Guid id, Guid expectedVersion, CancellationToken token = default);
    Task<IReadOnlyList<CompatibilityRow>> ListLinksAsync(CompatibilityFilter? filter = null, CancellationToken token = default);
    Task<Guid> CreateLinkAsync(CompatibilityInput input, CancellationToken token = default);
    Task UpdateLinkAsync(Guid id, CompatibilityInput input, Guid expectedVersion, CancellationToken token = default);
    Task DeleteLinkAsync(Guid id, Guid expectedVersion, CancellationToken token = default);
}

public sealed record VehicleModelInput(string Brand, string Model);
public sealed record VehicleModelRow(Guid Id, string Brand, string Model, Guid Version)
{
    public string DisplayName => Brand + " / " + Model;
}
public sealed record CompatibilityInput(Guid PartId, Guid VehicleModelId, string Engine, int YearFrom, int YearTo);
public sealed record CompatibilityRow(Guid Id, Guid PartId, Guid VehicleModelId, string PartCode,
    string PartName, string Brand, string Model, string Engine, int YearFrom, int YearTo, Guid Version)
{
    public string VehicleName => Brand + " / " + Model;
}
public sealed record CompatibilityFilter(Guid? VehicleModelId = null, int Year = 0, string Search = "")
{
    // Aynı filtre, veritabanı sonucunda ve ekrandaki önbellekte kullanılır.
    public bool Matches(CompatibilityRow row)
    {
        if (VehicleModelId is Guid id && row.VehicleModelId != id) return false;
        if (Year != 0 && (Year < row.YearFrom || Year > row.YearTo)) return false;
        var query = Search?.Trim() ?? "";
        return query.Length == 0 || string.Join(" ", row.PartCode, row.PartName,
            row.Brand, row.Model, row.Engine).Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
