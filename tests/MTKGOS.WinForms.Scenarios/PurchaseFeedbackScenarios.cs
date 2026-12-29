using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Accounts;
using MTKGOS.Application.Sales;
using MTKGOS.Application.Shop;
using MTKGOS.Domain.Entities;
using MTKGOS.WinForms.Accounts;

internal static class PurchaseFeedbackScenarios
{
    private static T Get<T>(Control owner, string name) where T : Control => owner.Controls.Find(name, true).OfType<T>().Single();
    private static void Pump(Func<bool> done)
    {
        var end = DateTime.UtcNow.AddSeconds(15);
        while (!done())
        {
            System.Windows.Forms.Application.DoEvents(); Thread.Sleep(1);
            if (DateTime.UtcNow > end) throw new TimeoutException("Satın alma ekranı beklenenden uzun sürdü.");
        }
        System.Windows.Forms.Application.DoEvents();
    }
    internal static void Run(Action<string, Action> test, Action<bool> check, string folder)
    {
        var user = Task.Run(async () =>
        {
            var accounts = new MTKGOS.Infrastructure.Accounts.EfAccountService(Path.Combine(folder, "feedback-account.db"));
            await accounts.InitializeAsync();
            await accounts.CreateAdministratorAsync(new("feedback-admin", "Sentetik Yönetici", "Sentetik!Test123"));
            return await accounts.RegisterAsync(new("feedback-user", "Sentetik Kullanıcı", "Sentetik!Test123"));
        }).GetAwaiter().GetResult();
        void Purchase(ShopForm form, DialogResult answer)
        {
            using var timer = new System.Windows.Forms.Timer { Interval = 20 };
            timer.Tick += (_, _) =>
            {
                var dialog = System.Windows.Forms.Application.OpenForms.Cast<Form>().FirstOrDefault(x => x.Text == "Satın Alma Onayı");
                if (dialog is not null) { dialog.DialogResult = answer; dialog.Close(); }
            };
            timer.Start(); Get<SimpleButton>(form, "btnPurchase").PerformClick(); Pump(() => !form.IsBusy);
        }
        ShopForm Open(RefreshFailureShop service)
        {
            var form = new ShopForm(service, user); form.Show(); Pump(() => !form.IsBusy);
            Get<SimpleButton>(form, "btnShopAddToCart").PerformClick(); return form;
        }
        test("Satın alma kaydından sonra liste yenilemesi bozulsa da başarı ve satış numarası korunur", () =>
        {
            var service = new RefreshFailureShop(); using var form = Open(service);
            Purchase(form, DialogResult.Yes);
            var status = Get<LabelControl>(form, "lblShopStatus").Text;
            check(service.Purchases == 1 && status.Contains("FEEDBACK-01") && status.Contains("yenile", StringComparison.OrdinalIgnoreCase));
            check(((GridView)Get<GridControl>(form, "grdMyCart").MainView).DataRowCount == 0 && !Get<SimpleButton>(form, "btnPurchase").Enabled);
        });
        test("Satın alma onayı reddedilince bekleniyor mesajı kalmaz ve sepet korunur", () =>
        {
            var service = new RefreshFailureShop(); using var form = Open(service);
            Purchase(form, DialogResult.No);
            check(service.Purchases == 0 && Get<LabelControl>(form, "lblShopStatus").Text.Contains("vazgeçildi"));
            check(((GridView)Get<GridControl>(form, "grdMyCart").MainView).DataRowCount == 1 && Get<SimpleButton>(form, "btnPurchase").Enabled);
        });
    }
    private sealed class RefreshFailureShop : IShopService
    {
        public int Purchases { get; private set; }
        public Task<IReadOnlyList<ProductRow>> ListProductsAsync(CancellationToken token = default)
        {
            if (Purchases > 0) throw new IOException("Sentetik yenileme hatası");
            return Task.FromResult<IReadOnlyList<ProductRow>>([new(Guid.NewGuid(), "FEEDBACK-P", "Test Ürünü", "Filtre", 100m, 5)]);
        }
        public Task<SaleSummary> PurchaseAsync(Guid requestId, IReadOnlyList<CheckoutLine> lines, CancellationToken token = default)
        {
            Purchases++;
            return Task.FromResult(new SaleSummary(Guid.NewGuid(), "FEEDBACK-01", "Sentetik Kullanıcı", DateTime.UtcNow, 100m));
        }
        public Task<IReadOnlyList<SaleSummary>> ListMyOrdersAsync(CancellationToken token = default) => Task.FromResult<IReadOnlyList<SaleSummary>>([]);
        public Task<IReadOnlyList<SaleLineRow>> GetMyOrderLinesAsync(Guid saleId, CancellationToken token = default) => Task.FromResult<IReadOnlyList<SaleLineRow>>([]);
    }
}
