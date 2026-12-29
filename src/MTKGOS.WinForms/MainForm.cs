using DevExpress.XtraEditors;

namespace MTKGOS.WinForms
{
    public partial class MainForm : XtraForm
    {
        public MainForm() : this(new MTKGOS.Infrastructure.Appearance.AppearanceStore(MTKGOS.Infrastructure.Appearance.AppearanceStore.DefaultDirectory)) { }

        internal MainForm(MTKGOS.Infrastructure.Appearance.AppearanceStore appearanceStore, string? databasePath = null,
            MTKGOS.Infrastructure.Security.AdminServices? services = null)
        {
            _appearanceStore = appearanceStore;
            var path = databasePath ?? MTKGOS.Infrastructure.Data.InventoryDatabase.DefaultPath;
            _adminServices = services ?? MTKGOS.Infrastructure.Security.AdminServices.Locked(path);
            _catalog = _adminServices.Catalog;
            _stockService = _adminServices.Stock;
            _contactService = _adminServices.Contacts;
            _salesService = _adminServices.Sales;
            _compatibilityService = _adminServices.Compatibility;
            if (services is not null) _databaseReady = Task.CompletedTask;
            InitializeComponent();
            InitializeCatalog(); // Olayları bağlar; Designer içinde veritabanı açmaz.
            InitializeStock();
            InitializeContacts();
            InitializeSales();
            InitializeCompatibility();
            InitializeAi();
            InitializeDashboard();
            InitializeUserFeatures();
            InitializeSessionControls();
        }
    }
}
