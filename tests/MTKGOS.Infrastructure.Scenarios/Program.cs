using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MTKGOS.Application.Catalog;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Data;

var directory = Path.Combine(Path.GetTempPath(), "mtkgos-tests-" + Guid.NewGuid().ToString("N"));
var file = Path.Combine(directory, "catalog.db");
var catalog = new EfPartCatalog(file);
var passed = 0;
var failed = 0;

try
{
    await catalog.InitializeAsync();
    var categories = await catalog.ListCategoriesAsync();
    var filter = categories.Single(x => x.Name == "Filtre").Id;
    var brake = categories.Single(x => x.Name == "Fren").Id;
    PartInput Input(string code = "TEST-001", decimal price = 125.50m) => new(code, "Yağ filtresi", filter, price, 2);

    await Scenario("Migration tekrar çalışınca veriler ve dört kategori korunur", async () =>
    {
        await catalog.InitializeAsync();
        Check((await catalog.ListCategoriesAsync()).Count == 4);
        Check((await catalog.ListPartsAsync()).Count == 0);
        await using var db = InventoryDatabase.Open(file);
        Check((await db.Database.GetAppliedMigrationsAsync()).Any());
        Check(!(await db.Database.GetPendingMigrationsAsync()).Any());
    });
    var id = Guid.Empty;
    await Scenario("Parça kalıcı kaydedilir; yeni bağlantıda kategori ve kuruş hassasiyeti korunur", async () =>
    {
        id = await catalog.CreateAsync(Input(" test-001 "));
        var reopened = new EfPartCatalog(file);
        var row = (await reopened.ListPartsAsync()).Single(x => x.Id == id);
        Check(row.Code == "TEST-001" && row.SalePrice == 125.50m && row.CategoryName == "Filtre");
        Check(row.StockQuantity == 0 && row.IsCritical);
    });
    await Scenario("Yinelenen kod ve hatalı girdiler kısmi kayıt oluşturmadan reddedilir", async () =>
    {
        await Reject(() => catalog.CreateAsync(Input("TEST-001")));
        await Reject(() => catalog.CreateAsync(Input(" ")));
        await Reject(() => catalog.CreateAsync(Input("NEG", -1m)));
        await Reject(() => catalog.CreateAsync(Input("PRECISION", 1.001m)));
        await Reject(() => catalog.CreateAsync(Input("MAX", 1_000_000_000m)));
        await Reject(() => catalog.CreateAsync(Input("CAT") with { CategoryId = Guid.NewGuid() }));
        Check((await catalog.ListPartsAsync()).Count == 1);
    });
    await Scenario("Güncelleme kategori ve fiyatı kalıcı değiştirir; kimlik ve stok korunur", async () =>
    {
        await catalog.UpdateAsync(id, Input() with { Name = "Güncel filtre", CategoryId = brake, SalePrice = 149.99m, ExpectedVersion = (await catalog.ListPartsAsync()).Single(x => x.Id == id).Version });
        var row = (await catalog.ListPartsAsync()).Single(x => x.Id == id);
        Check(row.Name == "Güncel filtre" && row.CategoryName == "Fren" && row.SalePrice == 149.99m && row.StockQuantity == 0);
        await Reject(() => catalog.UpdateAsync(id, Input() with { Code = "DEGISMESIN", ExpectedVersion = row.Version }));
        await Reject(() => catalog.UpdateAsync(id, Input() with { Name = "Yarım kalmasın", SalePrice = -1m, ExpectedVersion = row.Version }));
        Check((await catalog.ListPartsAsync()).Single(x => x.Id == id).Name == "Güncel filtre");
    });
    await Scenario("SQLite benzersiz kod ve foreign key kısıtlarını gerçekten uygular", async () =>
    {
        await using var db = InventoryDatabase.Open(file);
        await ExpectDbRejection(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Parts (Id, Code, Name, SalePrice, CriticalStockLevel, StockQuantity, CategoryId, Version) VALUES ({Guid.NewGuid()}, {"TEST-001"}, {"Tekrar"}, {100L}, {0}, {0}, {filter}, {Guid.NewGuid()})"), 2067);
        await ExpectDbRejection(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Parts (Id, Code, Name, SalePrice, CriticalStockLevel, StockQuantity, CategoryId, Version) VALUES ({Guid.NewGuid()}, {"FOREIGN"}, {"Yetim"}, {100L}, {0}, {0}, {Guid.NewGuid()}, {Guid.NewGuid()})"), 787);
        Check((await catalog.ListPartsAsync()).Count == 1);
    });
    await Scenario("Hareket geçmişi yüklenir ve hareketli parçanın silinmesi engellenir", async () =>
    {
        await using (var db = InventoryDatabase.Open(file))
        {
            var part = await db.Parts.SingleAsync(x => x.Id == id);
            part.ReceiveStock(10, "Sentetik test alışı");
            part.SellStock(10, "Sentetik test satışı");
            await db.SaveChangesAsync();
        }
        await Reject(() => catalog.DeleteAsync(id));
        await using var reopened = InventoryDatabase.Open(file);
        var loaded = await reopened.Parts.Include(x => x.Movements).SingleAsync(x => x.Id == id);
        Check(loaded.StockQuantity == 0 && loaded.Movements.Count == 2);
    });
    await Scenario("Kullanılmamış parça silinir; olmayan kaydı silme anlamlı hata verir", async () =>
    {
        var unused = await catalog.CreateAsync(Input("DELETE-ME"));
        await catalog.DeleteAsync(unused);
        Check(!(await catalog.ListPartsAsync()).Any(x => x.Id == unused));
        await Reject(() => catalog.DeleteAsync(unused));
    });

    var stockResults = await StockScenarios.RunAsync(file, catalog);
    passed += stockResults.Passed;
    failed += stockResults.Failed;
    var salesResults = await SalesScenarios.RunAsync(file, catalog);
    passed += salesResults.Passed;
    failed += salesResults.Failed;
    var compatibilityResults = await CompatibilityScenarios.RunAsync(directory);
    passed += compatibilityResults.Passed;
    failed += compatibilityResults.Failed;
    var accountResults = await AccountScenarios.RunAsync(directory);
    passed += accountResults.Passed;
    failed += accountResults.Failed;

    var deliveryResults = await DeliveryScenarios.RunAsync(directory);
    passed += deliveryResults.Passed; failed += deliveryResults.Failed;

    async Task Scenario(string title, Func<Task> action)
    {
        try { await action(); passed++; Console.WriteLine($"PASS: {title}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {title}: {ex}"); }
    }
}
finally
{
    SqliteConnection.ClearAllPools();
    if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
}
Console.WriteLine($"{passed}/{passed + failed} veritabanı senaryosu başarılı.");
var advisorResults = await AdvisorScenarios.RunAsync();
Console.WriteLine($"{advisorResults.Passed}/{advisorResults.Passed + advisorResults.Failed} AI HTTP senaryosu başarılı (gerçek API isteği gönderilmedi).");
return failed == 0 && advisorResults.Failed == 0 ? 0 : 1;

static void Check(bool condition)
{
    if (!condition) throw new InvalidOperationException("Beklenen veri durumu oluşmadı.");
}
static async Task Reject(Func<Task> action)
{
    try { await action(); }
    catch (BusinessRuleException) { return; }
    throw new InvalidOperationException("İş kuralı ihlali reddedilmeliydi.");
}
static async Task ExpectDbRejection(Func<Task> action, int expectedExtendedCode)
{
    try { await action(); }
    catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == expectedExtendedCode) { return; }
    throw new InvalidOperationException("Veritabanı kısıtı ihlali reddedilmeliydi.");
}
