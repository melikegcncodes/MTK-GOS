using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

public sealed class VehicleModel : Entity
{
    public string Brand { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public string BrandKey { get; private set; } = string.Empty;
    public string ModelKey { get; private set; } = string.Empty;
    public Guid Version { get; private set; } = Guid.NewGuid();

    private VehicleModel() { }
    public VehicleModel(string brand, string model) => UpdateDetails(brand, model);

    public void UpdateDetails(string brand, string model)
    {
        // İki alanı da doğrulamadan nesneyi değiştirmeyiz.
        var validBrand = CompatibilityText.Required(brand, "Marka", 60);
        var validModel = CompatibilityText.Required(model, "Model", 80);
        Brand = validBrand;
        Model = validModel;
        BrandKey = CompatibilityText.Key(validBrand);
        ModelKey = CompatibilityText.Key(validModel);
        Version = Guid.NewGuid();
    }
}

internal static class CompatibilityText
{
    public static string Required(string? value, string caption, int maxLength)
    {
        var cleaned = string.Join(" ", (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (cleaned.Length == 0 || cleaned.Length > maxLength)
            throw new BusinessRuleException($"{caption} zorunludur ve en fazla {maxLength} karakter olabilir.");
        return cleaned;
    }

    // Görünen yazı korunur; benzersizlik için boşluk ve büyük/küçük harf farkı giderilir.
    public static string Key(string value) => value.Replace('ı', 'i').Replace('İ', 'I').ToUpperInvariant();
}
