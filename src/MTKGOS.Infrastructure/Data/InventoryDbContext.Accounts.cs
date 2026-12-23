using Microsoft.EntityFrameworkCore;
using MTKGOS.Domain.Entities;

namespace MTKGOS.Infrastructure.Data;

public sealed partial class InventoryDbContext
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    private static void ConfigureAccounts(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<UserAccount>();
        users.HasKey(x => x.Id);
        users.Property(x => x.Id).ValueGeneratedNever();
        users.Property(x => x.UserName).HasMaxLength(40).IsRequired();
        users.Property(x => x.UserNameKey).HasMaxLength(40).IsRequired();
        users.HasIndex(x => x.UserNameKey).IsUnique();
        users.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        users.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
        users.Property(x => x.Version).IsConcurrencyToken();
        users.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        users.HasIndex(x => x.CustomerId).IsUnique();
        users.ToTable("UserAccounts", t =>
        {
            t.HasCheckConstraint("CK_Users_Role", "Role IN (1, 2)");
            t.HasCheckConstraint("CK_Users_Customer", "(Role = 1 AND CustomerId IS NOT NULL) OR (Role = 2 AND CustomerId IS NULL)");
            t.HasCheckConstraint("CK_Users_Attempts", "FailedAttempts >= 0");
        });
    }
}
