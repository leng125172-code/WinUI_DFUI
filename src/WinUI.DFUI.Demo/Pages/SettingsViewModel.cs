// ============================================================================
// 文件名称 / File Name   : SettingsViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchViewModels.cs 拆分 / Extracted from WorkbenchViewModels.cs
// 功能说明 / Description : 为 WorkbenchViewModels 提供 Activate, OnSessionChanged, OnHeartbeatUpdated 操作，调用范围由 SettingsViewModel 限定。
//                          Provides Activate, OnSessionChanged, OnHeartbeatUpdated operations for WorkbenchViewModels through SettingsViewModel.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkbenchViewModels。
//                          Map view data and interaction results to WorkbenchViewModels.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 WorkbenchViewModels 中隔离 SettingsViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for SettingsViewModel within WorkbenchViewModels.</para>
/// </summary>
/// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
/// <param name="telemetry">按点位和时间记录运行数据的服务。 / Service recording operational observations by point and time.</param>
public sealed class SettingsViewModel(IDfuiAuthService auth, LineTelemetryService telemetry) : ObservableObject, IDfuiViewModel
{
    private string _operatorSummary = DemoText.Get("SettingsSignedOut");
    private string _telemetrySummary = DemoText.Get("SettingsWaitingForHeartbeat");
    private bool _canCalibrateLine;

    /// <summary>
    /// 供 SettingsViewModel 呈现 Operator Summary，不作为持久化标识。
    /// <para>Presentation text for SettingsViewModel operator summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string OperatorSummary
    {
        get => _operatorSummary;
        private set => SetProperty(ref _operatorSummary, value);
    }

    /// <summary>
    /// 供 SettingsViewModel 呈现 Telemetry Summary，不作为持久化标识。
    /// <para>Presentation text for SettingsViewModel telemetry summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string TelemetrySummary
    {
        get => _telemetrySummary;
        private set => SetProperty(ref _telemetrySummary, value);
    }

    /// <summary>
    /// 供 SettingsViewModel 在处理 Can Calibrate Line 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can calibrate line in SettingsViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanCalibrateLine
    {
        get => _canCalibrateLine;
        private set => SetProperty(ref _canCalibrateLine, value);
    }

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        auth.SessionChanged += OnSessionChanged;
        telemetry.HeartbeatUpdated += OnHeartbeatUpdated;
        OnSessionChanged(auth, auth.CurrentSession);
        if (telemetry.HeartbeatCount is > 0 and var beat)
            OnHeartbeatUpdated(telemetry, beat);
    }

    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)
    {
        auth.SessionChanged -= OnSessionChanged;
        telemetry.HeartbeatUpdated -= OnHeartbeatUpdated;
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) =>
        OperatorSummary = session is null ? DemoText.Get("SettingsSignedOut") : $"{session.DisplayName} ({session.Account} · {DemoAuthenticator.RoleLabel(session.Role)})";

    private void OnHeartbeatUpdated(object? sender, long beat)
    {
        TelemetrySummary = string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("SettingsHeartbeat"), beat);
        CanCalibrateLine = telemetry.IsOnline;
    }
}
