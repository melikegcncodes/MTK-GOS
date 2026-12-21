using DevExpress.XtraEditors;

namespace MTKGOS.WinForms
{
    public partial class MainForm : XtraForm
    {
        public MainForm() : this(new MTKGOS.Infrastructure.Appearance.AppearanceStore(MTKGOS.Infrastructure.Appearance.AppearanceStore.DefaultDirectory)) { }

        internal MainForm(MTKGOS.Infrastructure.Appearance.AppearanceStore appearanceStore)
        {
            _appearanceStore = appearanceStore;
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
