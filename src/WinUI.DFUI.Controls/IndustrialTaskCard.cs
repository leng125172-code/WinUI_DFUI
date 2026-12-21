// ============================================================================
// 文件名称 / File Name   : IndustrialTaskCard.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialTaskPanel.cs 拆分 / Extracted from IndustrialTaskPanel.cs
// 功能说明 / Description : 为 IndustrialTaskPanel 提供 OnSnapshotChanged, UpdateText, SetValue 操作，调用范围由 IndustrialTaskCard 限定。
//                          Provides OnSnapshotChanged, UpdateText, SetValue operations for IndustrialTaskPanel through IndustrialTaskCard.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TaskPanel。
//                          Map view data and interaction results to TaskPanel.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Hosting;
using System.ComponentModel;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 TaskPanel 中隔离 IndustrialTaskCard 的后台任务与进度。
/// <para>Isolates background tasks and progress for IndustrialTaskCard within TaskPanel.</para>
/// </summary>
public class IndustrialTaskCard : Control
{
    /// <summary>
    /// Snapshot 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSnapshotChanged。
    /// <para>Snapshot defaults to <c>null</c> in metadata. Effective changes invoke OnSnapshotChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SnapshotProperty = DependencyProperty.Register(nameof(Snapshot), typeof(object), typeof(IndustrialTaskCard), new PropertyMetadata(null, OnSnapshotChanged));
    /// <summary>
    /// TaskService 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>TaskService uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty TaskServiceProperty = DependencyProperty.Register(nameof(TaskService), typeof(object), typeof(IndustrialTaskCard), new PropertyMetadata(null));
    /// <summary>
    /// 供 IndustrialTaskCard 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTaskCard.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    /// <summary>
    /// CanCancel 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanCancel uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanCancelProperty = DependencyProperty.Register(nameof(CanCancel), typeof(bool), typeof(IndustrialTaskCard), new PropertyMetadata(false));
    /// <summary>
    /// CanRetry 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanRetry uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanRetryProperty = DependencyProperty.Register(nameof(CanRetry), typeof(bool), typeof(IndustrialTaskCard), new PropertyMetadata(false));
    /// <summary>
    /// 供 IndustrialTaskCard 的绑定和样式定位 OperationMessage 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTaskCard.OperationMessage. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty OperationMessageProperty = DependencyProperty.Register(nameof(OperationMessage), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialTaskCard 的绑定和样式定位 RetrySourceText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTaskCard.RetrySourceText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty RetrySourceTextProperty = DependencyProperty.Register(nameof(RetrySourceText), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    private Button? _cancel, _retry;
    private readonly LocalizedControlDefault _cancelText = new(ContentControl.ContentProperty);
    private readonly LocalizedControlDefault _retryText = new(ContentControl.ContentProperty);
    /// <summary>
    /// 在 IndustrialTaskCard 的 Execution Retried 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised after an accepted retry, on the owning UI thread. The original card remains bound to its original execution.</para>
    /// </summary>
    public event EventHandler<DfuiTaskHandle>? ExecutionRetried;

    /// <summary>
    /// 建立 IndustrialTaskCard 的初始状态，供后台任务与进度使用。
    /// <para>Prepares the initial IndustrialTaskCard state for background tasks and progress.</para>
    /// </summary>
    public IndustrialTaskCard()
    {
        DefaultStyleKey = typeof(IndustrialTaskCard);
        Loaded += (_, _) => UpdateText();
    }
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTaskSnapshot? Snapshot { get => (DfuiTaskSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    /// <summary>
    /// 由 IndustrialTaskCard 的绑定或样式提供 TaskService，本地赋值时注意依赖属性优先级。
    /// <para>Controls task service on IndustrialTaskCard. Local values take precedence over styles.</para>
    /// </summary>
    public IDfuiTaskService? TaskService { get => (IDfuiTaskService?)GetValue(TaskServiceProperty); set => SetValue(TaskServiceProperty, value); }
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 当前操作是否接受取消请求。
    /// <para>Whether the active operation accepts cancellation.</para>
    /// </summary>
    public bool CanCancel => (bool)GetValue(CanCancelProperty);
    /// <summary>
    /// 是否允许在当前状态下再次尝试。
    /// <para>Whether another attempt is permitted in the current state.</para>
    /// </summary>
    public bool CanRetry => (bool)GetValue(CanRetryProperty);
    /// <summary>
    /// 由 IndustrialTaskCard 的绑定或样式提供 OperationMessage，本地赋值时注意依赖属性优先级。
    /// <para>Controls operation message on IndustrialTaskCard. Local values take precedence over styles.</para>
    /// </summary>
    public string OperationMessage => (string)GetValue(OperationMessageProperty);
    /// <summary>
    /// 呈现 IndustrialTaskCard 的 Retry Source Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialTaskCard retry source text.</para>
    /// </summary>
    public string RetrySourceText => (string)GetValue(RetrySourceTextProperty);
    private static void OnSnapshotChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var card = (IndustrialTaskCard)sender;
        var snapshot = card.Snapshot;
        if ((args.OldValue as DfuiTaskSnapshot)?.ExecutionId != snapshot?.ExecutionId)
            card.SetValue(OperationMessageProperty, "");
        card.UpdateText();
        card.SetValue(CanCancelProperty, snapshot is { CancellationRequested: false, State: DfuiTaskState.Queued or DfuiTaskState.Running });
        card.SetValue(CanRetryProperty, snapshot is { State: DfuiTaskState.Failed or DfuiTaskState.Canceled });
    }
    private void UpdateText()
    {
        var snapshot = Snapshot;
        SetValue(StatusTextProperty, snapshot is null ? "" : ControlsText.Get(
            snapshot is { CancellationRequested: true, State: DfuiTaskState.Running } ? "TaskCanceling" : "Task" + snapshot.State));
        SetValue(RetrySourceTextProperty, snapshot?.RetryOfExecutionId is { } retryOf ? ControlsText.Get("TaskRetrySource") + " " + retryOf : "");
        if (!string.IsNullOrEmpty(OperationMessage)) SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable"));
        if (_cancel is not null) _cancelText.Apply(_cancel, ControlsText.Get("TaskCancel"));
        if (_retry is not null) _retryText.Apply(_retry, ControlsText.Get("TaskRetry"));
    }
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        if (_cancel is not null) _cancel.Click -= OnCancel;
        if (_retry is not null) _retry.Click -= OnRetry;
        base.OnApplyTemplate();
        _cancel = GetTemplateChild("PART_Cancel") as Button;
        _retry = GetTemplateChild("PART_Retry") as Button;
        if (_cancel is not null) _cancel.Click += OnCancel;
        if (_retry is not null) _retry.Click += OnRetry;
        UpdateText();
    }
    private IDfuiTaskService? ResolveService()
    {
        if (TaskService is not null) return TaskService;
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is IndustrialTaskPanel panel) return panel.TaskService;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
    private void OnCancel(object sender, RoutedEventArgs args) => Perform(service => service.Cancel(Snapshot!.ExecutionId));
    private void OnRetry(object sender, RoutedEventArgs args)
    {
        DfuiTaskHandle? retry = null;
        Perform(service => { retry = service.Retry(Snapshot!.ExecutionId); return true; });
        if (retry is not null) ExecutionRetried?.Invoke(this, retry);
    }
    private void Perform(Func<IDfuiTaskService, bool> operation)
    {
        SetValue(OperationMessageProperty, "");
        try
        {
            if (Snapshot is null || ResolveService() is not { } service || !operation(service))
                SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable"));
        }
        catch (Exception error) when (error is InvalidOperationException or KeyNotFoundException)
        { SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable")); }
    }
}
