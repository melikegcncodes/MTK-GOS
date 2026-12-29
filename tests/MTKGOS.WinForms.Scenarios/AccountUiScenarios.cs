using System.Runtime.InteropServices;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.Catalog;
using MTKGOS.Application.Sales;
using MTKGOS.Domain.Entities;
using MTKGOS.Infrastructure.Accounts;
using MTKGOS.Infrastructure.Appearance;
using MTKGOS.Infrastructure.Security;
using MTKGOS.Infrastructure.Shop;
using MTKGOS.WinForms;
using MTKGOS.WinForms.Accounts;

internal static class AccountUiScenarios
{
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr context, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
    private static void CheckAccountCaption(Form form)
    {
        if (!form.ControlBox || !form.MinimizeBox || !form.MaximizeBox && form is ShopForm)
            throw new InvalidOperationException("Standart pencere düğmeleri korunmadı.");
        if (SystemInformation.HighContrast) return;
        void Verify()
        {
            System.Windows.Forms.Application.DoEvents(); _ = DwmFlush();
            using var image = new Bitmap(form.Width, form.Height);
            using (var graphics = Graphics.FromImage(image))
            {
                var dc = graphics.GetHdc();
                try { if (!PrintWindow(form.Handle, dc, 2)) throw new IOException("Başlık yakalanamadı."); }
                finally { graphics.ReleaseHdc(dc); }
            }
            var y = Math.Max(2, (form.Height - form.ClientSize.Height) / 3);
            var actual = image.GetPixel(form.Width / 2, y); var expected = AccountFormStyle.Surface;
            if (Math.Abs(actual.R - expected.R) > 2 || Math.Abs(actual.G - expected.G) > 2 || Math.Abs(actual.B - expected.B) > 2)
                throw new InvalidOperationException("Giriş/alışveriş başlığı temanın lacivert yüzeyini izlemiyor.");
        }
        Verify();
        typeof(Control).GetMethod("RecreateHandle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(form, null);
        Verify();
    }
    private static T Get<T>(Control form, string name) where T : Control => form.Controls.Find(name, true).OfType<T>().Single();
    private static void Pump(Func<bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(40);
        do
        {
            System.Windows.Forms.Application.DoEvents(); Thread.Sleep(1);
            if (DateTime.UtcNow > until) throw new TimeoutException("Hesap ekranı işlemi tamamlanmadı.");
        } while (!done());
        System.Windows.Forms.Application.DoEvents();
    }
    private static T Wait<T>(Task<T> task) { Pump(() => task.IsCompleted); return task.GetAwaiter().GetResult(); }
    private static void CheckLoginLayout(LoginForm form)
    {
        foreach (var name in new[] { "txtLoginUserName", "txtLoginPassword", "txtLoginDisplayName", "txtLoginRepeatPassword" })
        {
            var edit = Get<TextEdit>(form, name);
            if (!edit.Visible) continue;
            using var graphics = edit.CreateGraphics();
            if (edit.Height < Math.Ceiling(edit.Properties.Appearance.Font.GetHeight(graphics)) + 4 || edit.Bottom > edit.Parent!.ClientSize.Height)
                throw new InvalidOperationException("Giriş alanı yüksek DPI'da kesiliyor: " + name);
        }
    }
    private static void Capture(Form form, string? path)
    {
        if (path is null) return;
        using var image = new Bitmap(form.Width, form.Height);
        using (var graphics = Graphics.FromImage(image))
        {
            var dc = graphics.GetHdc();
            try { if (!PrintWindow(form.Handle, dc, 2)) throw new IOException("Pencere yakalanamadı."); }
            finally { graphics.ReleaseHdc(dc); }
        }
        image.Save(path);
    }
    internal static void Run(Action<string, Action> test, Action<bool> check, string folder, string? evidence = null)
    {
        var path = Path.Combine(folder, "account-ui.db");
        var accounts = new EfAccountService(path);
        UserSession admin = null!, user = null!;
        test("İlk açılışta admin kurulumu; eşleşmeyen şifre reddi ve şifre maskeleme", () =>
        {
            using var login = new LoginForm(accounts); login.Show();
            Pump(() => Get<SimpleButton>(login, "btnLoginSubmit").Enabled);
            check(login.Mode == LoginMode.FirstAdministrator);
            CheckAccountCaption(login);
            CheckLoginLayout(login);
            check(Get<TextEdit>(login, "txtLoginPassword").Properties.UseSystemPasswordChar);
            Capture(login, evidence is null ? null : Path.Combine(evidence, "01-ilk-admin.png"));
            Get<TextEdit>(login, "txtLoginDisplayName").Text = "Sunum Yöneticisi";
            Get<TextEdit>(login, "txtLoginUserName").Text = "admin-ui";
            Get<TextEdit>(login, "txtLoginPassword").Text = "Sentetik!Test123";
            Get<TextEdit>(login, "txtLoginRepeatPassword").Text = "uyusmuyor";
            Get<SimpleButton>(login, "btnLoginSubmit").PerformClick();
            check(Get<LabelControl>(login, "lblLoginStatus").Text.Contains("eşleşmiyor"));
            Get<TextEdit>(login, "txtLoginRepeatPassword").Text = "Sentetik!Test123";
            login.Authenticated += session => admin = session;
            Get<SimpleButton>(login, "btnLoginSubmit").PerformClick(); Pump(() => admin is not null);
            check(admin.Role == AccountRole.Admin && Get<TextEdit>(login, "txtLoginPassword").Text == ""); login.Close();
        });
        test("Normal giriş ekranından kayıt olan hesap kullanıcıdır; admin rol seçimi bulunmaz", () =>
        {
            using var login = new LoginForm(accounts); login.Show();
            Pump(() => Get<SimpleButton>(login, "btnLoginSubmit").Enabled);
            check(login.Mode == LoginMode.SignIn);
            CheckLoginLayout(login);
            Get<TextEdit>(login, "txtLoginUserName").Text = "admin-ui";
            Capture(login, evidence is null ? null : Path.Combine(evidence, "02-giris.png"));
            Get<TextEdit>(login, "txtLoginUserName").Text = "";
            Get<SimpleButton>(login, "btnLoginSwitch").PerformClick();
            check(login.Mode == LoginMode.Register && login.Controls.Find("comboRole", true).Length == 0);
            CheckLoginLayout(login);
            Capture(login, evidence is null ? null : Path.Combine(evidence, "03-kayit.png"));
            Get<TextEdit>(login, "txtLoginDisplayName").Text = "Sunum Kullanıcısı";
            Get<TextEdit>(login, "txtLoginUserName").Text = "kullanici-ui";
            Get<TextEdit>(login, "txtLoginPassword").Text = "Sentetik!Test123";
            Get<TextEdit>(login, "txtLoginRepeatPassword").Text = "Sentetik!Test123";
            login.Authenticated += session => user = session;
            Get<SimpleButton>(login, "btnLoginSubmit").PerformClick(); Pump(() => user is not null);
            check(user.Role == AccountRole.User); login.Close();
        });
        test("Kullanıcı ekranında ürün arama, sepet ve yalnız kendi siparişleri; yönetim kontrolleri yok", () =>
        {
            var services = new AdminServices(path, accounts, admin);
            Wait(Task.Run(async () =>
            {
                var categories = await services.Catalog.ListCategoriesAsync();
                foreach (var pair in new[] { ("FILTRE-01", "Yağ Filtresi", 150m), ("FREN-02", "Fren Balatası", 450m) })
                {
                    var id = await services.Catalog.CreateAsync(new PartInput(pair.Item1, pair.Item2, categories.Single(x => x.Name == (pair.Item1.StartsWith("FILTRE") ? "Filtre" : "Fren")).Id, pair.Item3, 2));
                    await services.Stock.ReceiveAsync(id, 12, "Sentetik stok");
                }
                return true;
            }));
            using var shop = new ShopForm(new EfShopService(path, accounts, user), user); shop.Show(); Pump(() => !shop.IsBusy);
            CheckAccountCaption(shop);
            var products = Get<GridControl>(shop, "grdProducts"); var view = (GridView)products.MainView;
            check(view.DataRowCount == 2);
            Get<SearchControl>(shop, "searchProducts").Text = "FILTRE"; check(view.DataRowCount == 1);
            Get<SpinEdit>(shop, "spinShopQuantity").Value = 2;
            Get<SimpleButton>(shop, "btnShopAddToCart").PerformClick();
            check(((GridView)Get<GridControl>(shop, "grdMyCart").MainView).DataRowCount == 1 && Get<SimpleButton>(shop, "btnPurchase").Enabled);
            foreach (var name in new[] { "btnSavePart", "btnDeletePart", "btnReceiveStock", "btnCustomers", "btnAiAssistant", "btnExportPdf" })
                check(shop.Controls.Find(name, true).Length == 0);
            Capture(shop, evidence is null ? null : Path.Combine(evidence, "04-kullanici-sepet.png"));
            // Confirm only this synthetic test's purchase dialog via the live UI.
            using var confirm = new System.Windows.Forms.Timer { Interval = 50 };
            confirm.Tick += (_, _) =>
            {
                if (System.Windows.Forms.Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != shop && x.Text == "Satın Alma Onayı") is { } active)
                { active.DialogResult = DialogResult.Yes; active.Close(); }
            };
            confirm.Start(); Get<SimpleButton>(shop, "btnPurchase").PerformClick();
            Pump(() => !shop.IsBusy); confirm.Stop();
            check(((GridView)Get<GridControl>(shop, "grdMyCart").MainView).DataRowCount == 0);
            check(((GridView)Get<GridControl>(shop, "grdMyOrders").MainView).DataRowCount == 1);
            check(Wait(Task.Run(() => services.Sales.ListAsync())).Single().TotalAmount == 300m);
            check(Wait(Task.Run(() => services.Catalog.ListPartsAsync())).Single(x => x.Code == "FILTRE-01").StockQuantity == 10);
            var tabs = Get<DevExpress.XtraTab.XtraTabControl>(shop, "tabsShop");
            tabs.SelectedTabPageIndex = 1;
            Capture(shop, evidence is null ? null : Path.Combine(evidence, "06-satin-aldiklarim.png"));
            var detailSeen = false;
            using var closeDetails = new System.Windows.Forms.Timer { Interval = 100 };
            closeDetails.Tick += (_, _) =>
            {
                if (System.Windows.Forms.Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != shop && x.Text.StartsWith("S-")) is not { } detail) return;
                closeDetails.Stop(); detailSeen = true;
                check(detail.Controls.OfType<GridControl>().Single().MainView is GridView detailView && detailView.DataRowCount == 1);
                CheckAccountCaption(detail);
                Capture(detail, evidence is null ? null : Path.Combine(evidence, "07-satin-alma-detayi.png"));
                detail.Close();
            };
            closeDetails.Start(); Get<SimpleButton>(shop, "btnMyOrderDetails").PerformClick();
            Pump(() => !shop.IsBusy); closeDetails.Stop(); check(detailSeen);
            tabs.SelectedTabPageIndex = 0;
            Get<SimpleButton>(shop, "btnShopClear").PerformClick(); check(!Get<SimpleButton>(shop, "btnPurchase").Enabled);
            var loggedOut = false; shop.SignOutRequested += (_, _) => loggedOut = true;
            Get<SimpleButton>(shop, "btnShopSignOut").PerformClick(); check(loggedOut); shop.Close();
        });
        test("Admin ekranında mevcut yönetim menüleri ve oturum kapatma düğmesi korunur", () =>
        {
            using var form = new MainForm(new AppearanceStore(Path.Combine(folder, "admin-style")), path, new AdminServices(path, accounts, admin));
            form.Show();
            Pump(() => !(bool)typeof(MainForm).GetField("_catalogBusy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(form)!);
            foreach (var name in new[] { "btnParts", "btnStockMovements", "btnSales", "btnCustomers", "btnSuppliers", "btnAiAssistant", "btnSignOut" })
                check(Get<SimpleButton>(form, name).Visible);
            Capture(form, evidence is null ? null : Path.Combine(evidence, "05-admin.png"));
            var loggedOut = false; form.SignOutRequested += (_, _) => loggedOut = true;
            Get<SimpleButton>(form, "btnSignOut").PerformClick(); check(loggedOut); form.Close();
        });
        test("Uygulama girişten doğru role yönlendirir; kullanıcı çıkışından sonra admin girişi çalışır", () =>
        {
            using var context = new LoginApplicationContext(path);
            void Login(string name)
            {
                var login = (LoginForm)context.MainForm!;
                Pump(() => Get<SimpleButton>(login, "btnLoginSubmit").Enabled);
                Get<TextEdit>(login, "txtLoginUserName").Text = name;
                Get<TextEdit>(login, "txtLoginPassword").Text = "Sentetik!Test123";
                Get<SimpleButton>(login, "btnLoginSubmit").PerformClick();
                Pump(() => context.MainForm is not LoginForm);
            }
            Login("kullanici-ui"); check(context.MainForm is ShopForm);
            var shop = (ShopForm)context.MainForm!; Pump(() => !shop.IsBusy);
            check(((GridView)Get<GridControl>(shop, "grdMyCart").MainView).DataRowCount == 0);
            Get<SimpleButton>(shop, "btnShopSignOut").PerformClick(); Pump(() => context.MainForm is LoginForm);
            Login("admin-ui"); check(context.MainForm is MainForm);
            var form = (MainForm)context.MainForm!;
            Pump(() => !(bool)typeof(MainForm).GetField("_catalogBusy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(form)!);
            Get<SimpleButton>(form, "btnSignOut").PerformClick(); Pump(() => context.MainForm is LoginForm);
            context.MainForm!.Close();
        });
        accounts.SignOut(admin); accounts.SignOut(user);
    }
    internal static int Evidence(string folder)
    {
        Directory.CreateDirectory(folder);
        var failed = 0;
        Run((title, action) =>
        {
            try { action(); Console.WriteLine("PASS: " + title); }
            catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL: " + title + ": " + ex); }
        }, value => { if (!value) throw new InvalidOperationException("Ekran kontrolü başarısız."); }, Path.Combine(folder, Guid.NewGuid().ToString("N")), folder);
        return failed == 0 ? 0 : 1;
    }
}
