using System.Net.Http;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MTKGOS.Application.AI;
using MTKGOS.Domain.Exceptions;
using MTKGOS.Infrastructure.AI;

namespace MTKGOS.WinForms;

public partial class MainForm
{
    private static readonly HttpClient AdvisorHttp = new(new HttpClientHandler { AllowAutoRedirect = false })
    { Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = 128 * 1024 };
    private AiControls? _aiUi;
    private StockAdviceSnapshot? _aiSnapshot;
    private TextEdit? _aiQuestion;
    private CancellationTokenSource? _aiRequest;

    private void InitializeAi()
    {
        var page = FindControl<PanelControl>("pnlAiAssistant");
        if (page is not null) page.Visible = false;
        var button = FindControl<SimpleButton>("btnAiAssistant");
        if (button is not null) button.Click += async (_, _) => await RunNavigationAsync(OpenAiAsync);
    }

    private async Task OpenAiAsync()
    {
        _aiUi ??= BindAiControls();
        if (_aiRequest is not null) return;
        ShowDataPage(_aiUi.Panel, "Yapay Zekâ Stok Asistanı");
        await EnsureDatabaseReadyAsync();
        await RefreshAiSnapshotAsync();
    }

    private AiControls BindAiControls()
    {
        var missing = new List<string>();
        T Need<T>(string name) where T : Control => NeedControl<T>(name, missing);
        var panel = Need<PanelControl>("pnlAiAssistant");
        var grid = Need<GridControl>("grdAiStock");
        var result = Need<MemoEdit>("memoAiResult");
        var dataTime = Need<LabelControl>("lblAiDataTime");
        var status = Need<LabelControl>("lblAiStatus");
        var refresh = Need<SimpleButton>("btnRefreshAiData");
        var ask = Need<SimpleButton>("btnAskAi");
        var cancel = Need<SimpleButton>("btnCancelAi");
        if (missing.Count > 0)
            throw new BusinessRuleException("AI ekranında eksik veya adı farklı kontrol:\n\n" + string.Join("\n", missing));
        if (grid.MainView is not GridView view)
            throw new BusinessRuleException("grdAiStock ana görünümü GridView olmalıdır.");
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        result.Properties.ReadOnly = true;
        cancel.Enabled = false;
        var toolbar = Need<PanelControl>("pnlAiToolbar");
        var scale = DeviceDpi / 96f;
        toolbar.Height += (int)(48 * scale);
        _aiQuestion = new TextEdit { Name = "txtAiQuestion", Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            Bounds = new Rectangle((int)(16 * scale), toolbar.Height - (int)(44 * scale), toolbar.Width - (int)(32 * scale), (int)(32 * scale)) };
        _aiQuestion.Properties.MaxLength = 400;
        _aiQuestion.Properties.NullValuePrompt = "Kritik stoklar hakkında sorunuzu yazınız (isteğe bağlı)…";
        toolbar.Controls.Add(_aiQuestion);
        var arrangingQuestion = false;
        void LayoutQuestion()
        {
            if (arrangingQuestion || _aiQuestion is null) return;
            arrangingQuestion = true;
            try
            {
                var gap = Math.Max(8, (int)(8 * DeviceDpi / 96f));
                var top = toolbar.Controls.Cast<Control>().Where(x => !ReferenceEquals(x, _aiQuestion)).Max(x => x.Bottom) + gap;
                var height = Math.Max(_aiQuestion.Font.Height + 12, (int)(32 * DeviceDpi / 96f));
                toolbar.Height = top + height + gap;
                _aiQuestion.Bounds = new Rectangle(gap, top, Math.Max(1, toolbar.ClientSize.Width - 2 * gap), height);
            }
            finally { arrangingQuestion = false; }
        }
        toolbar.Layout += (_, _) => LayoutQuestion();
        ApplyTheme(_appearance); LayoutQuestion();
        refresh.Click += async (_, _) =>
        {
            if (_aiRequest is null) await RunCatalogActionAsync(RefreshAiSnapshotAsync);
        };
        ask.Click += async (_, _) => await AskAiAsync();
        cancel.Click += (_, _) => _aiRequest?.Cancel();
        return new AiControls(panel, grid, view, result, dataTime, status, refresh, ask, cancel);
    }

    private async Task RefreshAiSnapshotAsync()
    {
        var parts = await RunDatabaseAsync(() => _catalog.ListPartsAsync(_catalogLifetime.Token));
        if (IsDisposed) return;
        var ui = _aiUi!;
        _aiSnapshot = StockAdviceSnapshot.Capture(parts, _aiQuestion?.Text ?? "");
        UpdateGrid(ui.Grid, ui.View, _aiSnapshot.Items.ToList(), () =>
        {
            SetColumn(ui.View, nameof(AdvisorStockRow.Code), "Parça Kodu");
            SetColumn(ui.View, nameof(AdvisorStockRow.Name), "Parça Adı");
            SetColumn(ui.View, nameof(AdvisorStockRow.Stock), "Stok");
            SetColumn(ui.View, nameof(AdvisorStockRow.CriticalLevel), "Kritik Eşik");
            SetColumn(ui.View, nameof(AdvisorStockRow.GapToThreshold), "Eşiğe Fark");
        });
        ui.DataTime.Text = $"Veri: {_aiSnapshot.CapturedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}\n" +
            $"Toplam {parts.Count} parça; {_aiSnapshot.CriticalParts} kritik; tabloda {_aiSnapshot.Items.Count} kayıt.";
        ui.Result.Text = "";
        ui.Status.Text = _aiSnapshot.Items.Count == 0 ? "Kritik stokta parça yok; API isteği gönderilmedi." : "Veriler hazır. Öneri Al ile canlı analiz başlatılır.";
        ui.Ask.Enabled = _aiSnapshot.Items.Count > 0;
    }

    private async Task AskAiAsync()
    {
        if (_aiUi is not { } ui || _aiRequest is not null || _catalogBusy || IsDisposed) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(_catalogLifetime.Token);
        if (_aiQuestion is not null) _aiQuestion.Enabled = false;
        _aiRequest = request; // İkinci tıklama yeni ve ücretli bir istek başlatmaz.
        ui.Ask.Enabled = false;
        ui.Refresh.Enabled = false;
        ui.Cancel.Enabled = true;
        ui.Result.Text = "";
        try
        {
            await RunDatabaseAsync(() => _adminServices.RequireAdministratorAsync(_catalogLifetime.Token));
            // Kullanıcı önce başka sayfada stok değiştirmiş olabilir; her istek yeni veri okur.
            await RefreshAiSnapshotAsync();
            if (IsDisposed) return;
            ui.Ask.Enabled = false;
            request.Token.ThrowIfCancellationRequested();
            if (_aiSnapshot!.Items.Count == 0) return;
            ui.Status.Text = "Canlı AI yanıtı bekleniyor…";
            IStockAdvisor advisor = new OpenAiStockAdvisor(AdvisorHttp, OpenAiAdvisorOptions.FromEnvironment());
            var advice = await advisor.AdviseAsync(_aiSnapshot, request.Token);
            request.Token.ThrowIfCancellationRequested();
            if (IsDisposed) return;
            ui.Result.Text = AdviceTextFormatter.ToPlainText(advice.Text);
            ui.Status.Text = $"Canlı yanıt • {advice.Model} • {advice.CompletedAtUtc.ToLocalTime():HH:mm:ss}";
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed) { ui.Result.Text = ""; ui.Status.Text = "İstek iptal edildi; yeni AI yanıtı gösterilmedi."; }
        }
        catch (StockAdvisorException ex)
        {
            if (!IsDisposed) { ui.Result.Text = ""; ui.Status.Text = ex.Message; }
        }
        catch (Exception)
        {
            if (!IsDisposed) { ui.Result.Text = ""; ui.Status.Text = "AI işlemi tamamlanamadı. Verileri yenileyip tekrar deneyiniz."; }
        }
        finally
        {
            _aiRequest = null;
            if (!IsDisposed)
            {
                if (_aiQuestion is not null) _aiQuestion.Enabled = true;
                ui.Cancel.Enabled = false;
                ui.Refresh.Enabled = true;
                ui.Ask.Enabled = _aiSnapshot?.Items.Count > 0;
            }
        }
    }

    private void CancelAiIfLeaving(PanelControl? page)
    {
        if (_aiUi is { } ui && !ReferenceEquals(page, ui.Panel)) _aiRequest?.Cancel();
    }

    private sealed record AiControls(PanelControl Panel, GridControl Grid, GridView View, MemoEdit Result,
        LabelControl DataTime, LabelControl Status, SimpleButton Refresh, SimpleButton Ask, SimpleButton Cancel);
}
