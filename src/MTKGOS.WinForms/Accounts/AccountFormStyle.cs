using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;

namespace MTKGOS.WinForms.Accounts;

internal static class AccountFormStyle
{
    internal static readonly Color Background = Color.FromArgb(15, 27, 50);
    internal static readonly Color Surface = Color.FromArgb(27, 45, 77);
    internal static readonly Color Foreground = Color.FromArgb(232, 239, 252);
    internal static readonly Color Muted = Color.FromArgb(170, 186, 212);
    internal static readonly Color Accent = Color.FromArgb(39, 121, 245);
    internal static LabelControl Label(string text, float size = 10, bool bold = false) => new()
    {
        Text = text, AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill,
        Appearance = { ForeColor = Foreground, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            Options = { UseFont = true, UseForeColor = true }, TextOptions = { VAlignment = VertAlignment.Center, WordWrap = WordWrap.Wrap } }
    };
    internal static SimpleButton Button(string name, string text, bool primary = false)
    {
        var button = new SimpleButton { Name = name, Text = text, Dock = DockStyle.Fill, Height = 40, Margin = new Padding(4) };
        button.Appearance.BackColor = primary ? Accent : Surface;
        button.Appearance.ForeColor = Foreground;
        button.Appearance.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = button.Appearance.Options.UseFont = true;
        button.ButtonStyle = BorderStyles.Simple;
        return button;
    }
    internal static void Edit(BaseEdit edit)
    {
        edit.Dock = DockStyle.Fill; edit.Margin = new Padding(0, 2, 0, 10);
        edit.Properties.Appearance.BackColor = Surface; edit.Properties.Appearance.ForeColor = Foreground;
        edit.Properties.Appearance.Font = new Font("Segoe UI", 11);
        edit.Properties.Appearance.Options.UseBackColor = edit.Properties.Appearance.Options.UseForeColor = edit.Properties.Appearance.Options.UseFont = true;
        edit.Properties.BorderStyle = BorderStyles.Simple;
        if (edit is TextEdit text && text is not MemoEdit) text.Properties.AutoHeight = false;
    }
    internal static void Grid(GridView view)
    {
        view.PaintStyleName = "Flat";
        view.OptionsBehavior.Editable = false; view.OptionsView.ShowGroupPanel = false;
        view.OptionsCustomization.AllowGroup = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.Appearance.Row.BackColor = Background; view.Appearance.Row.ForeColor = Foreground;
        view.Appearance.EvenRow.BackColor = Surface; view.Appearance.EvenRow.ForeColor = Foreground;
        view.Appearance.HeaderPanel.BackColor = Surface; view.Appearance.HeaderPanel.ForeColor = Foreground;
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        view.Appearance.Row.Font = new Font("Segoe UI", 10);
        view.Appearance.Empty.BackColor = Background;
        foreach (var appearance in new[] { view.Appearance.Row, view.Appearance.EvenRow, view.Appearance.HeaderPanel, view.Appearance.Empty })
        { appearance.Options.UseBackColor = appearance.Options.UseForeColor = true; }
        view.RowHeight = 32; view.ColumnPanelRowHeight = 36;
    }
}
