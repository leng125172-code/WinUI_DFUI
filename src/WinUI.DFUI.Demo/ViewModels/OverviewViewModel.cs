// ============================================================================
// 文件名称 / File Name   : OverviewViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchViewModels.cs 拆分 / Extracted from WorkbenchViewModels.cs
// 功能说明 / Description : 为 WorkbenchViewModels 提供 Activate, OnPropertyChanged, Deactivate 操作，调用范围由 OverviewViewModel 限定。
//                          Provides Activate, OnPropertyChanged, Deactivate operations for WorkbenchViewModels through OverviewViewModel.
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
/// 在 WorkbenchViewModels 中隔离 OverviewViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for OverviewViewModel within WorkbenchViewModels.</para>
/// </summary>
/// <param name="catalog">解析标识时使用的定义集合，引用项须在该集合中登记。 / Definitions against which referenced identifiers are resolved.</param>
/// <param name="telemetry">按点位和时间记录运行数据的服务。 / Service recording operational observations by point and time.</param>
/// <param name="messages">本次调用的 messages 输入，按 IDfuiMessageBus 约定处理。 / IDfuiMessageBus input for messages in this operation.</param>
public sealed class OverviewViewModel(LineCatalog catalog, LineTelemetryService telemetry, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private LineCatalogData? _data;
    private IDfuiMessageScope? _messages;
    private string _hostSummary = DemoText.Get("OverviewHostRunning");
    /// <summary>
    /// 供 OverviewViewModel 呈现 Host Summary，不作为持久化标识。
    /// <para>Presentation text for OverviewViewModel host summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string HostSummary { get => _hostSummary; private set => SetProperty(ref _hostSummary, value); }

    /// <summary>
    /// 供 OverviewViewModel 处理组件调用与数据传递时使用的 Total，按 string 契约传递。
    /// <para>Carries total as string for component calls and data flow in OverviewViewModel.</para>
    /// </summary>
    public string Total => _data?.Stations.Length.ToString() ?? "—";
    /// <summary>
    /// 供 OverviewViewModel 处理组件调用与数据传递时使用的 Active，按 string 契约传递。
    /// <para>Carries active as string for component calls and data flow in OverviewViewModel.</para>
    /// </summary>
    public string Active => _data?.Stations.Count(item => item.State == StationState.Running).ToString() ?? "—";
    /// <summary>
    /// 供 OverviewViewModel 处理组件调用与数据传递时使用的 Alerts，按 string 契约传递。
    /// <para>Carries alerts as string for component calls and data flow in OverviewViewModel.</para>
    /// </summary>
    public string Alerts => _data?.Stations.Count(item => item.State is StationState.Attention or StationState.Fault).ToString() ?? "—";
    /// <summary>
    /// 供 OverviewViewModel 处理组件调用与数据传递时使用的 Featured，按 IReadOnlyList&lt;FeatureItem&gt; 契约传递。
    /// <para>Carries featured as IReadOnlyList&lt;FeatureItem&gt; for component calls and data flow in OverviewViewModel.</para>
    /// </summary>
    public IReadOnlyList<FeatureItem> Featured { get; private set; } = [];

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        _messages?.Dispose();
        _messages = messages.CreateScope();
        _messages.Subscribe<LineHeartbeatMessage>(message => HostSummary = $"IHost #{message.Count:D4}", delivery: DfuiMessageDelivery.UiThread);
        if (telemetry.HeartbeatCount > 0) HostSummary = $"IHost #{telemetry.HeartbeatCount:D4}";
        if (ReferenceEquals(_data, catalog.Current))
            return;

        _data = catalog.Current;
        Featured = _data?.Notices.Where(item => item.Featured).Select(item => new FeatureItem(
            item.Id, item.Title, item.Meta, item.Summary, NoticeDetailViewModel.ImageUri(item),
            item.Image is not null ? DemoText.Get("OverviewFeaturedStation") : item.Category,
            item.Category is "质量" or "Quality" ? "\uE722" : "\uE7C3")).ToArray() ?? [];
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(Active));
        OnPropertyChanged(nameof(Alerts));
        OnPropertyChanged(nameof(Featured));
    }

    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) { _messages?.Dispose(); _messages = null; }
}
