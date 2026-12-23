using DevExpress.XtraEditors;
using MTKGOS.Application.Accounts;
using MTKGOS.Domain.Exceptions;

namespace MTKGOS.WinForms.Accounts;

internal enum LoginMode { SignIn, Register, FirstAdministrator }

internal sealed class LoginForm : AccountWindowForm
{
    private readonly IAccountService _accounts;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextEdit _userName = new() { Name = "txtLoginUserName" };
    private readonly TextEdit _displayName = new() { Name = "txtLoginDisplayName" };
    private readonly TextEdit _password = new() { Name = "txtLoginPassword" };
    private readonly TextEdit _repeat = new() { Name = "txtLoginRepeatPassword" };
    private readonly LabelControl _heading = AccountFormStyle.Label("Giriş Yap", 22, true);
    private readonly LabelControl _description = AccountFormStyle.Label("Hesabınızla giriş yapınız.");
    private readonly LabelControl _status = AccountFormStyle.Label("");
    private readonly SimpleButton _submit = AccountFormStyle.Button("btnLoginSubmit", "Giriş Yap", true);
    private readonly SimpleButton _switch = AccountFormStyle.Button("btnLoginSwitch", "Hesabın yok mu? Kayıt Ol");
    private readonly TableLayoutPanel _fields = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Margin = Padding.Empty };
    private bool _busy;
    internal LoginMode Mode { get; private set; }
    internal event Action<UserSession>? Authenticated;

    internal LoginForm(IAccountService accounts)
    {
        DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        _accounts = accounts;
        Name = "LoginForm"; Text = "MTK-GOS · Kullanıcı Girişi";
        StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(900, 630);
        MinimumSize = new Size(840, 620); BackColor = AccountFormStyle.Background;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(24), BackColor = AccountFormStyle.Background };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        var brand = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, Padding = new Padding(10, 80, 28, 80), BackColor = AccountFormStyle.Surface };
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 80)); brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 80)); brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brand.Controls.Add(AccountFormStyle.Label("MTK-GOS", 26, true), 0, 0);
        brand.Controls.Add(AccountFormStyle.Label("Araç Yedek Parça\nYönetim Sistemi", 15), 0, 1);
        brand.Controls.Add(AccountFormStyle.Label("Ürünleri keşfedin, sepetinize ekleyin ve satın alın.\n\nAdmin hesabınızla tüm yönetim ekranlarına ulaşabilirsiniz.", 11), 0, 2);
        var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(32, 10, 10, 6) };
        foreach (var height in new[] { 62, 68, 278, 48, 60, 48 }) card.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        card.Controls.Add(_heading, 0, 0); card.Controls.Add(_description, 0, 1);
        AddField("Ad Soyad", _displayName, 0); AddField("Kullanıcı Adı", _userName, 2);
        AddField("Şifre", _password, 4); AddField("Şifre Tekrar", _repeat, 6);
        _userName.Properties.MaxLength = 40; _displayName.Properties.MaxLength = 100;
        _password.Properties.MaxLength = _repeat.Properties.MaxLength = 128;
        _password.Properties.UseSystemPasswordChar = _repeat.Properties.UseSystemPasswordChar = true;
        _password.TabIndex = 2; _repeat.TabIndex = 3; _displayName.TabIndex = 0; _userName.TabIndex = 1;
        _status.Name = "lblLoginStatus"; _status.Appearance.ForeColor = Color.FromArgb(255, 178, 166);
        card.Controls.Add(_fields, 0, 2); card.Controls.Add(_submit, 0, 3); card.Controls.Add(_status, 0, 4); card.Controls.Add(_switch, 0, 5);
        layout.Controls.Add(brand, 0, 0); layout.Controls.Add(card, 1, 0); Controls.Add(layout);
        AcceptButton = _submit;
        _submit.Click += async (_, _) => await SubmitAsync();
        _switch.Click += (_, _) => SetMode(Mode == LoginMode.SignIn ? LoginMode.Register : LoginMode.SignIn);
        Shown += async (_, _) => await InitializeAsync();
        FormClosed += (_, _) => _lifetime.Cancel();
        SetMode(LoginMode.SignIn); SetBusy(true);
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
    }
    private void AddField(string caption, TextEdit edit, int row)
    {
        _fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        _fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        AccountFormStyle.Edit(edit);
        _fields.Controls.Add(AccountFormStyle.Label(caption), 0, row); _fields.Controls.Add(edit, 0, row + 1);
    }
    internal void SetMode(LoginMode mode)
    {
        Mode = mode;
        var creating = mode != LoginMode.SignIn;
        _heading.Text = mode == LoginMode.FirstAdministrator ? "İlk Admin Hesabı" : creating ? "Hesap Oluştur" : "Giriş Yap";
        _description.Text = mode == LoginMode.FirstAdministrator ? "İlk kullanım için kendi admin hesabınızı oluşturunuz. Şifre en az 8 karakter olmalıdır."
            : creating ? "Kullanıcı hesabınızla ürünleri listeleyebilir ve satın alabilirsiniz. Şifre en az 8 karakter olmalıdır."
            : "Kullanıcı adınızı ve şifrenizi giriniz. Yetkileriniz hesabınıza göre belirlenir.";
        _submit.Text = mode == LoginMode.FirstAdministrator ? "Admin Hesabını Oluştur" : creating ? "Hesap Oluştur" : "Giriş Yap";
        _switch.Text = creating ? "Zaten hesabım var · Giriş Yap" : "Hesabın yok mu? Kayıt Ol";
        _switch.Visible = mode != LoginMode.FirstAdministrator;
        foreach (var row in new[] { 0, 1, 6, 7 })
        {
            _fields.RowStyles[row].Height = creating ? _fields.RowStyles[row % 2 == 0 ? 2 : 3].Height : 0;
            if (_fields.GetControlFromPosition(0, row) is { } control) control.Visible = creating;
        }
        _password.Text = _repeat.Text = ""; _status.Text = "";
    }
    private void SetBusy(bool busy)
    {
        _busy = busy; _fields.Enabled = _submit.Enabled = _switch.Enabled = !busy;
        UseWaitCursor = busy;
    }
    private async Task InitializeAsync()
    {
        try
        {
            _status.Text = "Veriler hazırlanıyor…";
            var needsAdmin = await Task.Run(async () =>
            { await _accounts.InitializeAsync(_lifetime.Token); return await _accounts.NeedsAdministratorAsync(_lifetime.Token); });
            if (!IsDisposed) SetMode(needsAdmin ? LoginMode.FirstAdministrator : LoginMode.SignIn);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception) { if (!IsDisposed) _status.Text = "Veritabanı açılamadı. Dosya erişimini kontrol edip uygulamayı yeniden açınız."; }
        finally { if (!IsDisposed) SetBusy(false); }
    }
    private async Task SubmitAsync()
    {
        if (_busy) return;
        var mode = Mode;
        var userName = _userName.Text; var displayName = _displayName.Text; var password = _password.Text;
        if (mode != LoginMode.SignIn && password != _repeat.Text) { _status.Text = "Şifreler eşleşmiyor."; return; }
        SetBusy(true); _status.Text = "İşleminiz yapılıyor…";
        try
        {
            var session = await Task.Run(() => mode switch
            {
                LoginMode.FirstAdministrator => _accounts.CreateAdministratorAsync(new NewAccount(userName, displayName, password), _lifetime.Token),
                LoginMode.Register => _accounts.RegisterAsync(new NewAccount(userName, displayName, password), _lifetime.Token),
                _ => _accounts.SignInAsync(userName, password, _lifetime.Token)
            });
            if (IsDisposed) { _accounts.SignOut(session); return; }
            _password.Text = _repeat.Text = "";
            Authenticated?.Invoke(session);
        }
        catch (BusinessRuleException ex)
        { if (!IsDisposed) { _status.Text = ex.Message; _password.Text = _repeat.Text = ""; _password.Focus(); } }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception) { if (!IsDisposed) _status.Text = "İşlem tamamlanamadı. Dosya erişimini kontrol edip tekrar deneyiniz."; }
        finally { if (!IsDisposed) SetBusy(false); }
    }
}
