using Microsoft.EntityFrameworkCore;
using MTKGOS.Domain.Entities;

namespace MTKGOS.Infrastructure.Data;

public sealed partial class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<BusinessContact> Contacts => Set<BusinessContact>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleLine> SaleLines => Set<SaleLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var categories = modelBuilder.Entity<Category>();
        categories.HasKey(x => x.Id);
        categories.Property(x => x.Id).ValueGeneratedNever();
        categories.Property(x => x.Name).HasMaxLength(60).IsRequired();
        categories.Property(x => x.Version).IsConcurrencyToken();
        categories.HasIndex(x => x.Name).IsUnique();
        categories.HasData(
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Version = Guid.Parse("10000000-0000-0000-0000-000000000001"), Name = "Filtre" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), Version = Guid.Parse("10000000-0000-0000-0000-000000000002"), Name = "Fren" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), Version = Guid.Parse("10000000-0000-0000-0000-000000000003"), Name = "Ateşleme" },
            new { Id = Guid.Parse("00000000-0000-0000-0000-000000000004"), Version = Guid.Parse("10000000-0000-0000-0000-000000000004"), Name = "Motor" });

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
        movements.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        movements.HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        parts.Navigation(x => x.Movements).HasField("_movements").UsePropertyAccessMode(PropertyAccessMode.Field);
        movements.ToTable("StockMovements", table =>
        {
            table.HasCheckConstraint("CK_Movements_Quantity", "Quantity > 0");
            table.HasCheckConstraint("CK_Movements_Type", "Type IN (1, 2, 3, 4)");
        });

        var contacts = modelBuilder.Entity<BusinessContact>();
        contacts.ToTable("Contacts", t => t.HasCheckConstraint("CK_Contacts_Kind", "ContactKind IN (1, 2)"));
        contacts.HasKey(x => x.Id);
        contacts.Property(x => x.Id).ValueGeneratedNever();
        contacts.Property(x => x.Code).HasMaxLength(50).IsRequired();
        contacts.Property(x => x.Name).HasMaxLength(150).IsRequired();
        contacts.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        contacts.Property(x => x.Email).HasMaxLength(120).IsRequired();
        contacts.Property(x => x.Version).IsConcurrencyToken();
        contacts.HasDiscriminator<ContactKind>("ContactKind")
            .HasValue<Customer>(ContactKind.Customer).HasValue<Supplier>(ContactKind.Supplier);
        contacts.HasIndex("ContactKind", nameof(BusinessContact.Code)).IsUnique();

        var sales = modelBuilder.Entity<Sale>();
        sales.Property(x => x.Version).IsConcurrencyToken();
        sales.Property(x => x.CancellationReason).HasMaxLength(200).IsRequired();
        sales.HasKey(x => x.Id);
        sales.Property(x => x.Id).ValueGeneratedNever();
        sales.Property(x => x.Number).HasMaxLength(50).IsRequired();
        sales.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
        sales.HasIndex(x => x.Number).IsUnique();
        sales.HasIndex(x => x.RequestId).IsUnique();
        sales.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        sales.Property(x => x.TotalAmount).HasConversion(v => (long)(v * 100m), v => v / 100m);
        sales.ToTable("Sales", t => t.HasCheckConstraint("CK_Sales_Total", "TotalAmount >= 0 AND TotalAmount <= 99999999999999"));
        var lines = modelBuilder.Entity<SaleLine>();
        lines.HasKey(x => x.Id);
        lines.Property(x => x.Id).ValueGeneratedNever();
        lines.Property(x => x.PartCode).HasMaxLength(50).IsRequired();
        lines.Property(x => x.PartName).HasMaxLength(150).IsRequired();
        lines.Property(x => x.UnitPrice).HasConversion(v => (long)(v * 100m), v => v / 100m);
        lines.Ignore(x => x.LineTotal);
        lines.HasOne<Sale>().WithMany(x => x.Lines).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        sales.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        lines.HasOne<Part>().WithMany().HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Restrict);
        lines.HasIndex(x => new { x.SaleId, x.PartId }).IsUnique();
        lines.ToTable("SaleLines", t =>
        {
            t.HasCheckConstraint("CK_SaleLines_Quantity", "Quantity > 0");
            t.HasCheckConstraint("CK_SaleLines_Price", "UnitPrice >= 0 AND UnitPrice <= 99999999999");
        });
        ConfigureCompatibility(modelBuilder);
        ConfigureAccounts(modelBuilder);
    }
}
