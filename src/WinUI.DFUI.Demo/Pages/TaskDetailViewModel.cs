// ============================================================================
// 文件名称 / File Name   : TaskDetailViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 TaskDetailViewModel 的后台任务与进度。
//                          Coordinates background tasks and progress for TaskDetailViewModel in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TaskDetailViewModel。
//                          Map view data and interaction results to TaskDetailViewModel.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 TaskDetailViewModel 的后台任务与进度。
/// <para>Observes a retained execution only while this route is active. Snapshots recover lost task events.</para>
/// </summary>
/// <param name="tasks">跟踪后台任务的排队、执行与结束状态。 / Tracks queued, running and completed background work.</param>
/// <param name="messages">本次调用的 messages 输入，按 IDfuiMessageBus 约定处理。 / IDfuiMessageBus input for messages in this operation.</param>
public sealed class TaskDetailViewModel(IDfuiTaskService tasks, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private IDfuiMessageScope? _scope;
    private DispatcherQueueTimer? _timer;
    private Guid _execution;
    private bool _active;
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTaskSnapshot? Snapshot { get; private set; }
    /// <summary>
    /// 供 TaskDetailViewModel 呈现 Execution Label，不作为持久化标识。
    /// <para>Presentation text for TaskDetailViewModel execution label. Do not use it as a persisted key.</para>
    /// </summary>
    public string ExecutionLabel => _execution == Guid.Empty ? DemoText.Get("TaskDetailInvalidId") : _execution.ToString("D");
    /// <summary>
    /// 供 TaskDetailViewModel 处理后台任务与进度时使用的 Availability，按 string 契约传递。
    /// <para>Carries availability as string for background tasks and progress in TaskDetailViewModel.</para>
    /// </summary>
    public string Availability => Snapshot is null ? DemoText.Get("TaskDetailUnavailable") : "";
    /// <summary>
    /// 由当前实例的 <c>Snapshot is null ? Visibility.Collapsed : Visibility.Visible</c> 计算，读取时以 TaskDetailViewModel 的状态为准。
    /// <para>Derived from <c>Snapshot is null ? Visibility.Collapsed : Visibility.Visible</c> in the current TaskDetailViewModel context.</para>
    /// </summary>
    public Visibility RecordVisibility => Snapshot is null ? Visibility.Collapsed : Visibility.Visible;
    /// <summary>
    /// 由当前实例的 <c>Snapshot is null ? Visibility.Visible : Visibility.Collapsed</c> 计算，读取时以 TaskDetailViewModel 的状态为准。
    /// <para>Derived from <c>Snapshot is null ? Visibility.Visible : Visibility.Collapsed</c> in the current TaskDetailViewModel context.</para>
    /// </summary>
    public Visibility MissingVisibility => Snapshot is null ? Visibility.Visible : Visibility.Collapsed;
    /// <summary>
    /// 由当前实例的 <c>Format(Snapshot?.QueuedAt)</c> 计算，读取时以 TaskDetailViewModel 的状态为准。
    /// <para>Derived from <c>Format(Snapshot?.QueuedAt)</c> in the current TaskDetailViewModel context.</para>
    /// </summary>
    public string QueuedAt => Format(Snapshot?.QueuedAt);
    /// <summary>
    /// 由当前实例的 <c>Format(Snapshot?.StartedAt)</c> 计算，读取时以 TaskDetailViewModel 的状态为准。
    /// <para>Derived from <c>Format(Snapshot?.StartedAt)</c> in the current TaskDetailViewModel context.</para>
    /// </summary>
    public string StartedAt => Format(Snapshot?.StartedAt);
    /// <summary>
    /// 由当前实例的 <c>Format(Snapshot?.FinishedAt)</c> 计算，读取时以 TaskDetailViewModel 的状态为准。
    /// <para>Derived from <c>Format(Snapshot?.FinishedAt)</c> in the current TaskDetailViewModel context.</para>
    /// </summary>
    public string FinishedAt => Format(Snapshot?.FinishedAt);
    /// <summary>
    /// 供 TaskDetailViewModel 处理后台任务与进度时使用的 Error，按 string 契约传递。
    /// <para>Carries error as string for background tasks and progress in TaskDetailViewModel.</para>
    /// </summary>
    public string Error => Snapshot?.Error ?? DemoText.Get("TaskDetailNoError");
    private static string Format(DateTimeOffset? value) => value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz") ?? "—";

    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        StopObserving();
        _execution = context.Parameter is Guid id ? id : Guid.Empty;
        _active = true;
        _scope = messages.CreateScope();
        _scope.Subscribe<DfuiTaskEvent>(message => { if (message.Snapshot.ExecutionId == _execution) Refresh(); }, delivery: DfuiMessageDelivery.UiThread);
        _timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimer;
        _timer.Start();
        Refresh(force: true);
    }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) => StopObserving();
    private void StopObserving()
    {
        _active = false;
        _scope?.Dispose(); _scope = null;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= OnTimer; _timer = null; }
    }
    private void OnTimer(DispatcherQueueTimer timer, object args) { if (ReferenceEquals(timer, _timer)) Refresh(); }
    private void Refresh(bool force = false)
    {
        if (!_active) return;
        var snapshot = _execution == Guid.Empty ? null : tasks.GetSnapshot(_execution);
        if (!force && Snapshot?.ExecutionId == snapshot?.ExecutionId && Snapshot?.Revision == snapshot?.Revision) return;
        Snapshot = snapshot;
        foreach (string name in new[] { nameof(Snapshot), nameof(ExecutionLabel), nameof(Availability), nameof(RecordVisibility), nameof(MissingVisibility), nameof(QueuedAt), nameof(StartedAt), nameof(FinishedAt), nameof(Error) })
            OnPropertyChanged(name);
    }
}
