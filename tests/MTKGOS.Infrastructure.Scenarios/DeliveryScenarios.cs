using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.AI;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Contacts;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Sales;
using MTKGOS.Infrastructure.Security;
using MTKGOS.Infrastructure.Stock;

internal static class DeliveryScenarios
{
    public static async Task<(int Passed, int Failed)> RunAsync(string directory)
    {
        var path = Path.Combine(directory, "delivery.db");
        var catalog = new EfPartCatalog(path); await catalog.InitializeAsync();
        var stock = new EfStockService(path); var contacts = new EfContactService(path); var sales = new EfSalesService(path);
        var category = (await catalog.ListCategoriesAsync()).First().Id;
        var part = await catalog.CreateAsync(new("REV-01", "Teslim ürünü", category, 100m, 3));
        var customer = await contacts.CreateAsync(ContactKind.Customer, new("REV-C", "Müşteri", "111", ""));
        var supplier = await contacts.CreateAsync(ContactKind.Supplier, new("REV-S", "Tedarikçi", "", ""));
        var passed = 0; var failed = 0;
        async Task Scenario(string title, Func<Task> action)
        { try { await action(); passed++; Console.WriteLine("PASS: " + title); } catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL: " + title + ": " + ex); } }
        async Task<PartRow> Part() => (await catalog.ListPartsAsync()).Single(x => x.Id == part);
        await Scenario("Eski katalog ekranı yeni fiyatı veya stok değişikliğini geri alamaz", async () =>
        {
            var old = await Part();
            await catalog.UpdateAsync(part, new(old.Code, "Yeni ad", category, 200m, 3, old.Version));
            await Reject(() => catalog.UpdateAsync(part, new(old.Code, "Eski ekran", category, old.SalePrice, 3, old.Version)));
            var current = await Part(); await stock.ReceiveAsync(part, 5, "Sürüm testi");
            await Reject(() => catalog.UpdateAsync(part, new(current.Code, "Stok öncesi", category, 200m, 3, current.Version)));
            Check((await Part()).SalePrice == 200m && (await Part()).StockQuantity == 5);
        });
        await Scenario("Eski müşteri ekranı yeni telefonu geri alamaz", async () =>
        {
            var old = (await contacts.ListAsync(ContactKind.Customer)).Single();
            await contacts.UpdateAsync(ContactKind.Customer, customer, new(old.Code, old.Name, "222", "", old.Version));
            await Reject(() => contacts.UpdateAsync(ContactKind.Customer, customer, new(old.Code, "Eski", old.Phone, "", old.Version)));
            Check((await contacts.ListAsync(ContactKind.Customer)).Single().Phone == "222");
        });
        await Scenario("Kategori CRUD; yinelenen ad, eski sürüm ve ürüne bağlı silme reddi", async () =>
        {
            var id = await catalog.CreateCategoryAsync("Aksesuar");
            await Reject(() => catalog.CreateCategoryAsync(" aksesuar "));
            var row = (await catalog.ListCategoriesAsync()).Single(x => x.Id == id);
            await catalog.RenameCategoryAsync(id, "Elektrik", row.Version);
            await Reject(() => catalog.RenameCategoryAsync(id, "Eski ad", row.Version));
            await Reject(() => catalog.DeleteCategoryAsync(id, row.Version));
            row = (await catalog.ListCategoriesAsync()).Single(x => x.Id == id);
            await catalog.DeleteCategoryAsync(id, row.Version);
            var used = (await catalog.ListCategoriesAsync()).Single(x => x.Id == category);
            await Reject(() => catalog.DeleteCategoryAsync(used.Id, used.Version));
            Check(!(await catalog.ListCategoriesAsync()).Any(x => x.Id == id));
        });
        await Scenario("Tedarikçili stok girişi kimliği ve adı korur; bağlı tedarikçi silinemez", async () =>
        {
            await stock.ReceiveFromSupplierAsync(part, 5, "Tedarik belgesi A", supplier);
            var movement = (await stock.ListMovementsAsync()).Single(x => x.SupplierId == supplier);
            Check(movement.SupplierName == "Tedarikçi" && movement.Change == 5 && (await Part()).StockQuantity == 10);
            await Reject(() => contacts.DeleteAsync(ContactKind.Supplier, supplier));
        });
        await Scenario("Müşteri veya olmayan tedarikçi stok girişine bağlanamaz", async () =>
        {
            var count = (await stock.ListMovementsAsync()).Count;
            await Reject(() => stock.ReceiveFromSupplierAsync(part, 3, "Yanlış tür", customer));
            await Reject(() => stock.ReceiveFromSupplierAsync(part, 3, "Olmayan", Guid.NewGuid()));
            Check((await stock.ListMovementsAsync()).Count == count && (await Part()).StockQuantity == 10);
        });
        await Scenario("BusinessContact üzerinden farklı müşteri ve tedarikçi davranışı uygulanır", () =>
        {
            BusinessContact c = new Customer("C", "C", "", ""), s = new Supplier("S", "S", "", "");
            c.ValidateOperation(StockMovementType.Sale); s.ValidateOperation(StockMovementType.Receipt);
            try { c.ValidateOperation(StockMovementType.Receipt); throw new InvalidOperationException(); } catch (BusinessRuleException) { }
            try { s.ValidateOperation(StockMovementType.Sale); throw new InvalidOperationException(); } catch (BusinessRuleException) { }
            return Task.CompletedTask;
        });
        SaleSummary sale = null!;
        await Scenario("Satış iptali başlığı korur, stoğu bir kez iade eder ve günlük tutardan çıkarır", async () =>
        {
            var baseline = await sales.TodayRevenueAsync();
            sale = await sales.CheckoutAsync(new(Guid.NewGuid(), customer, [new(part, 2, 200m)]));
            Check((await Part()).StockQuantity == 8 && await sales.TodayRevenueAsync() == baseline + 400m);
            await sales.CancelAsync(sale.Id, "Yanlış satış", sale.Version);
            var cancelled = (await sales.ListAsync()).Single(x => x.Id == sale.Id);
            Check(cancelled.IsCancelled && cancelled.CancellationReason == "Yanlış satış" && (await Part()).StockQuantity == 10);
            Check(await sales.TodayRevenueAsync() == baseline && (await sales.GetLinesAsync(sale.Id)).Count == 1);
            Check((await stock.ListMovementsAsync()).Single(x => x.Type == StockMovementType.SaleCancellation).Change == 2);
        });
        await Scenario("Tekrarlanan iptal stok eklemez; iptal edilmiş checkout tekrar kaydı oluşturmaz", async () =>
        {
            var cancelled = (await sales.ListAsync()).Single(x => x.Id == sale.Id);
            await Reject(() => sales.CancelAsync(sale.Id, "Yeniden", cancelled.Version));
            await Reject(() => sales.CancelAsync(sale.Id, "Eski sürüm", sale.Version));
            Check((await Part()).StockQuantity == 10 && (await stock.ListMovementsAsync()).Count(x => x.Type == StockMovementType.SaleCancellation) == 1);
        });
        await Scenario("İptal hareketi yazılamazsa iptal durumu ve stok birlikte geri alınır", async () =>
        {
            var second = await sales.CheckoutAsync(new(Guid.NewGuid(), customer, [new(part, 1, 200m)]));
            await using var db = InventoryDatabase.Open(path);
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejectCancellation BEFORE INSERT ON StockMovements WHEN NEW.Type = 4 BEGIN SELECT RAISE(ABORT, 'test cancellation'); END;");
            try
            {
                await Reject(() => sales.CancelAsync(second.Id, "Rollback", second.Version));
                Check(!(await sales.ListAsync()).Single(x => x.Id == second.Id).IsCancelled && (await Part()).StockQuantity == 9);
            }
            finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectCancellation;"); }
        });
        await Scenario("İki eşzamanlı iptalden yalnız biri stoğu iade eder", async () =>
        {
            var before = (await Part()).StockQuantity;
            var receipt = await sales.CheckoutAsync(new(Guid.NewGuid(), customer, [new(part, 1, 200m)]));
            async Task<bool> Cancel()
            {
                try { await new EfSalesService(path).CancelAsync(receipt.Id, "Eşzamanlı", receipt.Version); return true; }
                catch (BusinessRuleException) { return false; }
            }
            var results = await Task.WhenAll(Task.Run(Cancel), Task.Run(Cancel));
            Check(results.Count(x => x) == 1 && (await Part()).StockQuantity == before);
            Check((await stock.ListMovementsAsync()).Count(x => x.Type == StockMovementType.SaleCancellation) == 2);
        });
        await Scenario("Yeni yönetim servisleri kullanıcı rolünden ve kapanmış oturumdan reddedilir", async () =>
        {
            var accounts = new EfAccountService(path); await accounts.InitializeAsync();
            var admin = await accounts.CreateAdministratorAsync(new("delivery-admin", "Admin", "Sentetik!Test123"));
            var user = await accounts.RegisterAsync(new("delivery-user", "User", "Sentetik!Test123"));
            var denied = new AdminServices(path, accounts, user);
            await Reject(() => denied.Catalog.CreateCategoryAsync("Yetkisiz"));
            await Reject(() => denied.Catalog.RenameCategoryAsync(category, "Yetkisiz", Guid.NewGuid()));
            await Reject(() => denied.Catalog.DeleteCategoryAsync(category, Guid.NewGuid()));
            await Reject(() => denied.Stock.ReceiveFromSupplierAsync(part, 1, "Yetkisiz", supplier));
            await Reject(() => denied.Sales.CancelAsync(sale.Id, "Yetkisiz", sale.Version));
            var allowed = new AdminServices(path, accounts, admin); accounts.SignOut(admin);
            await Reject(() => allowed.Catalog.CreateCategoryAsync("Kapandı"));
        });
        await Scenario("AI metni gerçek Windows satır sonlarıyla Markdown işaretlerinden arındırılır", () =>
        {
            var result = AdviceTextFormatter.ToPlainText("### Kritik Stok\n**REV-01**: 2\n\nİkinci satır");
            Check(result == "Kritik Stok\r\nREV-01: 2\r\n\r\nİkinci satır"); return Task.CompletedTask;
        });
        await Scenario("Hesap sürümünden yükseltme eski satışın iptalini ve bütün stok geçmişini destekler", async () =>
        {
            var legacyPath = Path.Combine(directory, "delivery-upgrade.db");
            await using (var db = InventoryDatabase.Open(legacyPath))
            {
                await db.GetService<IMigrator>().MigrateAsync("20261223195743_UserAccounts");
                // Old schema values are inserted directly; no new columns are required.
                var cid = Guid.NewGuid(); var pid = Guid.NewGuid(); var sid = Guid.NewGuid();
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Contacts (Id,ContactKind,Code,Name,Phone,Email,Version) VALUES ({cid},1,{"LEG-C"},{"Eski müşteri"},{""},{""},{Guid.NewGuid()})");
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Parts (Id,Code,Name,CategoryId,SalePrice,StockQuantity,CriticalStockLevel,Version) VALUES ({pid},{"LEG-P"},{"Eski parça"},{category},10000,4,2,{Guid.NewGuid()})");
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Sales (Id,RequestId,CustomerId,CustomerName,Number,OccurredAtUtc,TotalAmount) VALUES ({sid},{Guid.NewGuid()},{cid},{"Eski müşteri"},{"LEGACY-SALE"},{DateTime.UtcNow},10000)");
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO SaleLines (Id,SaleId,PartId,PartCode,PartName,Quantity,UnitPrice) VALUES ({Guid.NewGuid()},{sid},{pid},{"LEG-P"},{"Eski parça"},1,10000)");
            }
            var upgraded = new EfPartCatalog(legacyPath); await upgraded.InitializeAsync();
            var old = (await new EfSalesService(legacyPath).ListAsync()).Single();
            Check(old.Version != Guid.Empty);
            await new EfSalesService(legacyPath).CancelAsync(old.Id, "Yükseltme sonrası", old.Version);
            Check((await upgraded.ListPartsAsync()).Single().StockQuantity == 5);
        });
        await Scenario("Kategori adı Türkçe ve İngilizce sistem dilinde aynı kuralla benzersizdir", async () =>
        {
            foreach (var culture in new[] { "tr-TR", "en-US" })
            {
                var beforeCulture = System.Globalization.CultureInfo.CurrentCulture;
                try
                {
                    System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
                    var localized = new EfPartCatalog(Path.Combine(directory, "category-" + culture + ".db"));
                    await localized.InitializeAsync();
                    await Reject(() => localized.CreateCategoryAsync(" filtre "));
                    await Reject(() => localized.CreateCategoryAsync("ATEŞLEME"));
                    Check((await localized.ListCategoriesAsync()).Count == 4);
                }
                finally { System.Globalization.CultureInfo.CurrentCulture = beforeCulture; }
            }
        });
        await Scenario("Kategori yeniden adlandırması Türkçe eşdeğer mevcut adı kabul etmez", async () =>
        {
            var id = await catalog.CreateCategoryAsync("Yeni Kategori");
            var row = (await catalog.ListCategoriesAsync()).Single(x => x.Id == id);
            await Reject(() => catalog.RenameCategoryAsync(id, "FİLTRE", row.Version));
            Check((await catalog.ListCategoriesAsync()).Single(x => x.Id == id).Name == "Yeni Kategori");
        });
        await Scenario("Eşzamanlı Türkçe eşdeğer kategori adlarından yalnız biri kaydedilir", async () =>
        {
            async Task<bool> Create(string name)
            {
                try { await new EfPartCatalog(path).CreateCategoryAsync(name); return true; }
                catch (BusinessRuleException) { return false; }
            }
            var results = await Task.WhenAll(Task.Run(() => Create("Şasi Parçaları")), Task.Run(() => Create("şASİ pARÇALARI")));
            Check(results.Count(x => x) == 1);
        });
        return (passed, failed);
    }
    private static void Check(bool value) { if (!value) throw new InvalidOperationException("Beklenen veri durumu oluşmadı."); }
    private static async Task Reject(Func<Task> action)
    { try { await action(); } catch (BusinessRuleException) { return; } throw new InvalidOperationException("İstek reddedilmeliydi."); }
}
