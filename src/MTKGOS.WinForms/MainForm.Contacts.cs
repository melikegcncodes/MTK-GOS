using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.Contacts;
using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private readonly IContactService _contactService;
    private ContactControls? _contactUi;
    private ContactKind _contactKind = ContactKind.Customer;
    private Guid? _selectedContactId;
    private Guid _selectedContactVersion;
    private IReadOnlyList<ContactRow> _contactRows = [];
    private bool _bindingContacts;

    private void InitializeContacts()
    {
        var customers = FindControl<SimpleButton>("btnCustomers");
        var suppliers = FindControl<SimpleButton>("btnSuppliers");
        if (customers is not null) customers.Click += async (_, _) => await RunNavigationAsync(() => OpenContactsAsync(ContactKind.Customer));
        if (suppliers is not null) suppliers.Click += async (_, _) => await RunNavigationAsync(() => OpenContactsAsync(ContactKind.Supplier));
    }
    private async Task OpenContactsAsync(ContactKind kind)
    {
        _contactUi ??= BindContactControls();
        if (_contactKind != kind)
        {
            _contactRows = [];
            _contactUi.Search.EditValue = string.Empty;
            FilterContacts();
        }
        ShowDataPage(_contactUi.Panel, kind == ContactKind.Customer ? "Müşteriler" : "Tedarikçiler");
        _contactKind = kind;
        await EnsureDatabaseReadyAsync();
        await ReloadContactsAsync();
    }
    private ContactControls BindContactControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control => NeedControl<T>(name, missing);
        var panel = Need<PanelControl>("pnlContacts");
        var grid = Need<GridControl>("grdContacts");
        var search = Need<SearchControl>("searchContacts");
        var code = Need<TextEdit>("txtContactCode");
        var name = Need<TextEdit>("txtContactName");
        var phone = Need<TextEdit>("txtContactPhone");
        var email = Need<TextEdit>("txtContactEmail");
        var create = Need<SimpleButton>("btnNewContact");
        var save = Need<SimpleButton>("btnSaveContact");
        var delete = Need<SimpleButton>("btnDeleteContact");
        var refresh = Need<SimpleButton>("btnRefreshContacts");
        if (missing.Count > 0) throw new BusinessRuleException("Kayıt ekranında eksik kontrol:\n" + string.Join("\n", missing));
        if (grid.MainView is not GridView view) throw new BusinessRuleException("grdContacts ana görünümü GridView olmalı.");
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsCustomization.AllowGroup = false;
        code.Properties.MaxLength = 50;
        name.Properties.MaxLength = 150;
        phone.Properties.MaxLength = 30;
        email.Properties.MaxLength = 120;
        create.Click += (_, _) => ClearContactEditor();
        save.Click += async (_, _) => await RunCatalogActionAsync(SaveContactAsync);
        delete.Click += async (_, _) => await RunCatalogActionAsync(DeleteContactAsync);
        refresh.Click += async (_, _) => await RunCatalogActionAsync(() => ReloadContactsAsync());
        search.EditValueChanged += (_, _) => FilterContacts();
        view.FocusedRowObjectChanged += (_, _) =>
        { if (!_bindingContacts && view.IsDataRow(view.FocusedRowHandle) && view.GetFocusedRow() is ContactRow row) FillContact(row); };
        view.RowClick += (_, e) =>
        { if (!_bindingContacts && view.IsDataRow(e.RowHandle) && view.GetRow(e.RowHandle) is ContactRow row) FillContact(row); };
        return new ContactControls(panel, grid, view, search, code, name, phone, email, save, delete);
    }
    private async Task ReloadContactsAsync(Guid? selected = null)
    {
        _contactRows = await RunDatabaseAsync(() => _contactService.ListAsync(_contactKind, _catalogLifetime.Token));
        if (IsDisposed) return;
        FilterContacts();
        if (selected is Guid id && _contactRows.SingleOrDefault(x => x.Id == id) is { } row) FillContact(row);
    }
    private void FilterContacts()
    {
        if (_contactUi is not { } ui) return;
        var text = ui.Search.Text.Trim();
        bool Contains(string value) => value.Contains(text, StringComparison.CurrentCultureIgnoreCase);
        _bindingContacts = true;
        try
        {
            UpdateGrid(ui.Grid, ui.View, _contactRows.Where(x => text.Length == 0 || Contains(x.Code) || Contains(x.Name) || Contains(x.Phone) || Contains(x.Email)).ToList(), () =>
            {
                SetColumn(ui.View, nameof(ContactRow.Version), "Sürüm", false);
                SetColumn(ui.View, nameof(ContactRow.Id), "Kimlik", false);
                SetColumn(ui.View, nameof(ContactRow.Code), "Kod");
                SetColumn(ui.View, nameof(ContactRow.Name), "Ad / Unvan");
                SetColumn(ui.View, nameof(ContactRow.Phone), "Telefon");
                SetColumn(ui.View, nameof(ContactRow.Email), "E-posta");
            });
        }
        finally { _bindingContacts = false; }
        ClearContactEditor();
    }
    private void ClearContactEditor()
    {
        if (_contactUi is not { } ui) return;
        _selectedContactId = null;
        ui.Code.Properties.ReadOnly = false;
        ui.Code.Text = ui.Name.Text = ui.Phone.Text = ui.Email.Text = string.Empty;
        ui.Save.Text = "Kaydet";
        ui.Delete.Enabled = false;
    }
    private void FillContact(ContactRow row)
    {
        var ui = _contactUi!;
        _selectedContactId = row.Id;
        _selectedContactVersion = row.Version;
        ui.Code.Text = row.Code;
        ui.Code.Properties.ReadOnly = true;
        ui.Name.Text = row.Name;
        ui.Phone.Text = row.Phone;
        ui.Email.Text = row.Email;
        ui.Save.Text = "Güncelle";
        ui.Delete.Enabled = true;
    }
    private async Task SaveContactAsync()
    {
        var ui = _contactUi!;
        var input = new ContactInput(ui.Code.Text, ui.Name.Text, ui.Phone.Text, ui.Email.Text);
        var id = _selectedContactId ?? Guid.Empty;
        if (id == Guid.Empty) id = await RunDatabaseAsync(() => _contactService.CreateAsync(_contactKind, input, _catalogLifetime.Token));
        else await RunDatabaseAsync(() => _contactService.UpdateAsync(_contactKind, id, input with { ExpectedVersion = _selectedContactVersion }, _catalogLifetime.Token));
        if (IsDisposed) return;
        ui.Search.EditValue = string.Empty;
        await ReloadContactsAsync(id);
        XtraMessageBox.Show(this, "Kayıt kaydedildi.", "MTK-GOS", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    private async Task DeleteContactAsync()
    {
        if (_selectedContactId is not Guid id) throw new BusinessRuleException("Önce listeden kayıt seçiniz.");
        if (XtraMessageBox.Show(this, "Seçili kayıt silinsin mi?", "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunDatabaseAsync(() => _contactService.DeleteAsync(_contactKind, id, _catalogLifetime.Token));
        await ReloadContactsAsync();
    }
    private sealed record ContactControls(PanelControl Panel, GridControl Grid, GridView View, SearchControl Search,
        TextEdit Code, TextEdit Name, TextEdit Phone, TextEdit Email, SimpleButton Save, SimpleButton Delete);
}
