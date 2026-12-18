using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MTKGOS.Infrastructure.Data;

public static class InventoryDatabase
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MTKGOS", "mtkgos.db");

    public static InventoryDbContext Open(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        // Bağlantı dizesi makinedeki dosya yolundan üretilir; repoda parola/bağlantı dizesi tutulmaz.
        var connection = new SqliteConnectionStringBuilder { DataSource = fullPath, ForeignKeys = true }.ToString();
        return new InventoryDbContext(new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite(connection).Options);
    }
}

// Migration oluştururken Windows/DevExpress arayüzünü başlatmaya gerek kalmaz.
public sealed class InventoryDesignTimeFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args) => InventoryDatabase.Open(
        Environment.GetEnvironmentVariable("MTKGOS_DATABASE_PATH") ?? InventoryDatabase.DefaultPath);
}
