using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Compatibility;
using MTKGOS.Application.Contacts;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Catalog;
using MTKGOS.Infrastructure.Data;
using MTKGOS.Infrastructure.Security;
using MTKGOS.Infrastructure.Shop;

internal static class AccountScenarios
{
    internal static async Task<(int Passed, int Failed)> RunAsync(string folder)
    {
        var path = Path.Combine(folder, "accounts.db");
        var service = new EfAccountService(path);
        var passed = 0; var failed = 0;
        void Check(bool value) { if (!value) throw new InvalidOperationException("Beklenen hesap/yetki durumu oluşmadı."); }
        async Task Test(string title, Func<Task> action)
        {
            try { await action(); passed++; Console.WriteLine("PASS: " + title); }
            catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL: " + title + ": " + ex); }
        }
        async Task Denied(Func<Task> action, string? expected = null)
        {
            try { await action(); }
            catch (BusinessRuleException ex) when (expected is null || ex.Message.Contains(expected)) { return; }
            throw new InvalidOperationException("Yetkisiz veya geçersiz işlem reddedilmeliydi.");
        }
        const string password = "Sentetik!Test123";
        UserSession admin = null!, firstUser = null!, otherUser = null!;
        Guid partId = default, orderId = default;
        AdminServices adminServices = null!;
        EfShopService shop = null!, otherShop = null!;
        await Test("Hesap migration eski ürünleri ve satış şemasını korur", async () =>
        {
            await using (var old = InventoryDatabase.Open(path))
                await old.GetService<IMigrator>().MigrateAsync("20261219215219_VehicleCompatibility");
            var oldCatalog = new EfPartCatalog(path);
            Guid category;
            await using (var legacy = InventoryDatabase.Open(path)) category = await legacy.Categories.Select(x => x.Id).FirstAsync();
            partId = await oldCatalog.CreateAsync(new PartInput("ACCOUNT-TEST", "Sunum Ürünü", category, 125.50m, 2));
            await service.InitializeAsync();
            await service.InitializeAsync();
            Check((await oldCatalog.ListPartsAsync()).Single().Id == partId && await service.NeedsAdministratorAsync());
        });
        await Test("Admin oluşturulmadan normal kayıt açılamaz; ilk admin kalıcıdır", async () =>
        {
            await Denied(() => service.RegisterAsync(new NewAccount("early", "Erken Kullanıcı", password)));
            admin = await service.CreateAdministratorAsync(new NewAccount("admin-test", "Test Yönetici", password));
            Check(admin.Role == AccountRole.Admin && admin.CustomerId is null && !await service.NeedsAdministratorAsync());
            adminServices = new AdminServices(path, service, admin);
            await adminServices.Stock.ReceiveAsync(partId, 10, "Hesap testi");
        });
        await Test("İkinci ilk-admin isteği yeni admin açamaz", async () =>
        {
            await Denied(() => service.CreateAdministratorAsync(new NewAccount("second-admin", "İkinci Yönetici", password)));
            await using var db = InventoryDatabase.Open(path);
            Check(await db.UserAccounts.CountAsync(x => x.Role == AccountRole.Admin) == 1);
        });
        await Test("Yeni kayıt yalnız kullanıcı rolü alır; ayrı müşteriyle atomik kaydedilir", async () =>
        {
            firstUser = await service.RegisterAsync(new NewAccount("alice", "Birinci Kullanıcı", password));
            otherUser = await service.RegisterAsync(new NewAccount("bob", "İkinci Kullanıcı", password));
            Check(firstUser.Role == AccountRole.User && firstUser.CustomerId.HasValue && firstUser.CustomerId != otherUser.CustomerId);
            await using var db = InventoryDatabase.Open(path);
            Check(await db.Contacts.OfType<Customer>().CountAsync() == 2);
            shop = new EfShopService(path, service, firstUser); otherShop = new EfShopService(path, service, otherUser);
        });
        await Test("Şifre açık metin tutulmaz; aynı şifreli hesaplar farklı özet alır", async () =>
        {
            await using var db = InventoryDatabase.Open(path);
            var hashes = await db.UserAccounts.Select(x => x.PasswordHash).ToListAsync();
            Check(hashes.Count == 3 && hashes.All(x => x.StartsWith("PBKDF2-SHA256$") && !x.Contains(password)) && hashes.Distinct().Count() == 3);
        });
        await Test("Yinelenen kullanıcı adı ve geçersiz şifre kısmi müşteri oluşturmaz", async () =>
        {
            await Denied(() => service.RegisterAsync(new NewAccount(" ALICE ", "Tekrar", password)));
            await Denied(() => service.RegisterAsync(new NewAccount("newuser", "Geçersiz", "short")));
            await Denied(() => service.RegisterAsync(new NewAccount("a' OR 1=1", "Geçersiz", password)));
            await using var db = InventoryDatabase.Open(path);
            Check(await db.UserAccounts.CountAsync() == 3 && await db.Contacts.CountAsync() == 2);
        });
        await Test("Doğru kullanıcı girişi rolü kalıcı kayıttan okur; hatalı giriş reddedilir", async () =>
        {
            var reopened = new EfAccountService(path);
            await reopened.InitializeAsync();
            var login = await reopened.SignInAsync(" ALICE ", password);
            Check(login.Role == AccountRole.User && login.CustomerId == firstUser.CustomerId);
            await Denied(() => service.SignInAsync("alice", "wrong-password"));
            await Denied(() => service.SignInAsync("missing", password));
            await Denied(() => service.SignInAsync("alice", ""));
            reopened.SignOut(login);
        });
        await Test("Art arda hatalı girişler geçici kilitlenir; kilit sonrasında giriş çalışır", async () =>
        {
            for (var i = 0; i < 5; i++) await Denied(() => service.SignInAsync("bob", "wrong-password"));
            await Denied(() => service.SignInAsync("bob", password));
            await using (var db = InventoryDatabase.Open(path))
            {
                var account = await db.UserAccounts.SingleAsync(x => x.Id == otherUser.UserId);
                Check(account.LockedUntilUtc > DateTime.UtcNow && account.FailedAttempts == 5);
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE UserAccounts SET LockedUntilUtc = {DateTime.UtcNow.AddMinutes(-1)} WHERE Id = {otherUser.UserId}");
            }
            var login = await service.SignInAsync("bob", password); Check(login.Role == AccountRole.User); service.SignOut(login);
        });
        await Test("Kullanıcı bütün admin okuma ve yazma servislerinden reddedilir", async () =>
        {
            var denied = new AdminServices(path, service, firstUser);
            var empty = Guid.Empty;
            var input = new PartInput("BAD", "Yetkisiz", empty, 1m, 0);
            var vehicle = new VehicleModelInput("Test", "Test");
            var link = new CompatibilityInput(empty, empty, "Test", 2000, 2020);
            var contact = new ContactInput("BAD", "Yetkisiz", "", "");
            Func<Task>[] calls = [
                () => denied.Catalog.InitializeAsync(), () => denied.Catalog.ListCategoriesAsync(), () => denied.Catalog.ListPartsAsync(),
                () => denied.Catalog.CreateAsync(input), () => denied.Catalog.UpdateAsync(partId, input), () => denied.Catalog.DeleteAsync(partId),
                () => denied.Stock.ListMovementsAsync(), () => denied.Stock.CountTodayAsync(), () => denied.Stock.ReceiveAsync(partId, 1, ""), () => denied.Stock.IssueAsync(partId, 1, ""),
                () => denied.Contacts.ListAsync(ContactKind.Customer), () => denied.Contacts.CreateAsync(ContactKind.Supplier, contact),
                () => denied.Contacts.UpdateAsync(ContactKind.Customer, firstUser.CustomerId!.Value, contact), () => denied.Contacts.DeleteAsync(ContactKind.Customer, firstUser.CustomerId!.Value),
                () => denied.Sales.ListAsync(), () => denied.Sales.GetLinesAsync(empty), () => denied.Sales.TodayRevenueAsync(),
                () => denied.Sales.CheckoutAsync(new CheckoutRequest(Guid.NewGuid(), firstUser.CustomerId!.Value, [new(partId, 1, 125.50m)])),
                () => denied.Compatibility.ListVehiclesAsync(), () => denied.Compatibility.ListLinksAsync(),
                () => denied.Compatibility.CreateVehicleAsync(vehicle), () => denied.Compatibility.UpdateVehicleAsync(empty, vehicle, empty), () => denied.Compatibility.DeleteVehicleAsync(empty, empty),
                () => denied.Compatibility.CreateLinkAsync(link), () => denied.Compatibility.UpdateLinkAsync(empty, link, empty), () => denied.Compatibility.DeleteLinkAsync(empty, empty)
            ];
            foreach (var call in calls) await Denied(call, "yetkiniz");
            Check((await adminServices.Catalog.ListPartsAsync()).Single().StockQuantity == 10);
        });
        await Test("Kullanıcı ürünleri listeler ve kendi adına satın alır; tekrar istek stoktan iki kez düşmez", async () =>
        {
            Check((await shop.ListProductsAsync()).Single().Stock == 10);
            var request = Guid.NewGuid();
            var order = await shop.PurchaseAsync(request, [new(partId, 2, 125.50m)]);
            orderId = order.Id;
            var retry = await shop.PurchaseAsync(request, [new(partId, 2, 125.50m)]);
            Check(order.TotalAmount == 251m && order.Id == retry.Id);
            Check((await adminServices.Catalog.ListPartsAsync()).Single().StockQuantity == 8);
            Check((await adminServices.Sales.ListAsync()).Single().Id == orderId);
            Check((await shop.ListMyOrdersAsync()).Single().Id == orderId);
        });
        await Test("Başka kullanıcının siparişleri listelenmez ve kimlikle ayrıntı okunamaz", async () =>
        {
            Check((await otherShop.ListMyOrdersAsync()).Count == 0);
            await Denied(() => otherShop.GetMyOrderLinesAsync(orderId));
            Check((await shop.GetMyOrderLinesAsync(orderId)).Single().Quantity == 2);
        });
        await Test("Yetersiz stok ve yanlış fiyat satın almayı tamamen geri alır", async () =>
        {
            await Denied(() => shop.PurchaseAsync(Guid.NewGuid(), [new(partId, 99, 125.50m)]));
            await Denied(() => shop.PurchaseAsync(Guid.NewGuid(), [new(partId, 1, .01m)]));
            Check((await shop.ListMyOrdersAsync()).Count == 1 && (await shop.ListProductsAsync()).Single().Stock == 8);
        });
        await Test("Çıkış yapılan oturumla alışveriş veya admin işlemi yapılamaz", async () =>
        {
            service.SignOut(firstUser);
            await Denied(() => shop.ListProductsAsync(), "Oturum");
            await Denied(() => shop.PurchaseAsync(Guid.NewGuid(), [new(partId, 1, 125.50m)]), "Oturum");
            service.SignOut(admin);
            await Denied(() => adminServices.Catalog.ListPartsAsync(), "Oturum");
            await Denied(() => AdminServices.Locked(path).Catalog.CreateAsync(new PartInput("BAD", "BAD", Guid.Empty, 0, 0)), "giriş");
        });
        return (passed, failed);
    }
}
