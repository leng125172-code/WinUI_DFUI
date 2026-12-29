// ============================================================================
// 文件名称 / File Name   : CommunicationPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 分开显示操作结果和实时连接状态 / Separate action feedback from live connection status
//                          2026-12-29 Codex 只显示当前会话的有效数据并复用趋势控件 / Display valid session readings and reuse the trend control
//                          2026-12-29 Codex 随在线会话绑定和释放只读参数 / Bind read-only parameters for each online session
//                          2026-12-29 Codex 确认连接审计提交并复核操作员身份 / Confirm the audit commit and recheck operator identity
//                          2026-12-29 Codex 按窗口节拍合并刷新，离页时释放回调 / Coalesce window updates and detach on unload
//                          2026-12-29 Codex 按模拟连接状态显示离页提示与停止结果 / Show navigation guidance and stop status for the active simulator state
//                          2026-12-30 Codex 按界面语言记录操作者请求的动作 / Record the requested operation in the display language
// 功能说明 / Description : 在 Pages 中组织 CommunicationPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for CommunicationPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 CommunicationPage。
//                          Map view data and interaction results to CommunicationPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 CommunicationPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for CommunicationPage in Pages.</para>
/// </summary>
public sealed partial class CommunicationPage : Page, IWorkbenchPage
{
    private readonly DemoCommunicationConnectionService _connection;
    private readonly IDfuiAuditStore _audit;
    private readonly IDfuiAuthService _auth;
    private readonly DispatcherQueueTimer _refresh;
    private CommunicationSessionId? _parameterSession;
    private long _pageRevision;
    private bool _busy;
    private bool _refreshSubscribed;

    internal DfuiCommunicationSnapshotDispatcher? SnapshotDispatcher { get; init; }

    internal bool RefreshTimerIsRunning => _refresh.IsRunning;
#if DFUI_DEMO_ACCEPTANCE
    private TextBlock? _acceptanceLoadSummary;

    internal void ShowAcceptanceLoadSummary(string text)
    {
        if (_acceptanceLoadSummary is null)
        {
            _acceptanceLoadSummary = new TextBlock { TextWrapping = TextWrapping.Wrap };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(_acceptanceLoadSummary, "DemoCommunicationLoadSummary");
            ((StackPanel)CommunicationWrap.Children[0]).Children.Add(_acceptanceLoadSummary);
        }
        _acceptanceLoadSummary.Text = text;
    }
#endif

    /// <summary>
    /// 载入 CommunicationPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for CommunicationPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="connection">传给 CommunicationPage 的 DemoCommunicationConnectionService 输入。 / DemoCommunicationConnectionService input to CommunicationPage.</param>
    /// <param name="audit">传给 CommunicationPage 的 IDfuiAuditStore 输入。 / IDfuiAuditStore input to CommunicationPage.</param>
    /// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
    public CommunicationPage(DemoCommunicationConnectionService connection, IDfuiAuditStore audit, IDfuiAuthService auth)
    {
        _connection = connection;
        _audit = audit;
        _auth = auth;
        InitializeComponent();
        ApplyLocalizedText();
        _refresh = DispatcherQueue.CreateTimer();
        _refresh.Interval = TimeSpan.FromMilliseconds(250);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Refresh();
    }

    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => CommunicationWrap.Padding = IWorkbenchPage.PaddingFor(width);

    private void ApplyLocalizedText()
    {
        CommunicationHeader.Title = DemoText.Get("CommunicationTitle");
        CommunicationHeader.Subtitle = DemoText.Get("CommunicationSubtitle");
        ProfileLabel.Text = DemoText.Get("CommunicationProfile");
        BoundaryNotice.Text = DemoText.Get("CommunicationBoundary");
        ConnectButton.Content = DemoText.Get("CommunicationConnect");
        DisconnectButton.Content = DemoText.Get("CommunicationDisconnect");
        ReconnectButton.Content = DemoText.Get("CommunicationReconnect");
        TemperatureMetric.Title = DemoText.Get("CommunicationTemperature");
        CycleMetric.Title = DemoText.Get("CommunicationCycle");
        CycleMetric.Unit = DemoText.Get("CommunicationCyclesUnit");
        SampleMetric.Unit = DemoText.Get("CommunicationSamplesUnit");
        SampleMetric.Title = DemoText.Get("CommunicationSamples");
        SupervisorCaption.Text = DemoText.Get("CommunicationServiceCaption");
        DeviceCaption.Text = DemoText.Get("CommunicationDeviceCaption");
        ObservationCaption.Text = DemoText.Get("CommunicationObservationCaption");
        LifetimeNotice.Text = DemoText.Get("CommunicationLifetime");
        ParametersTitle.Text = DemoText.Get("CommunicationParameters");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Parameters, ParametersTitle.Text);
        TemperatureTrendTitle.Text = DemoText.Get("CommunicationTemperatureTrend");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(TemperatureTrend, TemperatureTrendTitle.Text);
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (!_refreshSubscribed)
        {
            SnapshotDispatcher?.Attach(Refresh);
            _refresh.Tick += OnRefresh;
            _refreshSubscribed = true;
        }
        _refresh.Start();
        RequestSnapshot();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _pageRevision++;
        _refresh.Stop();
        SnapshotDispatcher?.Detach();
        BindParameters(null);
        TemperatureTrend.Snapshot = null;
        if (_refreshSubscribed)
        {
            _refresh.Tick -= OnRefresh;
            _refreshSubscribed = false;
        }
    }

    private void OnRefresh(DispatcherQueueTimer sender, object args) => RequestSnapshot();

    private void RequestSnapshot()
    {
        if (!_refreshSubscribed) return;
        // [AI-Note] 宿主管理的页面走共享调度器。直接构造页面时仍可在原窗口定时器内刷新。
        // Hosted pages use the shared dispatcher. Manually constructed pages retain their original window timer.
        if (SnapshotDispatcher is { } dispatcher) _ = dispatcher.RequestAsync();
        else Refresh();
    }

    private async void OnConnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Connect", DemoText.Get("CommunicationConnectRequest"),
            token => _connection.ConnectAsync(token));

    private async void OnDisconnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Disconnect", DemoText.Get("CommunicationDisconnectRequest"),
            token => _connection.DisconnectAsync(token));

    private async void OnReconnect(object sender, RoutedEventArgs args) =>
        await RunAsync("Communication.Reconnect", DemoText.Get("CommunicationReconnectRequest"),
            token => _connection.ReconnectAsync(token));

    private async Task RunAsync(string action, string detail, Func<CancellationToken, Task> operation)
    {
        if (_busy || !_refreshSubscribed) return;
        long pageRevision = _pageRevision;
        _busy = true;
        ConnectButton.IsEnabled = DisconnectButton.IsEnabled = ReconnectButton.IsEnabled = false;
        LifetimeNotice.Visibility = Visibility.Collapsed;
        // 保留上次操作结果直到下一次手动操作，采集刷新只更新实时状态。
        // Keep the outcome until the next manual action. Sampling only updates live status.
        OperationStatus.Visibility = Visibility.Collapsed;
        OperationStatus.Text = string.Empty;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            var actor = _auth.CurrentSession;
            if (actor is null || !_refreshSubscribed || !_auth.HasRole(DfuiRole.Operator))
            {
                OperationStatus.Text = DemoText.Get("CommunicationPermissionChanged");
                return;
            }
            if (_audit is not IDfuiSqliteStore writer)
            {
                OperationStatus.Text = DemoText.Get("CommunicationAuditUnavailable");
                return;
            }

            var revisions = _auth as IDfuiSessionRevision;
            long? revision = revisions?.Revision;
            string operationId = Guid.NewGuid().ToString("N");

            // [AI-Note] 申请和结果都记在发起人名下，等待期间换班不能把操作算到新账号上。
            // [AI-Note] Keep the requesting operator on both records even if the signed-in user changes.
            bool RecordAudit(string eventName, string note)
            {
                try
                {
                    return _audit.EnqueueAudit(actor.Account, actor.Role.ToString(), eventName, "OptionalCommunication",
                        $"id={operationId} device={DemoCommunicationConnectionService.DeviceId} {note}");
                }
                catch (Exception)
                {
                    return false;
                }
            }

            if (!RecordAudit(action, detail))
            {
                OperationStatus.Text = DemoText.Get("CommunicationAuditUnavailable");
                return;
            }
            var result = await DemoConnectionAudit.ExecuteAsync(writer.FlushAsync,
                () => _refreshSubscribed && _pageRevision == pageRevision &&
                    ReferenceEquals(actor, _auth.CurrentSession) && _auth.HasRole(DfuiRole.Operator) &&
                    revisions?.Revision == revision,
                operation, phase => RecordAudit(action + "." + phase, "result=" + phase), timeout.Token);
            if (!_refreshSubscribed || pageRevision != _pageRevision) return;
            string feedback = result.Phase switch
            {
                "Completed" => string.Empty,
                "TimedOut" => DemoText.Get("CommunicationTimedOut"),
                "Denied" => DemoText.Get("CommunicationPermissionChanged"),
                "AuditUnavailable" => DemoText.Get("CommunicationAuditUnavailable"),
                _ => DemoText.Get("CommunicationFailed")
            };
            if (!result.Recorded && result.Phase != "AuditUnavailable")
                feedback = (feedback + " " + DemoText.Get("CommunicationOutcomeUnrecorded")).TrimStart();
            OperationStatus.Text = feedback;
        }
        catch (Exception)
        {
            if (_refreshSubscribed && pageRevision == _pageRevision)
                OperationStatus.Text = DemoText.Get("CommunicationFailed");
        }
        finally
        {
            _busy = false;
            if (_refreshSubscribed && pageRevision == _pageRevision)
            {
                OperationStatus.Visibility = string.IsNullOrEmpty(OperationStatus.Text)
                    ? Visibility.Collapsed : Visibility.Visible;
                RequestSnapshot();
            }
        }
    }

    private static IndustrialStatus ReadingStatus(bool online, bool valid) =>
        !online ? IndustrialStatus.Neutral : valid ? IndustrialStatus.Ready : IndustrialStatus.Attention;

    private void BindParameters(CommunicationSessionId? session)
    {
        if (_parameterSession == session) return;
        _parameterSession = null;
        if (Parameters.Session is { } previous)
        {
            // [AI-Note] 先撤销本页对结果的接收，再解除控件绑定，后台采集由宿主管理。
            // [AI-Note] Cancel this editor's pending read before detaching. Host polling continues off-page.
            previous.SetActive(false);
            Parameters.Session = null;
            previous.Dispose();
        }
        Parameters.Visibility = Visibility.Collapsed;
        if (session is null) return;
        var adapter = new DemoSimulatorParameters(_connection, session,
            DemoText.Get("CommunicationPointCount"), DemoText.Get("CommunicationParametersReadOnly"));
        Parameters.Session = new DfuiParameterEditSession(adapter, session.DeviceId,
            static () => false, () => _auth.CurrentSession?.Account ?? string.Empty);
        _parameterSession = session;
        Parameters.Visibility = Visibility.Visible;
    }

    private void Refresh()
    {
        if (!_refreshSubscribed) return;
        var snapshot = _connection.Snapshot;
        bool transitioning = _busy || snapshot.Transitioning;
        bool available = !transitioning && !snapshot.CleanupFailed && _auth.HasRole(DfuiRole.Operator);
        BindParameters(available ? snapshot.OnlineSession : null);
        ConnectButton.IsEnabled = available && !snapshot.HostActive;
        DisconnectButton.IsEnabled = available && snapshot.HostActive;
        ReconnectButton.IsEnabled = available && snapshot.HostActive;

        LifetimeNotice.Visibility = !_busy && snapshot.ShowPollingNotice ? Visibility.Visible : Visibility.Collapsed;
        ConnectionBadge.Label = DemoText.Get(snapshot.CleanupFailed ? "CommunicationStopUnknown" :
            transitioning ? "CommunicationProcessing" : snapshot.Connected ? "CommunicationConnected" : "CommunicationDisconnected");
        ConnectionBadge.Status = snapshot.CleanupFailed || transitioning ? IndustrialStatus.Attention :
            snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        TemperatureMetric.Value = snapshot.Temperature?.ToString("F1", CultureInfo.CurrentCulture) ?? "—";
        CycleMetric.Value = snapshot.CycleCount?.ToString(CultureInfo.CurrentCulture) ?? "—";
        SampleMetric.Value = snapshot.SamplesObserved.ToString(CultureInfo.CurrentCulture);
        TemperatureMetric.Status = ReadingStatus(snapshot.Connected, snapshot.Temperature.HasValue);
        CycleMetric.Status = ReadingStatus(snapshot.Connected, snapshot.CycleCount.HasValue);
        SampleMetric.Status = snapshot.Connected ? IndustrialStatus.Ready : IndustrialStatus.Neutral;
        if (!ReferenceEquals(TemperatureTrend.Snapshot, snapshot.Trend))
        {
            TemperatureTrend.Snapshot = snapshot.Trend;
            TemperatureTrend.State = snapshot.TrendPoints > 0 ? IndustrialViewState.Content : IndustrialViewState.Empty;
        }
        TemperatureTrend.Visibility = snapshot.TrendPoints > 0 ? Visibility.Visible : Visibility.Collapsed;
        SupervisorStateText.Text = $"{DemoText.GetOrFallback("CommunicationState" + snapshot.SupervisorState.Replace(" ", ""), snapshot.SupervisorState)} · {DemoText.Get("CommunicationGeneration")} {snapshot.Generation}";
        DeviceStateText.Text = DemoText.GetOrFallback("CommunicationState" + snapshot.DeviceState.Replace(" ", ""), snapshot.DeviceState);
        ObservabilityText.Text = string.Format(CultureInfo.CurrentCulture,
            DemoText.Get("CommunicationObservability"), snapshot.TrendPoints, snapshot.ActiveAlarms, snapshot.SamplesObserved);
        LiveConnectionStatus.Text = DemoText.GetOrFallback(snapshot.Status, snapshot.Status);
    }
}
