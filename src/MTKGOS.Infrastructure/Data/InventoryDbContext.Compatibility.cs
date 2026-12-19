using Microsoft.EntityFrameworkCore;
using MTKGOS.Domain.Entities;

namespace MTKGOS.Infrastructure.Data;

public sealed partial class InventoryDbContext
{
    public DbSet<VehicleModel> VehicleModels => Set<VehicleModel>();
    public DbSet<PartVehicleCompatibility> PartVehicleCompatibilities => Set<PartVehicleCompatibility>();

    private static void ConfigureCompatibility(ModelBuilder modelBuilder)
    {
        var vehicles = modelBuilder.Entity<VehicleModel>();
        vehicles.HasKey(x => x.Id);
        vehicles.Property(x => x.Id).ValueGeneratedNever();
        vehicles.Property(x => x.Brand).HasMaxLength(60).IsRequired();
        vehicles.Property(x => x.Model).HasMaxLength(80).IsRequired();
        vehicles.Property(x => x.BrandKey).HasMaxLength(60).IsRequired();
        vehicles.Property(x => x.ModelKey).HasMaxLength(80).IsRequired();
        vehicles.Property(x => x.Version).IsConcurrencyToken();
        vehicles.HasIndex(x => new { x.BrandKey, x.ModelKey }).IsUnique();
        vehicles.ToTable("VehicleModels", t =>
        {
            t.HasCheckConstraint("CK_Vehicles_Brand", "length(trim(Brand)) BETWEEN 1 AND 60");
            t.HasCheckConstraint("CK_Vehicles_Model", "length(trim(Model)) BETWEEN 1 AND 80");
        });

        var links = modelBuilder.Entity<PartVehicleCompatibility>();
        links.HasKey(x => x.Id);
        links.Property(x => x.Id).ValueGeneratedNever();
        links.Property(x => x.Engine).HasMaxLength(100).IsRequired();
        links.Property(x => x.EngineKey).HasMaxLength(100).IsRequired();
        links.Property(x => x.Version).IsConcurrencyToken();
        links.HasOne<Part>().WithMany().HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Restrict);
        links.HasOne<VehicleModel>().WithMany().HasForeignKey(x => x.VehicleModelId).OnDelete(DeleteBehavior.Restrict);
        links.HasIndex(x => new { x.PartId, x.VehicleModelId, x.EngineKey, x.YearFrom, x.YearTo }).IsUnique();
        links.ToTable("PartVehicleCompatibilities", t =>
        {
            t.HasCheckConstraint("CK_Compatibility_Years", "YearFrom >= 1900 AND YearTo <= 2100 AND YearFrom <= YearTo");
            t.HasCheckConstraint("CK_Compatibility_Engine", "length(trim(Engine)) BETWEEN 1 AND 100");
        });
    }
}
