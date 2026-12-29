using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Compatibility;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Compatibility;
using MTKGOS.Infrastructure.Contacts;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Sales;
using MTKGOS.Infrastructure.Stock;

internal static class CompatibilityScenarios
{
    public static async Task<(int Passed, int Failed)> RunAsync(string directory)
    {
        var passed = 0;
        var failed = 0;
        await Scenario("Araç normalizasyonu, yeniden açınca kalıcılık ve yinelenen marka/model koruması", async f =>
        {
            var id = await f.Service.CreateVehicleAsync(new("  fİat ", "  Demo   Model "));
            var row = (await new EfCompatibilityService(f.File).ListVehiclesAsync()).Single(x => x.Id == id);
            Check(row.Brand == "fİat" && row.Model == "Demo Model");
            await Reject(() => f.Service.CreateVehicleAsync(new("FIAT", "demo model")));
            await Reject(() => f.Service.CreateVehicleAsync(new(" ", "Model")));
            await Reject(() => f.Service.CreateVehicleAsync(new("Demo", new string('x', 81))));
            Check((await f.Service.ListVehiclesAsync()).Count == 3);
        });
        await Scenario("Araç güncellemesi sürüm kontrolü yapar; yanlış güncelleme kalıcı veriyi bozmaz", async f =>
        {
            var row = (await f.Service.ListVehiclesAsync()).Single(x => x.Id == f.VehicleA);
            await f.Service.UpdateVehicleAsync(row.Id, new("Demo", "Model-A güncel"), row.Version);
            await Reject(() => f.Service.UpdateVehicleAsync(row.Id, new("Bozulmasın", "Eski form"), row.Version));
            var current = (await f.Service.ListVehiclesAsync()).Single(x => x.Id == row.Id);
            await Reject(() => f.Service.UpdateVehicleAsync(row.Id, new("Demo", " "), current.Version));
            Check((await f.Service.ListVehiclesAsync()).Single(x => x.Id == row.Id).Model == "Model-A güncel");
        });
        await Scenario("Çoktan çoğa ilişki: bir parça iki araca, bir araç iki parçaya bağlanır", async f =>
        {
            await f.Service.CreateLinkAsync(f.Input());
            await f.Service.CreateLinkAsync(f.Input() with { VehicleModelId = f.VehicleB });
            await f.Service.CreateLinkAsync(f.Input() with { PartId = f.PartB });
            var rows = await new EfCompatibilityService(f.File).ListLinksAsync();
            Check(rows.Count == 3 && rows.Count(x => x.PartId == f.PartA) == 2 && rows.Count(x => x.VehicleModelId == f.VehicleA) == 2);
        });
        await Scenario("Aynı motorun çakışan/sınırda değen yılları reddedilir; bitişten sonraki yıl kabul edilir", async f =>
        {
            await f.Service.CreateLinkAsync(f.Input());
            await Reject(() => f.Service.CreateLinkAsync(f.Input()));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { Engine = " demo   1.6 ", YearFrom = 2020, YearTo = 2022 }));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { YearFrom = 2014, YearTo = 2015 }));
            await f.Service.CreateLinkAsync(f.Input() with { YearFrom = 2021, YearTo = 2023 });
            await f.Service.CreateLinkAsync(f.Input() with { Engine = "Demo 2.0" });
            Check((await f.Service.ListLinksAsync()).Count == 3);
        });
        await Scenario("Araç, yılın iki sınırı ve metin filtresi gerçek SQLite sonuçlarında doğru çalışır", async f =>
        {
            await f.Service.CreateLinkAsync(f.Input());
            await f.Service.CreateLinkAsync(f.Input() with { PartId = f.PartB, VehicleModelId = f.VehicleB });
            foreach (var year in new[] { 2015, 2018, 2020 })
                Check((await f.Service.ListLinksAsync(new(f.VehicleA, year))).Single().PartId == f.PartA);
            Check((await f.Service.ListLinksAsync(new(f.VehicleA, 2014))).Count == 0);
            Check((await f.Service.ListLinksAsync(new(f.VehicleA, 2021))).Count == 0);
            Check((await f.Service.ListLinksAsync(new(Search: "yağ filtresi"))).Single().PartId == f.PartA);
            Check((await f.Service.ListLinksAsync(new(f.VehicleB, Search: "DEMO 1.6"))).Single().PartId == f.PartB);
            Check((await f.Service.ListLinksAsync(new(Year: 0))).Count == 2);
            await Reject(() => f.Service.ListLinksAsync(new(Year: -1)));
        });
        await Scenario("Uyumluluk güncellenir; eski form ve çakışan güncelleme reddedilir", async f =>
        {
            var id = await f.Service.CreateLinkAsync(f.Input());
            await f.Service.CreateLinkAsync(f.Input() with { YearFrom = 2021, YearTo = 2024 });
            var row = (await f.Service.ListLinksAsync()).Single(x => x.Id == id);
            await Reject(() => f.Service.UpdateLinkAsync(id, f.Input() with { YearTo = 2022 }, row.Version));
            Check((await f.Service.ListLinksAsync()).Single(x => x.Id == id).YearTo == 2020);
            await f.Service.UpdateLinkAsync(id, f.Input() with { Engine = "Demo 2.0", YearFrom = 2016 }, row.Version);
            await Reject(() => f.Service.UpdateLinkAsync(id, f.Input(), row.Version));
            await Reject(() => f.Service.DeleteLinkAsync(id, row.Version));
            Check((await f.Service.ListLinksAsync()).Single(x => x.Id == id).Engine == "Demo 2.0");
        });
        await Scenario("Olmayan parça/araç ve geçersiz yıllar yetim veya yarım kayıt oluşturmaz", async f =>
        {
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { PartId = Guid.NewGuid() }));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { VehicleModelId = Guid.NewGuid() }));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { Engine = " " }));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { YearFrom = 2021, YearTo = 2019 }));
            await Reject(() => f.Service.CreateLinkAsync(f.Input() with { YearTo = 2101 }));
            Check((await f.Service.ListLinksAsync()).Count == 0);
        });
        await Scenario("İlişkili araç/parça silinemez; ilişki silinince stok ve kartlar korunur", async f =>
        {
            await new EfStockService(f.File).ReceiveAsync(f.PartA, 5, "Uyumluluk stok koruma denemesi");
            var id = await f.Service.CreateLinkAsync(f.Input());
            var vehicle = (await f.Service.ListVehiclesAsync()).Single(x => x.Id == f.VehicleA);
            await Reject(() => f.Service.DeleteVehicleAsync(vehicle.Id, vehicle.Version));
            await f.Service.CreateLinkAsync(f.Input() with { PartId = f.PartB });
            await Reject(() => f.Catalog.DeleteAsync(f.PartB));
            foreach (var row in await f.Service.ListLinksAsync())
                await f.Service.DeleteLinkAsync(row.Id, row.Version);
            Check((await f.Catalog.ListPartsAsync()).Single(x => x.Id == f.PartA).StockQuantity == 5);
            Check((await new EfStockService(f.File).ListMovementsAsync()).Count == 1);
            Check((await f.Service.ListVehiclesAsync()).Count == 2);
            await f.Service.DeleteVehicleAsync(vehicle.Id, vehicle.Version);
            await f.Catalog.DeleteAsync(f.PartB);
            await Reject(() => f.Service.DeleteLinkAsync(id, Guid.NewGuid()));
        });
        await Scenario("Veritabanı foreign key, yıl, motor ve benzersiz marka/model kısıtlarını uygular", async f =>
        {
            await using var db = InventoryDatabase.Open(f.File);
            var vehicle = new VehicleModel("Demo", "Model-A");
            db.VehicleModels.Add(vehicle);
            await ExpectDbUpdateRejection(() => db.SaveChangesAsync(), 2067);
            db.ChangeTracker.Clear();
            await ExpectSqliteRejection(() => InsertRaw(db, f.PartA, Guid.NewGuid(), "RAW", 2015, 2020), 787);
            await ExpectSqliteRejection(() => InsertRaw(db, Guid.NewGuid(), f.VehicleA, "RAW", 2015, 2020), 787);
            await ExpectSqliteRejection(() => InsertRaw(db, f.PartA, f.VehicleA, "RAW", 2020, 2015), 275);
            await ExpectSqliteRejection(() => InsertRaw(db, f.PartA, f.VehicleA, "", 2015, 2020), 275);
            Check((await f.Service.ListLinksAsync()).Count == 0);
        });
        await Scenario("INSERT ve UPDATE trigger'ları servis atlanınca da yıl çakışmasını engeller", async f =>
        {
            await f.Service.CreateLinkAsync(f.Input());
            var other = await f.Service.CreateLinkAsync(f.Input() with { YearFrom = 2021, YearTo = 2024 });
            await using var db = InventoryDatabase.Open(f.File);
            await ExpectSqliteRejection(() => InsertRaw(db, f.PartA, f.VehicleA, "Demo 1.6", 2019, 2023), 1811);
            await ExpectSqliteRejection(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE PartVehicleCompatibilities SET YearFrom = {2020} WHERE Id = {other}"), 1811);
            Check((await f.Service.ListLinksAsync()).Single(x => x.Id == other).YearFrom == 2021);
            await ExpectForeignKeyRejection(() => db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM VehicleModels WHERE Id = {f.VehicleA}"));
            await ExpectForeignKeyRejection(() => db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Parts WHERE Id = {f.PartA}"));
        });
        await Scenario("Aynı kaydı iki bağlantı düzenlerse ikinci yazma sürüm çakışması verir", async f =>
        {
            var id = await f.Service.CreateLinkAsync(f.Input());
            await using var first = InventoryDatabase.Open(f.File);
            await using var second = InventoryDatabase.Open(f.File);
            var a = await first.PartVehicleCompatibilities.SingleAsync(x => x.Id == id);
            var b = await second.PartVehicleCompatibilities.SingleAsync(x => x.Id == id);
            a.UpdateDetails(f.PartA, f.VehicleA, "İlk değişiklik", 2015, 2020);
            b.UpdateDetails(f.PartA, f.VehicleA, "İkinci değişiklik", 2015, 2020);
            await first.SaveChangesAsync();
            try { await second.SaveChangesAsync(); throw new InvalidOperationException("İkinci yazma reddedilmeliydi."); }
            catch (DbUpdateConcurrencyException) { }
            Check((await f.Service.ListLinksAsync()).Single().Engine == "İlk değişiklik");
        });
        await Scenario("Eşzamanlı çakışan iki yeni aralıktan yalnızca biri kaydedilir", async f =>
        {
            using var ready = new ManualResetEventSlim(false);
            async Task<bool> Attempt(CompatibilityInput input)
            {
                ready.Wait();
                try { await f.Service.CreateLinkAsync(input); return true; }
                catch (BusinessRuleException) { return false; }
            }
            var a = Task.Run(() => Attempt(f.Input()));
            var b = Task.Run(() => Attempt(f.Input() with { YearFrom = 2019, YearTo = 2023 }));
            ready.Set();
            Check((await Task.WhenAll(a, b)).Count(x => x) == 1);
            Check((await f.Service.ListLinksAsync()).Count == 1);
        });
        await Scenario("Araç/parça adı değişince ilişki kimliği korunur ve liste güncel adları gösterir", async f =>
        {
            var id = await f.Service.CreateLinkAsync(f.Input());
            var vehicle = (await f.Service.ListVehiclesAsync()).Single(x => x.Id == f.VehicleA);
            await f.Service.UpdateVehicleAsync(vehicle.Id, new("Güncel Marka", "Güncel Model"), vehicle.Version);
            var category = (await f.Catalog.ListCategoriesAsync()).First().Id;
            await f.Catalog.UpdateAsync(f.PartA, new("COMP-A", "Güncel parça", category, 100m, 2, (await f.Catalog.ListPartsAsync()).Single(x => x.Id == f.PartA).Version));
            var row = (await f.Service.ListLinksAsync()).Single();
            Check(row.Id == id && row.Brand == "Güncel Marka" && row.PartName == "Güncel parça");
            var cancelled = new CancellationToken(true);
            try { await f.Service.CreateLinkAsync(f.Input() with { Engine = "İptal" }, cancelled); throw new InvalidOperationException("İptal edilmeliydi."); }
            catch (OperationCanceledException) { }
            Check((await f.Service.ListLinksAsync()).Count == 1);
        });
        await Scenario("Satış sürümünden yükseltme müşteri, 400 TL satış, 7/3 stok ve hareketleri korur", async f =>
        {
            var file = Path.Combine(directory, "compatibility-upgrade-" + Guid.NewGuid().ToString("N") + ".db");
            var partA = new Part("UP-A", "Korunan A", 100m, 2);
            var partB = new Part("UP-B", "Korunan B", 50m, 2);
            var customer = Guid.NewGuid(); var saleId = Guid.NewGuid();
            await using (var old = InventoryDatabase.Open(file))
            {
                var previous = old.Database.GetMigrations().Single(x => x.EndsWith("_ContactsAndSales"));
                await old.GetService<IMigrator>().MigrateAsync(previous);
                var category = await old.Categories.Select(x => x.Id).FirstAsync();
                await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Contacts (Id,ContactKind,Code,Name,Phone,Email,Version) VALUES ({customer},1,{"UP-C"},{"Korunan Müşteri"},{""},{""},{Guid.NewGuid()})");
                await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Sales (Id,RequestId,CustomerId,CustomerName,Number,OccurredAtUtc,TotalAmount) VALUES ({saleId},{Guid.NewGuid()},{customer},{"Korunan Müşteri"},{"UP-SALE"},{DateTime.UtcNow},40000)");
                foreach (var (part, initial, sold, price) in new[] { (partA, 10, 3, 10000L), (partB, 5, 2, 5000L) })
                {
                    await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Parts (Id,Code,Name,CategoryId,SalePrice,StockQuantity,CriticalStockLevel,Version) VALUES ({part.Id},{part.Code},{part.Name},{category},{price},{initial-sold},2,{part.Version})");
                    await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO SaleLines (Id,SaleId,PartId,PartCode,PartName,Quantity,UnitPrice) VALUES ({Guid.NewGuid()},{saleId},{part.Id},{part.Code},{part.Name},{sold},{price})");
                    await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO StockMovements (Id,PartId,SaleId,Type,Quantity,Reference,OccurredAtUtc) VALUES ({Guid.NewGuid()},{part.Id},NULL,1,{initial},{"Önceki giriş"},{DateTime.UtcNow})");
                    await old.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO StockMovements (Id,PartId,SaleId,Type,Quantity,Reference,OccurredAtUtc) VALUES ({Guid.NewGuid()},{part.Id},{saleId},2,{sold},{"Önceki satış"},{DateTime.UtcNow})");
                }
            }
            var catalog = new EfPartCatalog(file);
            await catalog.InitializeAsync();
            var parts = await catalog.ListPartsAsync();
            Check(parts.Single(x => x.Id == partA.Id).StockQuantity == 7 && parts.Single(x => x.Id == partB.Id).StockQuantity == 3);
            Check((await new EfSalesService(file).ListAsync()).Single().TotalAmount == 400m);
            Check((await new EfSalesService(file).GetLinesAsync(saleId)).Count == 2);
            Check((await new EfStockService(file).ListMovementsAsync()).Count == 4);
            Check((await new EfContactService(file).ListAsync(ContactKind.Customer)).Single().Id == customer);
            var service = new EfCompatibilityService(file);
            var vehicle = await service.CreateVehicleAsync(new("Demo", "Yükseltme"));
            await service.CreateLinkAsync(new(partA.Id, vehicle, "Demo", 2015, 2020));
            await using var reopened = InventoryDatabase.Open(file);
            Check(!(await reopened.Database.GetPendingMigrationsAsync()).Any());
            Check((await service.ListLinksAsync()).Count == 1);
        });
        return (passed, failed);

        async Task Scenario(string name, Func<Fixture, Task> action)
        {
            try { var fixture = await Fixture.CreateAsync(directory); await action(fixture); passed++; Console.WriteLine("PASS: " + name); }
            catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {name}: {ex}"); }
        }
    }

    private static Task<int> InsertRaw(InventoryDbContext db, Guid part, Guid vehicle, string engine, int from, int to)
        => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO PartVehicleCompatibilities (Id, PartId, VehicleModelId, Engine, EngineKey, YearFrom, YearTo, Version) VALUES ({Guid.NewGuid()}, {part}, {vehicle}, {engine}, {engine.ToUpperInvariant()}, {from}, {to}, {Guid.NewGuid()})");
    private static async Task ExpectSqliteRejection(Func<Task> action, int code)
    {
        try { await action(); }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == code) { return; }
        throw new InvalidOperationException("Veritabanı kısıtı reddetmeliydi: " + code);
    }
    private static async Task ExpectDbUpdateRejection(Func<Task> action, int code)
    {
        try { await action(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite && sqlite.SqliteExtendedErrorCode == code) { return; }
        throw new InvalidOperationException("EF veritabanı kısıtı reddetmeliydi: " + code);
    }
    private static async Task ExpectForeignKeyRejection(Func<Task> action)
    {
        try { await action(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 && ex.Message.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase)) { return; }
        throw new InvalidOperationException("İlişkili kaydın fiziksel silinmesi foreign key tarafından engellenmeliydi.");
    }
    private static async Task Reject(Func<Task> action)
    {
        try { await action(); }
        catch (BusinessRuleException) { return; }
        throw new InvalidOperationException("İşlemin reddedilmesi bekleniyordu.");
    }
    private static void Check(bool condition)
    { if (!condition) throw new InvalidOperationException("Beklenen uyumluluk verisi oluşmadı."); }
    private sealed record Fixture(string File, EfPartCatalog Catalog, EfCompatibilityService Service,
        Guid PartA, Guid PartB, Guid VehicleA, Guid VehicleB)
    {
        public CompatibilityInput Input() => new(PartA, VehicleA, "Demo 1.6", 2015, 2020);
        public static async Task<Fixture> CreateAsync(string directory)
        {
            var file = Path.Combine(directory, "compatibility-" + Guid.NewGuid().ToString("N") + ".db");
            var catalog = new EfPartCatalog(file);
            await catalog.InitializeAsync();
            var category = (await catalog.ListCategoriesAsync()).First().Id;
            var a = await catalog.CreateAsync(new("COMP-A", "Yağ filtresi", category, 100m, 2));
            var b = await catalog.CreateAsync(new("COMP-B", "Fren parçası", category, 50m, 2));
            var service = new EfCompatibilityService(file);
            var va = await service.CreateVehicleAsync(new("Demo", "Model-A"));
            var vb = await service.CreateVehicleAsync(new("Demo", "Model-B"));
            return new(file, catalog, service, a, b, va, vb);
        }
    }
}
