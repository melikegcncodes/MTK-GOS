using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MTKGOS.Application.Appearance;
using MTKGOS.Infrastructure.Appearance;
using System.IO;

namespace MTKGOS.WinForms.Appearance;

public sealed class AppearanceDialog : XtraForm
{
    public AppAppearance? SavedSettings { get; private set; }

    public AppearanceDialog(AppAppearance current, AppearanceStore store)
    {
        Text = "Tema seçimi"; ClientSize = new Size(420, 175);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        var label = new LabelControl { Text = "Tema", Bounds = new Rectangle(20, 23, 70, 24) };
        var theme = new ComboBoxEdit { Name = "comboTheme", Bounds = new Rectangle(100, 18, 300, 32) };
        theme.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        theme.Properties.Items.AddRange(new object[] { "Açık", "Koyu", "Mavi" }); theme.SelectedIndex = (int)current.Theme;
        var message = new LabelControl { Bounds = new Rectangle(20, 65, 380, 42), AutoSizeMode = LabelAutoSizeMode.None };
        message.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var cancel = new SimpleButton { Text = "Vazgeç", Bounds = new Rectangle(290, 122, 110, 32), DialogResult = DialogResult.Cancel };
        var save = new SimpleButton { Text = "Kaydet", Bounds = new Rectangle(170, 122, 110, 32) };
        Controls.AddRange([label, theme, message, save, cancel]); AcceptButton = save; CancelButton = cancel;
        save.Click += (_, _) =>
        {
            try
            {
                var selected = new AppAppearance { Theme = (AppTheme)theme.SelectedIndex }.Validate();
                store.Save(selected); SavedSettings = selected; DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex) { message.Text = ex.Message; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { message.Text = "Tema kaydedilemedi. Dosya erişimini kontrol ediniz; önceki tercih korundu."; }
        };
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
    }
}
