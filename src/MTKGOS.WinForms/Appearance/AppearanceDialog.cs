using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using System.IO;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;

namespace MTKGOS.WinForms.Appearance;

public sealed class AppearanceDialog : XtraForm
{
    private readonly AppearanceStore _store;
    private readonly TextEdit _name = new();
    private readonly TextEdit _tagline = new();
    private readonly ComboBoxEdit _theme = new();
    private readonly ColorPickEdit _accent = new();
    private readonly PictureEdit _preview = new();
    private readonly LabelControl _message = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private string _logoName;
    private bool _newLogo;
    public AppAppearance? SavedSettings { get; private set; }

    public AppearanceDialog(AppAppearance current, AppearanceStore store)
    {
        _store = store; _logoName = current.LogoFileName;
        Text = "Görünüm ve uygulama kimliği";
        ClientSize = new Size(640, 535);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RowCount = 9 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in new[] { 44, 44, 44, 44, 44, 112, 38, 44, 45 })
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        Controls.Add(layout);
        void Row(int index, string text, Control control)
        {
            var caption = new LabelControl { Text = text, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            layout.Controls.Add(caption, 0, index); control.Dock = DockStyle.Fill;
            control.Margin = new Padding(3, 5, 3, 7); layout.Controls.Add(control, 1, index);
        }
        _name.Properties.MaxLength = 32; _tagline.Properties.MaxLength = 48;
        _theme.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _theme.Properties.Items.AddRange(new object[] { "Açık", "Koyu", "Mavi" });
        Row(0, "Uygulama adı", _name); Row(1, "Alt başlık", _tagline); Row(2, "Tema", _theme); Row(3, "Vurgu rengi", _accent);
        var logoActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var choose = new SimpleButton { Text = "Logo Seç", Width = 125, Height = 30 };
        var remove = new SimpleButton { Text = "Logoyu Kaldır", Width = 125, Height = 30 };
        logoActions.Controls.AddRange([choose, remove]); Row(4, "Logo", logoActions);
        _preview.Properties.SizeMode = PictureSizeMode.Zoom;
        _preview.Properties.ShowMenu = false;
        Row(5, "Önizleme", _preview);
        var hint = new LabelControl { Text = "PNG/JPG, en fazla 5 MB. Ayarlar Kaydet ile uygulanır; logo yerel kopyaya alınır.", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
        hint.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        layout.Controls.Add(hint, 0, 6); layout.SetColumnSpan(hint, 2);
        _message.Dock = DockStyle.Fill; _message.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        layout.Controls.Add(_message, 0, 7); layout.SetColumnSpan(_message, 2);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var cancel = new SimpleButton { Text = "Vazgeç", Width = 105, Height = 32, DialogResult = DialogResult.Cancel };
        var save = new SimpleButton { Text = "Kaydet", Width = 105, Height = 32 };
        var defaults = new SimpleButton { Text = "Varsayılanlar", Width = 115, Height = 32 };
        actions.Controls.AddRange([cancel, save, defaults]);
        layout.Controls.Add(actions, 0, 8); layout.SetColumnSpan(actions, 2);
        CancelButton = cancel; AcceptButton = save;
        Fill(current);
        if (_logoName.Length > 0)
            try { _preview.Image = LogoImages.Load(store.LogoPath(_logoName)); }
            catch (Exception ex) when (ex is IOException or ArgumentException or OutOfMemoryException or UnauthorizedAccessException)
            { _message.Text = "Kayıtlı logo açılamadı. Yeniden seçebilir veya kaldırabilirsiniz."; _logoName = ""; }
        choose.Click += (_, _) => ChooseLogo();
        remove.Click += (_, _) => ClearLogo();
        defaults.Click += (_, _) => { Fill(new AppAppearance()); ClearLogo(); _message.Text = "Varsayılanlar seçildi. Uygulamak için Kaydet'e basınız."; };
        save.Click += (_, _) => Save();
        FormClosed += (_, _) => { var image = _preview.Image; _preview.Image = null; image?.Dispose(); };
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
    }

    private void Fill(AppAppearance settings)
    { _name.Text = settings.ApplicationName; _tagline.Text = settings.Tagline; _theme.SelectedIndex = (int)settings.Theme; _accent.Color = Color.FromArgb(settings.AccentArgb); }

    private void ClearLogo()
    { var old = _preview.Image; _preview.Image = null; old?.Dispose(); _logoName = ""; _newLogo = false; }

    private void ChooseLogo()
    {
        using var dialog = new OpenFileDialog { Title = "Logo seç", Filter = "PNG veya JPG|*.png;*.jpg;*.jpeg", CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var image = LogoImages.Load(dialog.FileName);
            var old = _preview.Image; _preview.Image = image; old?.Dispose();
            _newLogo = true; _message.Text = "Logo seçildi; Kaydet'e basınca uygulamaya kopyalanacak.";
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or OutOfMemoryException or UnauthorizedAccessException)
        { _message.Text = "Logo açılamadı. Geçerli ve erişilebilir bir PNG/JPG dosyası seçiniz (en fazla 5 MB)."; }
    }

    private void Save()
    {
        string? imported = null;
        try
        {
            var settings = new AppAppearance { ApplicationName = _name.Text, Tagline = _tagline.Text,
                Theme = (AppTheme)_theme.SelectedIndex, AccentArgb = Color.FromArgb(255, _accent.Color).ToArgb(), LogoFileName = _logoName }.Validate();
            if (_newLogo && _preview.Image is { } image)
            { imported = _store.AddLogo(LogoImages.EncodePng(image)); settings = settings with { LogoFileName = imported }; }
            _store.Save(settings);
            SavedSettings = settings; DialogResult = DialogResult.OK;
        }
        catch (ArgumentException ex) { _message.Text = ex.Message; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        { _message.Text = "Ayarlar kaydedilemedi. Dosya erişimini kontrol ediniz; önceki ayarlar korundu."; }
        finally
        {
            if (SavedSettings is null && imported is not null)
                try { _store.RemoveUnusedLogo(imported); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
