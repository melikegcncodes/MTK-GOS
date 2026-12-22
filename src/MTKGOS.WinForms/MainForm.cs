using DevExpress.XtraEditors;

namespace MTKGOS.WinForms
{
    public partial class MainForm : XtraForm
    {
        public MainForm() : this(new MTKGOS.Infrastructure.Appearance.AppearanceStore(MTKGOS.Infrastructure.Appearance.AppearanceStore.DefaultDirectory)) { }

        internal MainForm(MTKGOS.Infrastructure.Appearance.AppearanceStore appearanceStore, string? databasePath = null)
        {
            _appearanceStore = appearanceStore;
            var path = databasePath ?? MTKGOS.Infrastructure.Data.InventoryDatabase.DefaultPath;
            _catalog = new MTKGOS.Infrastructure.Catalog.EfPartCatalog(path);
            _stockService = new MTKGOS.Infrastructure.Stock.EfStockService(path);
            _contactService = new MTKGOS.Infrastructure.Contacts.EfContactService(path);
            _salesService = new MTKGOS.Infrastructure.Sales.EfSalesService(path);
            _compatibilityService = new MTKGOS.Infrastructure.Compatibility.EfCompatibilityService(path);
            InitializeComponent();
            InitializeCatalog(); // Olayları bağlar; Designer içinde veritabanı açmaz.
            InitializeStock();
            InitializeContacts();
            InitializeSales();
            InitializeCompatibility();
            InitializeAi();
            InitializeUserFeatures();
        }
    }
}
