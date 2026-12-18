using Microsoft.EntityFrameworkCore;
using MTKGOS.Domain.Entities;

namespace MTKGOS.Infrastructure.Data;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var categories = modelBuilder.Entity<Category>();
        categories.HasKey(x => x.Id);
        categories.Property(x => x.Id).ValueGeneratedNever();
        categories.Property(x => x.Name).HasMaxLength(60).IsRequired();
        categories.HasIndex(x => x.Name).IsUnique();
        categories.HasData(
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Name = "Filtre" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), Name = "Fren" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), Name = "Ateşleme" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000004"), Name = "Motor" });

        var parts = modelBuilder.Entity<Part>();
        parts.HasKey(x => x.Id);
        parts.Property(x => x.Id).ValueGeneratedNever();
        parts.Property(x => x.Code).HasMaxLength(50).IsRequired();
        parts.HasIndex(x => x.Code).IsUnique();
        parts.Property(x => x.Name).HasMaxLength(150).IsRequired();
        parts.Property(x => x.Version).IsConcurrencyToken();
        // C# tarafında decimal, SQLite tarafında tam sayı kuruş: parasal hassasiyet korunur.
        parts.Property(x => x.SalePrice).HasConversion(v => (long)(v * 100m), v => v / 100m);
        parts.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        parts.Ignore(x => x.IsCritical);
        parts.ToTable("Parts", table =>
        {
            table.HasCheckConstraint("CK_Parts_Stock", "StockQuantity >= 0");
            table.HasCheckConstraint("CK_Parts_Critical", "CriticalStockLevel >= 0");
            table.HasCheckConstraint("CK_Parts_Price", "SalePrice >= 0 AND SalePrice <= 99999999999");
        });

        var movements = modelBuilder.Entity<StockMovement>();
        movements.HasKey(x => x.Id);
        // Kimlikleri Entity üretir; EF yeni hareketi mevcut bir satır sanmamalıdır.
        movements.Property(x => x.Id).ValueGeneratedNever();
        movements.Property(x => x.Reference).HasMaxLength(200).IsRequired();
        movements.HasOne<Part>().WithMany(x => x.Movements).HasForeignKey(x => x.PartId)
            .OnDelete(DeleteBehavior.Restrict);
        parts.Navigation(x => x.Movements).HasField("_movements").UsePropertyAccessMode(PropertyAccessMode.Field);
        movements.ToTable("StockMovements", table =>
        {
            table.HasCheckConstraint("CK_Movements_Quantity", "Quantity > 0");
            table.HasCheckConstraint("CK_Movements_Type", "Type IN (1, 2, 3)");
        });
    }
}
