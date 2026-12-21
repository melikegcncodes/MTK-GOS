using DevExpress.XtraEditors;

namespace MTKGOS.WinForms
{
    public partial class MainForm : XtraForm
    {
        public MainForm()
        {
            InitializeComponent();
            InitializeCatalog(); // Olayları bağlar; Designer içinde veritabanı açmaz.
            InitializeStock();
            InitializeContacts();
            InitializeSales();
            InitializeCompatibility();
            InitializeAi();
        }
    }
}
