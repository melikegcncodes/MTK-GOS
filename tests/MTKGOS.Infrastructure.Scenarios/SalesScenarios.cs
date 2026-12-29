using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Contacts;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Sales;
using MTKGOS.Infrastructure.Stock;

internal static class SalesScenarios
{
    public static async Task<(int Passed, int Failed)> RunAsync(string file, EfPartCatalog catalog)
    {
        var passed = 0;
        var failed = 0;
        var contacts = new EfContactService(file);
        var sales = new EfSalesService(file);
        var stock = new EfStockService(file);
        var category = (await catalog.ListCategoriesAsync()).First().Id;
        var customerId = Guid.Empty;
        var supplierId = Guid.Empty;

        await Scenario("Müşteri/tedarikçi aynı kodla ayrı türlerde saklanır; listeler karışmaz", async () =>
        {
            customerId = await contacts.CreateAsync(ContactKind.Customer, new ContactInput(" c001 ", "Demo Müşteri", "555 000 00 00", "demo@example.test"));
            supplierId = await contacts.CreateAsync(ContactKind.Supplier, new ContactInput("C001", "Demo Tedarikçi", "", ""));
            Check((await contacts.ListAsync(ContactKind.Customer)).Single().Id == customerId);
            Check((await contacts.ListAsync(ContactKind.Supplier)).Single().Id == supplierId);
            await using var db = InventoryDatabase.Open(file);
            Check(await db.Contacts.OfType<Customer>().CountAsync() == 1 && await db.Contacts.OfType<Supplier>().CountAsync() == 1);
        });
        await Scenario("Kayıt doğrulaması, güncelleme ve kullanılmamış kaydın silinmesi", async () =>
        {
            await Reject(() => contacts.CreateAsync(ContactKind.Customer, new ContactInput("C001", "Tekrar", "", "")));
            await Reject(() => contacts.CreateAsync(ContactKind.Customer, new ContactInput(" ", "Ad", "", "")));
            await Reject(() => contacts.CreateAsync(ContactKind.Customer, new ContactInput("C2", " ", "", "")));
            await Reject(async () => await contacts.UpdateAsync(ContactKind.Customer, customerId, new ContactInput("C001", "Bozulmasın", "", "hatalı e-posta", (await contacts.ListAsync(ContactKind.Customer)).Single(x => x.Id == customerId).Version)));
            await contacts.UpdateAsync(ContactKind.Customer, customerId, new ContactInput("C001", "Güncel Müşteri", "555", "", (await contacts.ListAsync(ContactKind.Customer)).Single(x => x.Id == customerId).Version));
            Check((await contacts.ListAsync(ContactKind.Customer)).Single().Name == "Güncel Müşteri");
            await Reject(() => contacts.DeleteAsync(ContactKind.Supplier, customerId));
            var unused = await contacts.CreateAsync(ContactKind.Customer, new ContactInput("DELETE", "Deneme", "", ""));
            await contacts.DeleteAsync(ContactKind.Customer, unused);
            Check((await contacts.ListAsync(ContactKind.Customer)).Count == 1);
        });

        var a = await catalog.CreateAsync(new PartInput("SALE-A", "Satış parçası A", category, 100m, 2));
        var b = await catalog.CreateAsync(new PartInput("SALE-B", "Satış parçası B", category, 50m, 2));
        await stock.ReceiveAsync(a, 10, "Satış test girişi A");
        await stock.ReceiveAsync(b, 5, "Satış test girişi B");
        var request = new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 3, 100m), new(b, 2, 50m)]);
        SaleSummary? receipt = null;

        await Scenario("Sepet aynı parçayı birleştirir; fazla miktar ve kaldırma/temizleme kuralları", async () =>
        {
            var cart = new SaleCart();
            var part = (await catalog.ListPartsAsync()).Single(x => x.Id == a);
            cart.Add(part, 1);
            cart.Add(part, 2);
            Check(cart.Items.Count == 1 && cart.Items.Single().Quantity == 3 && cart.Total == 300m);
            ExpectRule(() => cart.Add(part, 99));
            Check(cart.Total == 300m);
            cart.Remove(a);
            Check(cart.Total == 0m);
            cart.Add(part, 1);
            cart.Clear();
            Check(cart.Items.Count == 0);
        });
        await Scenario("İki satırlı satış; toplam 400, stoklar 7/3, iki bağlı satış hareketi", async () =>
        {
            receipt = await sales.CheckoutAsync(request);
            var parts = await catalog.ListPartsAsync();
            Check(receipt.TotalAmount == 400m && receipt.CustomerName == "Güncel Müşteri");
            Check(parts.Single(x => x.Id == a).StockQuantity == 7 && parts.Single(x => x.Id == b).StockQuantity == 3);
            Check((await sales.GetLinesAsync(receipt.Id)).Count == 2);
            await using var db = InventoryDatabase.Open(file);
            Check(await db.StockMovements.CountAsync(x => x.SaleId == receipt.Id && x.Type == StockMovementType.Sale) == 2);
            Check(await sales.TodayRevenueAsync() == 400m);
        });
        await Scenario("Aynı işlem tekrar gönderilince ikinci satış/stok düşüşü oluşmaz", async () =>
        {
            var result = await new EfSalesService(file).CheckoutAsync(request);
            Check(result.Id == receipt!.Id && (await sales.ListAsync()).Count == 1);
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == a).StockQuantity == 7);
            await Reject(() => sales.CheckoutAsync(request with { Lines = [new(a, 1, 100m)] }));
        });
        await Scenario("Bir satırın stoğu yetmezse diğer satır ve bütün satış tabloları değişmez", async () =>
        {
            var before = (await stock.ListMovementsAsync()).Count;
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 1, 100m), new(b, 99, 50m)])));
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == a).StockQuantity == 7);
            Check((await catalog.ListPartsAsync()).Single(x => x.Id == b).StockQuantity == 3);
            Check((await stock.ListMovementsAsync()).Count == before && (await sales.ListAsync()).Count == 1);
        });
        await Scenario("Boş/tekrarlı sepet, hatalı müşteri, sıfır miktar ve fiyat değişimi reddedilir", async () =>
        {
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [])));
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), supplierId, [new(a, 1, 100m)])));
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 0, 100m)])));
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 1, 100m), new(a, 1, 100m)])));
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.Empty, customerId, [new(a, 1, 100m)])));
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 1, 1m)])));
            Check((await sales.ListAsync()).Count == 1);
        });
        await Scenario("Satış satırı INSERT arızasında başlık, stok ve hareketlerin tamamı geri alınır", async () =>
        {
            var before = (await stock.ListMovementsAsync()).Count;
            var retry = new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 1, 100m), new(b, 1, 50m)]);
            await using var db = InventoryDatabase.Open(file);
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejectSaleLine BEFORE INSERT ON SaleLines WHEN NEW.PartCode = 'SALE-B' BEGIN SELECT RAISE(ABORT, 'test sale failure'); END;");
            try
            {
                await Reject(() => sales.CheckoutAsync(retry));
                Check((await catalog.ListPartsAsync()).Single(x => x.Id == a).StockQuantity == 7);
                Check((await catalog.ListPartsAsync()).Single(x => x.Id == b).StockQuantity == 3);
                Check((await stock.ListMovementsAsync()).Count == before && (await sales.ListAsync()).Count == 1);
                Check(await db.SaleLines.CountAsync() == 2);
            }
            finally { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectSaleLine;"); }
            await sales.CheckoutAsync(retry);
            Check((await sales.ListAsync()).Count == 2 && (await catalog.ListPartsAsync()).Single(x => x.Id == a).StockQuantity == 6);
        });
        await Scenario("Fiyat/ad değişince eski satışın fiyatı ve müşteri adı korunur", async () =>
        {
            await catalog.UpdateAsync(a, new PartInput("SALE-A", "Yeni parça adı", category, 200m, 2, (await catalog.ListPartsAsync()).Single(x => x.Id == a).Version));
            await contacts.UpdateAsync(ContactKind.Customer, customerId, new ContactInput("C001", "Yeni müşteri adı", "", "", (await contacts.ListAsync(ContactKind.Customer)).Single(x => x.Id == customerId).Version));
            var lines = await new EfSalesService(file).GetLinesAsync(receipt!.Id);
            Check(lines.Single(x => x.PartCode == "SALE-A").UnitPrice == 100m);
            Check(lines.Single(x => x.PartCode == "SALE-A").PartName == "Satış parçası A");
            Check((await sales.ListAsync()).Single(x => x.Id == receipt.Id).CustomerName == "Güncel Müşteri");
            await Reject(() => sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), customerId, [new(a, 1, 100m)])));
            Check(await sales.TodayRevenueAsync() == 550m);
        });
        await Scenario("Satış geçmişi müşteri/parça silinmesini engeller; tedarikçi silinebilir", async () =>
        {
            await Reject(() => contacts.DeleteAsync(ContactKind.Customer, customerId));
            await Reject(() => catalog.DeleteAsync(a));
            await contacts.DeleteAsync(ContactKind.Supplier, supplierId);
            Check((await contacts.ListAsync(ContactKind.Supplier)).Count == 0);
        });
        await Scenario("Stok sürümünden yükseltme mevcut 7 stoğu ve genel çıkış geçmişini korur", async () =>
        {
            var upgradedFile = Path.Combine(Path.GetDirectoryName(file)!, "sales-upgrade.db");
            var legacyPart = Guid.NewGuid();
            await using (var old = InventoryDatabase.Open(upgradedFile))
            {
                var previous = old.Database.GetMigrations().Single(x => x.EndsWith("_StockIssuesAndConcurrency"));
                await old.GetService<IMigrator>().MigrateAsync(previous);
                await old.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO Parts (Id, Code, Name, CategoryId, SalePrice, CriticalStockLevel, StockQuantity, Version) VALUES ({legacyPart}, {"UPGRADE"}, {"Korunan stok"}, {category}, {10000L}, {2}, {7}, {Guid.NewGuid()})");
                foreach (var item in new[] { (Type: 1, Qty: 10), (Type: 3, Qty: 3) })
                    await old.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT INTO StockMovements (Id, PartId, Type, Quantity, Reference, OccurredAtUtc) VALUES ({Guid.NewGuid()}, {legacyPart}, {item.Type}, {item.Qty}, {"Önceki sürüm"}, {DateTime.UtcNow})");
            }
            var upgraded = new EfPartCatalog(upgradedFile);
            await upgraded.InitializeAsync();
            Check((await upgraded.ListPartsAsync()).Single().StockQuantity == 7);
            Check((await new EfStockService(upgradedFile).ListMovementsAsync()).Count == 2);
            var c = await new EfContactService(upgradedFile).CreateAsync(ContactKind.Customer, new ContactInput("NEW-C", "Yeni müşteri", "", ""));
            await new EfSalesService(upgradedFile).CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), c, [new(legacyPart, 1, 100m)]));
            Check((await upgraded.ListPartsAsync()).Single().StockQuantity == 6);
        });
        return (passed, failed);

        async Task Scenario(string title, Func<Task> action)
        {
            try { await action(); passed++; Console.WriteLine($"PASS: {title}"); }
            catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {title}: {ex}"); }
        }
    }
    private static void Check(bool condition)
    { if (!condition) throw new InvalidOperationException("Beklenen satış/kayıt sonucu oluşmadı."); }
    private static async Task Reject(Func<Task> action)
    {
        try { await action(); }
        catch (BusinessRuleException) { return; }
        throw new InvalidOperationException("İşlemin reddedilmesi bekleniyordu.");
    }
    private static void ExpectRule(Action action)
    {
        try { action(); }
        catch (BusinessRuleException) { return; }
        throw new InvalidOperationException("Sepet işlemi reddedilmeliydi.");
    }
}
