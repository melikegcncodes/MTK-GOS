using MTKGOS.Domain.Exceptions;

namespace MTKGOS.Domain.Entities;

// Parça ve araç ayrı varlıklardır. Bu sınıf yalnızca aralarındaki uyumluluk kaydıdır.
public sealed class PartVehicleCompatibility : Entity
{
    public const int MinimumYear = 1900;
    public const int MaximumYear = 2100;
    public Guid PartId { get; private set; }
    public Guid VehicleModelId { get; private set; }
    public string Engine { get; private set; } = string.Empty;
    public string EngineKey { get; private set; } = string.Empty;
    public int YearFrom { get; private set; }
    public int YearTo { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();

    private PartVehicleCompatibility() { }
    public PartVehicleCompatibility(Guid partId, Guid vehicleModelId, string engine, int yearFrom, int yearTo)
        => UpdateDetails(partId, vehicleModelId, engine, yearFrom, yearTo);

    public void UpdateDetails(Guid partId, Guid vehicleModelId, string engine, int yearFrom, int yearTo)
    {
        if (partId == Guid.Empty || vehicleModelId == Guid.Empty)
            throw new BusinessRuleException("Listeden bir parça ve bir araç modeli seçiniz.");
        var validEngine = CompatibilityText.Required(engine, "Motor bilgisi", 100);
        if (yearFrom < MinimumYear || yearTo > MaximumYear || yearFrom > yearTo)
            throw new BusinessRuleException($"Yıllar {MinimumYear}–{MaximumYear} arasında olmalı; başlangıç yılı bitiş yılını geçmemelidir.");
        PartId = partId;
        VehicleModelId = vehicleModelId;
        Engine = validEngine;
        EngineKey = CompatibilityText.Key(validEngine);
        YearFrom = yearFrom;
        YearTo = yearTo;
        Version = Guid.NewGuid();
    }
}
