// ============================================================================
// 文件名称 / File Name   : StationsViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchViewModels.cs 拆分 / Extracted from WorkbenchViewModels.cs
// 功能说明 / Description : 为 WorkbenchViewModels 提供 Activate, OnPropertyChanged, OnHeartbeatUpdated 操作，调用范围由 StationsViewModel 限定。
//                          Provides Activate, OnPropertyChanged, OnHeartbeatUpdated operations for WorkbenchViewModels through StationsViewModel.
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
/// 在 WorkbenchViewModels 中隔离 StationsViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for StationsViewModel within WorkbenchViewModels.</para>
/// </summary>
/// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。 / Definitions against which referenced identifiers are resolved.</param>
/// <param name="telemetry">按点位和时间记录运行数据的服务。 / Service recording operational observations by point and time.</param>
/// <param name="messages">本次调用的 messages 输入，按 IDfuiMessageBus 约定处理。 / IDfuiMessageBus input for messages in this operation.</param>
public sealed class StationsViewModel(LineCatalog catalog, LineTelemetryService telemetry, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private LineCatalogData? _data;
    private IDfuiMessageScope? _messages;
    private string _telemetrySummary = DemoText.Get("StationsWaitingForHeartbeat");

    /// <summary>
    /// 供 StationsViewModel 处理组件调用与数据传递时使用的 Stations，按 IReadOnlyList&lt;StationDisplay&gt; 契约传递。
    /// <para>Carries stations as IReadOnlyList&lt;StationDisplay&gt; for component calls and data flow in StationsViewModel.</para>
    /// </summary>
    public IReadOnlyList<StationDisplay> Stations { get; private set; } = [];
    /// <summary>
    /// 供 StationsViewModel 呈现 Telemetry Summary，不作为持久化标识。
    /// <para>Presentation text for StationsViewModel telemetry summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string TelemetrySummary
    {
        get => _telemetrySummary;
        private set => SetProperty(ref _telemetrySummary, value);
    }

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        if (!ReferenceEquals(_data, catalog.Current))
        {
            _data = catalog.Current;
            Stations = _data?.Stations.Select(StationDisplay.From).ToArray() ?? [];
            OnPropertyChanged(nameof(Stations));
        }

        _messages?.Dispose();
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(message => OnHeartbeatUpdated(this, message.Count), delivery: DfuiMessageDelivery.UiThread);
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
        _messages?.Dispose();
        _messages = null;
    }

    private void OnHeartbeatUpdated(object? sender, long beat) =>
        TelemetrySummary = string.Format(System.Globalization.CultureInfo.CurrentCulture,
            DemoText.Get("StationsHeartbeat"), beat);
}
