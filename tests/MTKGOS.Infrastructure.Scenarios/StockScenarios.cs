using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Stock;

internal static class StockScenarios
{
    public static async Task<(int Passed, int Failed)> RunAsync(string file, EfPartCatalog catalog)
    {
        var passed = 0;
        var failed = 0;
        var category = (await catalog.ListCategoriesAsync()).First().Id;
        var stock = new EfStockService(file);
        var id = await catalog.CreateAsync(new PartInput("STOCK-FLOW", "Stok senaryosu", category, 10m, 2));

        await Scenario("Servisten 10 giriş + 3 çıkış: yeniden açılan DB'de stok 7 ve iki hareket", async () =>
        {
            await stock.ReceiveAsync(id, 10, " Test girişi ");
            await stock.IssueAsync(id, 3, "Test çıkışı");
            var rows = (await new EfStockService(file).ListMovementsAsync()).Where(x => x.PartId == id).ToList();
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).StockQuantity == 7);
            Check(rows.Count == 2 && rows.Sum(x => x.Change) == 7);
            Check(rows.Any(x => x.Type == StockMovementType.Issue && x.Change == -3));
            Check(rows.Any(x => x.Reference == "Test girişi"));
            Check(rows.All(x => x.LocalTime.Kind == DateTimeKind.Local));
        });
        await Scenario("Yetersiz çıkış, sıfır/negatif miktar ve boş açıklama DB'yi değiştirmez", async () =>
        {
            var before = await stock.CountTodayAsync();
            await Reject(() => stock.IssueAsync(id, 8, "Yetersiz"));
            await Reject(() => stock.ReceiveAsync(id, 0, "Sıfır"));
            await Reject(() => stock.IssueAsync(id, -1, "Negatif"));
            await Reject(() => stock.ReceiveAsync(id, 2, " "));
            await Reject(() => stock.ReceiveAsync(Guid.NewGuid(), 1, "Olmayan parça"));
            await Reject(() => stock.ReceiveAsync(id, int.MaxValue, "Taşma"));
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).StockQuantity == 7);
            Check((await stock.ListMovementsAsync()).Count(x => x.PartId == id) == 2);
            Check(await stock.CountTodayAsync() == before);
        });
        await Scenario("Tam stok çıkışı sıfıra iner; geçmişi olan parça sıfır stokla da silinemez", async () =>
        {
            await stock.IssueAsync(id, 7, "Tam çıkış");
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).StockQuantity == 0);
            await Reject(() => catalog.DeleteAsync(id));
        });
        await Scenario("Hareket INSERT'i reddedilirse stok UPDATE'i transaction ile geri alınır", async () =>
        {
            var before = (await stock.ListMovementsAsync()).Count;
            await using var db = InventoryDatabase.Open(file);
            // Yalnız test DB'sinde, gerçek bir INSERT arızası üretiriz.
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejectTestMovement BEFORE INSERT ON StockMovements WHEN NEW.Reference = 'FORCE-ROLLBACK' BEGIN SELECT RAISE(ABORT, 'test insert failure'); END;");
            try
            {
                await Reject(() => stock.ReceiveAsync(id, 5, "FORCE-ROLLBACK"));
                Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).StockQuantity == 0);
                Check((await stock.ListMovementsAsync()).Count == before);
            }
            finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectTestMovement;"); }
        });
        await Scenario("Aynı sürümü okuyan iki context'ten ikincisi stoğun üzerine yazamaz", async () =>
        {
            var before = (await stock.ListMovementsAsync()).Count;
            await using var first = InventoryDatabase.Open(file);
            await using var second = InventoryDatabase.Open(file);
            var a = await first.Parts.SingleAsync(x => x.Id == id);
            var b = await second.Parts.SingleAsync(x => x.Id == id);
            a.ReceiveStock(5, "Birinci pencere");
            b.ReceiveStock(9, "Eski sürümlü ikinci pencere");
            await first.SaveChangesAsync();
            await ExpectConcurrency(() => second.SaveChangesAsync());
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).StockQuantity == 5);
            Check((await stock.ListMovementsAsync()).Count == before + 1);
        });
        await Scenario("Eski katalog güncellemesi arada yapılan stok işlemini kaybettirmez", async () =>
        {
            await using var stale = InventoryDatabase.Open(file);
            var part = await stale.Parts.SingleAsync(x => x.Id == id);
            await stock.ReceiveAsync(id, 2, "Yeni stok");
            part.UpdateDetails("Eski ekrandaki ad", 20m, 4);
            await ExpectConcurrency(() => stale.SaveChangesAsync());
            var actual = (await catalog.ListPartsAsync()).Single(x => x.Id == id);
            Check(actual.StockQuantity == 7 && actual.Name == "Stok senaryosu");
        });
        await Scenario("Her parça için stok, kalıcı hareketlerin işaretli toplamına eşittir", async () =>
        {
            var movements = await stock.ListMovementsAsync();
            foreach (var part in await catalog.ListPartsAsync())
                Check(part.StockQuantity == movements.Where(x => x.PartId == part.Id).Sum(x => x.Change));
            var today = DateTime.Today;
            Check(await stock.CountTodayAsync() == movements.Count(x => x.LocalTime >= today && x.LocalTime < today.AddDays(1)));
        });
        await Scenario("Eski migration'daki parça ve hareketler yeni migration ile korunur", async () =>
        {
            var migrationFile = Path.Combine(Path.GetDirectoryName(file)!, "migration-upgrade.db");
            var legacyId = Guid.NewGuid();
            await using (var old = InventoryDatabase.Open(migrationFile))
            {
                var initial = old.Database.GetMigrations().First();
                await old.GetService<IMigrator>().MigrateAsync(initial);
                await old.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO Parts (Id, Code, Name, SalePrice, CriticalStockLevel, StockQuantity, CategoryId) VALUES ({legacyId}, {"LEGACY"}, {"Korunacak parça"}, {12550L}, {2}, {0}, {category})");
                foreach (var type in new[] { StockMovementType.Receipt, StockMovementType.Sale })
                    await old.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT INTO StockMovements (Id, PartId, Type, Quantity, Reference, OccurredAtUtc) VALUES ({Guid.NewGuid()}, {legacyId}, {(int)type}, {5}, {"Eski hareket"}, {DateTime.UtcNow})");
            }
            var upgradedCatalog = new EfPartCatalog(migrationFile);
            await upgradedCatalog.InitializeAsync();
            var preserved = (await upgradedCatalog.ListPartsAsync()).Single();
            Check(preserved.Id == legacyId && preserved.Name == "Korunacak parça" && preserved.SalePrice == 125.50m);
            var upgradedStock = new EfStockService(migrationFile);
            Check((await upgradedStock.ListMovementsAsync()).Count == 2);
            await upgradedStock.ReceiveAsync(legacyId, 10, "Migration sonrası giriş");
            await upgradedStock.IssueAsync(legacyId, 1, "Migration sonrası çıkış");
            Check((await upgradedCatalog.ListPartsAsync()).Single().StockQuantity == 9);
            Check((await upgradedStock.ListMovementsAsync()).Count == 4);
        });

        return (passed, failed);
        async Task Scenario(string title, Func<Task> action)
        {
            try { await action(); passed++; Console.WriteLine($"PASS: {title}"); }
            catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {title}: {ex}"); }
        }
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Beklenen stok/hareket durumu oluşmadı.");
    }
    private static async Task Reject(Func<Task> action)
    {
        try { await action(); }
        catch (BusinessRuleException) { return; }
        throw new InvalidOperationException("İşlemin reddedilmesi bekleniyordu.");
    }
    private static async Task ExpectConcurrency(Func<Task> action)
    {
        try { await action(); }
        catch (DbUpdateConcurrencyException) { return; }
        throw new InvalidOperationException("Eski sürümle güncelleme reddedilmeliydi.");
    }
}
