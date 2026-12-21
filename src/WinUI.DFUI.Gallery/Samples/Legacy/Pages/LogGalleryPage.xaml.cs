// ============================================================================
// 文件名称 / File Name   : LogGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 LogGalleryPage 的日志记录与显示。
//                          Coordinates log capture and display for LogGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LogGalleryPage。
//                          Map view data and interaction results to LogGalleryPage.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using Windows.ApplicationModel.DataTransfer;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 LogGalleryPage 的日志记录与显示。
/// <para>Coordinates log capture and display for LogGalleryPage in Pages.</para>
/// </summary>
public sealed partial class LogGalleryPage : Page, IDfuiNavigationAware
{
    private readonly ILogger<LogGalleryPage> _logger;
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    private int _batch;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public LogGalleryViewModel ViewModel { get; }
    /// <summary>
    /// 将 LogGalleryPage 的 Copy 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Copy through the command bound to LogGalleryPage. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand<DfuiLogEntry> CopyCommand { get; }
    /// <summary>
    /// 载入 LogGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for LogGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 LogGalleryViewModel 值。 / LogGalleryViewModel value used to initialize ViewModel.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public LogGalleryPage(LogGalleryViewModel model, ILogger<LogGalleryPage> logger)
    {
        ViewModel = model; _logger = logger;
        CopyCommand = new RelayCommand<DfuiLogEntry>(Copy, entry => entry is not null);
        InitializeComponent();
        _timer = DispatcherQueue.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(250); _timer.Tick += (_, _) => ViewModel.Refresh();
        Loaded += (_, _) => { ViewModel.Refresh(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
        _logger.LogInformation("LOG-READY 日志查看已注册；后台生产者使用 ILogger。");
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
    /// 为 LogGalleryPage 约定 To State 的调用边界，依据日志记录与显示的当前状态处理。
    /// <para>Defines the to state operation for log capture and display within LogGalleryPage.</para>
    /// </summary>
    /// <param name="hasRows">传给 ToState 的 bool 输入。 / bool input to ToState.</param>
    /// <returns>供调用方继续处理的 IndustrialViewState 结果。 / IndustrialViewState result for the caller of to state.</returns>
    public IndustrialViewState ToState(bool hasRows) => hasRows ? IndustrialViewState.Content : IndustrialViewState.Empty;
    private void OnAlarms(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Alarms);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void Copy(DfuiLogEntry? entry)
    {
        if (entry is null) return;
        try { var data = new DataPackage(); data.SetText(entry.Detail); Clipboard.SetContent(data); Operation.Text = $"已复制日志 {entry.Sequence}。"; }
        catch (Exception error) { Operation.Text = "复制失败：" + error.Message; }
    }
    private async void OnBurst(object sender, RoutedEventArgs args)
    {
        int batch = ++_batch; BurstButton.IsEnabled = false; Operation.Text = "后台写入中…";
        try
        {
            await Task.Run(() => { for(int i=0;i<10000;i++) _logger.Log(i % 3 == 2 ? LogLevel.Error : i % 3 == 1 ? LogLevel.Warning : LogLevel.Information, new EventId(i), i % 128 == 0 ? new InvalidOperationException("模拟设备通信异常\n详情保留换行") : null, "LOG-{Index:D5} 设备周期 {Cycle}", i, i); });
            ViewModel.Refresh(); Operation.Text = $"后台写入完成：10000 条；批次 {batch}。";
        }
        catch (Exception error) { Operation.Text = "写入失败：" + error.Message; }
        finally { BurstButton.IsEnabled = true; }
    }
}
