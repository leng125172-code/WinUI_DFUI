// ============================================================================
// 文件名称 / File Name   : GalleryCommunicationSimulationPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 复用窗口调度器刷新模拟页 / Refresh simulation snapshots on the window dispatcher
//                          2026-12-29 Codex 复用可选桥接中的窗口节流逻辑 / Use the window throttle in the optional bridge
//                          2026-12-29 Codex 按当前会话重新显示温度及重连状态 / Render temperature and recovery for the current session
//                          2026-12-29 Codex 保留紧凑布局的完整数值和单位 / Keep numbers and units together in compact layouts
//                          2026-12-30 Codex 切换语言时同步翻译活动告警 / Localize active simulator alarms on each language change
//                          2026-12-30 Codex 刷新时保留趋势和告警行 / Preserve trend and alarm rows across refreshes
// 功能说明 / Description : 在 Pages 中组织 GalleryCommunicationSimulationPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryCommunicationSimulationPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryCommunicationSimulationPage。
//                          Map view data and interaction results to GalleryCommunicationSimulationPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Gallery.Communication;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GalleryCommunicationSimulationPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GalleryCommunicationSimulationPage in Pages.</para>
/// </summary>
public sealed partial class GalleryCommunicationSimulationPage : Page, IDfuiNavigationAware
{
    private readonly GallerySession _session;
    private readonly CommunicationSupervisor _supervisor;
    private readonly SimulatorCatalog _catalog;
    private readonly IDfuiCommunicationObservabilityBridge _observability;
    private readonly IDfuiTrendStore _trends;
    private readonly IDfuiAlarmService _alarms;
    private readonly DfuiCommunicationSnapshotDispatcher? _snapshots;
    private readonly ObservableCollection<GalleryHistoryRow> _trendRows = [];
    private readonly ObservableCollection<GalleryHistoryRow> _alarmRows = [];
    private string _operationKey = "CommunicationWaitingForReading";
    private bool _compactMetrics;
    private bool _listening;
    private bool _navigatedAway;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    /// <summary>
    /// 载入 GalleryCommunicationSimulationPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for GalleryCommunicationSimulationPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="session">由 Gallery 宿主提供窗口调度器及当前语言。 / Gallery session providing the Host dispatcher and current language.</param>
    /// <param name="supervisor">传给 GalleryCommunicationSimulationPage 的 CommunicationSupervisor 输入。 / CommunicationSupervisor input to GalleryCommunicationSimulationPage.</param>
    /// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。 / Definitions against which referenced identifiers are resolved.</param>
    /// <param name="observability">本次调用的 observability 输入，按 IDfuiCommunicationObservabilityBridge 约定处理。 / IDfuiCommunicationObservabilityBridge input for observability in this operation.</param>
    /// <param name="trends">接收按点位和时间组织的趋势数据。 / Trend store receiving samples indexed by point and time.</param>
    /// <param name="alarms">接收报警状态变化的服务，用报警标识关联同一事件。 / Alarm service that correlates changes by alarm identity.</param>
    public GalleryCommunicationSimulationPage(GallerySession session, CommunicationSupervisor supervisor,
        SimulatorCatalog catalog, IDfuiCommunicationObservabilityBridge observability,
        IDfuiTrendStore trends, IDfuiAlarmService alarms)
    {
        _session = session;
        _supervisor = supervisor;
        _catalog = catalog;
        _observability = observability;
        _trends = trends;
        _alarms = alarms;
        if (session.Dispatcher is { } dispatcher)
            _snapshots = new DfuiCommunicationSnapshotDispatcher(dispatcher);
        InitializeComponent();
        TrendPoints.ItemsSource = _trendRows;
        AlarmEntries.ItemsSource = _alarmRows;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs args) => StartListening();

    private void StartListening()
    {
        // [AI-Note] 快速切页时，旧页面的 Loaded 可能在导航离开之后才执行。
        // [AI-Note] A delayed Loaded event must not revive a page after navigation away.
        if (_listening || _navigatedAway) return;
        _listening = true;
        _operationKey = "CommunicationWaitingForReading";
        TemperatureValue.Text = _session.Get("CommunicationNoSample");
        DisconnectButton.IsEnabled = false;
        _snapshots?.Attach(Refresh);
        _session.LanguageChanged += OnLanguageChanged;
        _timer.Tick += OnTick;
        _timer.Start();
        RenderStaticText();
        RequestSnapshot();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args) => StopListening();

    private void StopListening()
    {
        if (!_listening) return;
        _listening = false;
        _snapshots?.Detach();
        _timer.Stop();
        _timer.Tick -= OnTick;
        _session.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        if (!_listening) return;
        RenderStaticText();
        RequestSnapshot();
    }

    private void OnTick(object? sender, object args) => RequestSnapshot();

    private void RequestSnapshot()
    {
        if (!_listening || _navigatedAway) return;
        // 手动创建的旧会话仍由页面原有的 UI 定时器驱动。 / A standalone session still uses the original UI timer.
        if (_snapshots is not null) _ = _snapshots.RequestAsync();
        else Refresh();
    }

    private void RenderStaticText()
    {
        Heading.Title = _session.Get("CommunicationSimulationTitle");
        Heading.Subtitle = _session.Get("CommunicationSimulationSubtitle");
        SimulationNotice.Title = _session.Get("CommunicationSimulationNoticeTitle");
        SimulationNotice.Message = _session.Get("CommunicationSimulationNoticeMessage");
        SupervisorLabel.Text = _session.Get("CommunicationSupervisorLabel");
        TemperatureLabel.Text = _session.Get("CommunicationTemperatureLabel");
        ReadCountLabel.Text = _session.Get("CommunicationReadCountLabel");
        PipelineHeading.Text = _session.Get("CommunicationPipelineHeading");
        AlarmHeading.Text = _session.Get("CommunicationAlarmHeading");
        BoundaryHeading.Text = _session.Get("CommunicationBoundaryHeading");
        BoundaryText.Text = _session.Get("CommunicationBoundaryText");
        DisconnectButton.Content = _session.Get("CommunicationSimulateDisconnect");
        OperationStatus.Text = _session.Get(_operationKey);
    }

    private void Refresh()
    {
        var supervisor = _supervisor.GetSnapshot();
        var simulation = _catalog.GetSnapshot(GalleryCommunicationSimulation.DeviceId);
        var observation = _observability.GetSnapshot();
        var trend = _trends.ReadRecent(GalleryCommunicationSimulation.TemperatureTrend, TimeSpan.FromMinutes(1));
        var alarm = _alarms.Read();
        var latest = trend.Points.LastOrDefault();
        var reading = _session.Simulation.Read(supervisor, simulation, observation, latest?.Timestamp,
            latest?.Value, DateTimeOffset.UtcNow);

        _operationKey = reading.Message;
        OperationStatus.Text = _session.Get(_operationKey);
        DisconnectButton.IsEnabled = reading.Temperature.HasValue;

        SupervisorValue.Text = _session.Get("CommunicationState" + supervisor.State);
        TemperatureValue.Text = reading.Temperature is { } value
            ? value.ToString("0.0", CultureInfo.CurrentCulture) + " °C"
            : _session.Get("CommunicationNoSample");
        ReadCountValue.Text = simulation.SuccessfulReads.ToString("N0", CultureInfo.CurrentCulture);
        PipelineSummary.Text = string.Format(CultureInfo.CurrentCulture,
            _session.Get("CommunicationPipelineSummary"), observation.SamplesObserved, observation.TrendAccepted,
            observation.TrendGaps, observation.SamplesIgnored);
        GalleryHistoryRow.Update(_trendRows, trend.Points.TakeLast(8).Reverse().Select(point => point.Value is { } number
            ? $"{point.Timestamp.ToLocalTime():HH:mm:ss}  {number:0.0} °C"
            : $"{point.Timestamp.ToLocalTime():HH:mm:ss}  {_session.Get("CommunicationTrendGap")}"));
        var active = alarm.Entries.Where(item => item.IsActive).OrderByDescending(item => item.Sequence).ToArray();
        string summary = string.Format(CultureInfo.CurrentCulture,
            _session.Get("CommunicationAlarmSummary"), active.Length, alarm.Entries.Count, observation.AlarmApplied);
        if (AlarmSummary.Text != summary) AlarmSummary.Text = summary;
        GalleryHistoryRow.Update(_alarmRows, active.Length == 0
            ? [_session.Get("CommunicationNoActiveAlarm")]
            : active.Select(item => FormatAlarm(item.Definition)));
    }

    /// <summary>
    /// 按当前界面语言显示模拟器的告警，原始记录保留登记时的标识和等级。
    /// <para>Render simulator alarms in the current language while retaining the recorded keys and severity.</para>
    /// </summary>
    /// <param name="definition">告警登记信息。 / Registered alarm definition.</param>
    /// <returns>等级和告警说明。 / Severity and alarm message.</returns>
    private string FormatAlarm(DfuiAlarmDefinition definition)
    {
        string severity = definition.Severity switch
        {
            DfuiAlarmSeverity.Warning => _session.Get("CommunicationAlarmWarning"),
            DfuiAlarmSeverity.Error => _session.Get("CommunicationAlarmError"),
            _ => definition.Severity.ToString()
        };
        string title = definition.Key switch
        {
            GalleryCommunicationSimulation.TemperatureUncertain => _session.Get("CommunicationAlarmUncertain"),
            GalleryCommunicationSimulation.TemperatureBad => _session.Get("CommunicationAlarmBad"),
            GalleryCommunicationSimulation.TemperatureStale => _session.Get("CommunicationAlarmStale"),
            GalleryCommunicationSimulation.DeviceOffline => _session.Get("CommunicationAlarmOffline"),
            GalleryCommunicationSimulation.DeviceTimeout => _session.Get("CommunicationAlarmTimeout"),
            _ => definition.Title
        };
        return $"{severity} · {title}";
    }

    private void OnSimulateDisconnect(object sender, RoutedEventArgs args)
    {
        if (!_listening || !DisconnectButton.IsEnabled) return;
        // [AI-Note] 点击前重新核对当前会话。立即撤下旧值，完整快照仍由调度器限频刷新。
        // [AI-Note] Recheck the session on click. Clear the old value immediately and keep full refreshes rate-limited.
        var latest = _trends.ReadRecent(GalleryCommunicationSimulation.TemperatureTrend,
            TimeSpan.FromMinutes(1)).Points.LastOrDefault();
        var reading = _session.Simulation.Read(_supervisor.GetSnapshot(),
            _catalog.GetSnapshot(GalleryCommunicationSimulation.DeviceId), _observability.GetSnapshot(),
            latest?.Timestamp, latest?.Value, DateTimeOffset.UtcNow, requestDisconnect: true);
        DisconnectButton.IsEnabled = false;
        TemperatureValue.Text = _session.Get("CommunicationNoSample");
        _operationKey = reading.Message;
        OperationStatus.Text = _session.Get(_operationKey);
        if (reading.DisconnectRequested) _catalog.Disconnect(GalleryCommunicationSimulation.DeviceId);
        RequestSnapshot();
    }

    private void OnMetricsSizeChanged(object sender, SizeChangedEventArgs args)
    {
        // [AI-Note] 只在跨过断点时换行，避免行高变化再次触发布局。导航栏占用的宽度已扣除。
        // [AI-Note] Reflow only across the breakpoint. New row heights must not cause a layout loop.
        bool compact = args.NewSize.Width < 690;
        if (_compactMetrics == compact) return;
        _compactMetrics = compact;

        MetricsGrid.RowSpacing = compact ? 8 : 0;
        ArrangeReading(SupervisorCard, SupervisorLabel, SupervisorReading, 0, compact);
        ArrangeReading(TemperatureCard, TemperatureLabel, TemperatureReading, 1, compact);
        ArrangeReading(ReadCountCard, ReadCountLabel, ReadCountReading, 2, compact);

        HistoryGrid.RowSpacing = compact ? 18 : 0;
        Grid.SetColumnSpan(TrendPanel, compact ? 2 : 1);
        Grid.SetRow(AlarmPanel, compact ? 1 : 0);
        Grid.SetColumn(AlarmPanel, compact ? 0 : 1);
        Grid.SetColumnSpan(AlarmPanel, compact ? 2 : 1);
    }

    private static void ArrangeReading(Border card, TextBlock label, Viewbox reading, int index, bool compact)
    {
        Grid.SetColumn(card, compact ? 0 : index);
        Grid.SetRow(card, compact ? index : 0);
        Grid.SetColumnSpan(card, compact ? 3 : 1);
        card.Padding = compact ? new Thickness(14, 8, 14, 8) : new Thickness(16);
        Grid.SetColumnSpan(label, compact ? 1 : 2);
        Grid.SetRow(reading, compact ? 0 : 1);
        Grid.SetColumn(reading, compact ? 1 : 0);
        Grid.SetColumnSpan(reading, compact ? 1 : 2);
        reading.HorizontalAlignment = compact ? HorizontalAlignment.Right : HorizontalAlignment.Left;
    }

    private void OnOperationSizeChanged(object sender, SizeChangedEventArgs args)
    {
        // 窄窗按卡片实际宽度换行，不依赖整个窗口的宽度。
        // Stack by available card width, independent of the window and navigation pane.
        bool stack = args.NewSize.Width < 420;
        Grid.SetRow(OperationStatus, stack ? 1 : 0);
        Grid.SetColumn(OperationStatus, stack ? 0 : 1);
        Grid.SetColumnSpan(OperationStatus, stack ? 2 : 1);
    }

    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _navigatedAway = false;
        if (IsLoaded) StartListening();
    }

    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context)
    {
        _navigatedAway = true;
        StopListening();
    }
}
