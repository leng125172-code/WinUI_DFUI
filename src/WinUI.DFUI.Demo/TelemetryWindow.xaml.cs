// ============================================================================
// 文件名称 / File Name   : TelemetryWindow.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 TelemetryWindow 的测量数据与时间序列。
//                          Coordinates telemetry and sample timing for TelemetryWindow in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TelemetryWindow。
//                          Map view data and interaction results to TelemetryWindow.
// 关键约束 / Constraints : 缺失读数保留缺口，不能用零替代。
//                          Preserve missing readings as gaps instead of zeroes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;
using Windows.Graphics;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 TelemetryWindow 的测量数据与时间序列。
/// <para>Coordinates telemetry and sample timing for TelemetryWindow in Demo.</para>
/// </summary>
public sealed partial class TelemetryWindow : Window
{
    private readonly LineTelemetryService _telemetry;
    private readonly IDfuiAuthService _auth;
    private readonly TextBlock _heartbeat;
    private readonly IDfuiMessageScope _messages;

    /// <summary>
    /// 载入 TelemetryWindow 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for TelemetryWindow. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="telemetry">传给 TelemetryWindow 的 LineTelemetryService 输入。 / LineTelemetryService input to TelemetryWindow.</param>
    /// <param name="auth">传给 TelemetryWindow 的 IDfuiAuthService 输入。 / IDfuiAuthService input to TelemetryWindow.</param>
    /// <param name="messages">用于初始化 MessageBus 的 IDfuiMessageBus 值。 / IDfuiMessageBus value used to initialize MessageBus.</param>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    public TelemetryWindow(LineTelemetryService telemetry, IDfuiAuthService auth, IDfuiMessageBus messages, IDfuiTaskService tasks)
    {
        _telemetry = telemetry;
        _auth = auth;
        InitializeComponent();
        Title = TelemetryTitleBar.Title = DemoText.Get("TelemetryWindowTitle");
        TelemetryHeader.Title = DemoText.Get("TelemetryTitle");
        TelemetryHeader.Subtitle = DemoText.Get("TelemetrySubtitle");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TelemetryTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        _heartbeat = Heartbeat;
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
        AppWindow.Resize(new SizeInt32(600, 600));
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(_ => Refresh(), delivery: DfuiMessageDelivery.UiThread);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        Closed += OnClosed;
        Refresh();
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) => Refresh();
    private void OnLockChanged(object? sender, bool locked) => Refresh();

    private void Refresh() => _heartbeat.Text = _auth.HasRole(DfuiRole.Operator)
        ? string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("TelemetryHeartbeat"), _telemetry.HeartbeatCount)
        : DemoText.Get("TelemetryLocked");

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _messages.Dispose();
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
    }
}
