// ============================================================================
// 文件名称 / File Name   : AlarmGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 AlarmGalleryPage 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for AlarmGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 AlarmGalleryPage。
//                          Map view data and interaction results to AlarmGalleryPage.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Alarms;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 AlarmGalleryPage 的报警列表和确认状态。
/// <para>Coordinates alarm display and acknowledgement for AlarmGalleryPage in Pages.</para>
/// </summary>
public sealed partial class AlarmGalleryPage : Page, IDfuiNavigationAware
{
    private readonly IDfuiAlarmService _alarms;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<AlarmGalleryPage> _logger;
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    private long _sourceRevision;
    private int _batch;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public AlarmGalleryViewModel ViewModel { get; }
    /// <summary>
    /// 针对当前报警发起确认，不等同于清除故障。
    /// <para>Acknowledges the current alarm without clearing the underlying fault.</para>
    /// </summary>
    public IRelayCommand<DfuiAlarmOccurrence> AcknowledgeCommand { get; }
    /// <summary>
    /// 载入 AlarmGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for AlarmGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 AlarmGalleryViewModel 值。 / AlarmGalleryViewModel value used to initialize ViewModel.</param>
    /// <param name="alarms">传给 AlarmGalleryPage 的 IDfuiAlarmService 输入。 / IDfuiAlarmService input to AlarmGalleryPage.</param>
    /// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public AlarmGalleryPage(AlarmGalleryViewModel model, IDfuiAlarmService alarms, IDfuiAuthService auth, ILogger<AlarmGalleryPage> logger)
    {
        ViewModel = model; _alarms = alarms; _auth = auth; _logger = logger;
        AcknowledgeCommand = new RelayCommand<DfuiAlarmOccurrence>(Acknowledge, CanAcknowledge);
        InitializeComponent();
        _timer = DispatcherQueue.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(250); _timer.Tick += (_, _) => { ViewModel.Refresh(); AcknowledgeCommand.NotifyCanExecuteChanged(); };
        Loaded += (_, _) => { ViewModel.Refresh(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; _timer.Stop(); }
    /// <summary>
    /// 为 AlarmGalleryPage 约定 To State 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Defines the to state operation for alarm display and acknowledgement within AlarmGalleryPage.</para>
    /// </summary>
    /// <param name="hasRows">传给 ToState 的 bool 输入。 / bool input to ToState.</param>
    /// <returns>供调用方继续处理的 IndustrialViewState 结果。 / IndustrialViewState result for the caller of to state.</returns>
    public IndustrialViewState ToState(bool hasRows) => hasRows ? IndustrialViewState.Content : IndustrialViewState.Empty;
    private void OnTrends(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Trends);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private bool CanAcknowledge(DfuiAlarmOccurrence? entry) => entry is { IsAcknowledged: false } && _auth.IsAuthenticated && !_auth.IsLocked && _auth.CurrentSession is not null;
    private void Acknowledge(DfuiAlarmOccurrence? entry)
    {
        var session = _auth.CurrentSession;
        if (session is null || !CanAcknowledge(entry)) return;
        string actor = session.Account;
        var result = ViewModel.Acknowledge(entry!, actor);
        Operation.Text = result == DfuiAlarmAcknowledgeStatus.Acknowledged ? "已确认所选发生记录；设备状态保持原值。" : "确认结果：" + result;
        _logger.LogInformation("Operator {Account} acknowledged alarm occurrence {OccurrenceId}: {Result}", actor, entry!.Id, result);
        AcknowledgeCommand.NotifyCanExecuteChanged();
    }
    private DfuiAlarmUpdateStatus Set(string key, bool active) => _alarms.SetActive(key, active, Interlocked.Increment(ref _sourceRevision));
    private void OnRaise(object sender, RoutedEventArgs args) { var result = Set("ALM-0000", true); ViewModel.Refresh(); Operation.Text = "触发样例：" + result; }
    private void OnRecover(object sender, RoutedEventArgs args) { var result = Set("ALM-0000", false); ViewModel.Refresh(); Operation.Text = "恢复样例：" + result; }
    private void OnRecoverAll(object sender, RoutedEventArgs args) { for(int i=0;i<128;i++) Set($"ALM-{i:0000}", false); ViewModel.Refresh(); Operation.Text = "所有样例点位已恢复；未确认记录仍保留。"; }
    private async void OnFill(object sender, RoutedEventArgs args)
    {
        int batch = ++_batch; FillButton.IsEnabled = false; Operation.Text = "后台触发中…";
        try { await Task.Run(() => { for(int i=0;i<128;i++) Set($"ALM-{i:0000}", true); }); ViewModel.Refresh(); Operation.Text = $"后台触发完成：128 点；批次 {batch}。"; }
        catch (Exception error) { Operation.Text = "后台触发失败：" + error.Message; }
        finally { FillButton.IsEnabled = true; }
    }
}
