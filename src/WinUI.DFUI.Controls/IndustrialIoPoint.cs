// ============================================================================
// 文件名称 / File Name   : IndustrialIoPoint.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 IoPoint 的输入输出点状态。
//                          Coordinates I/O point status for IoPoint in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 IoPoint。
//                          Map view data and interaction results to IoPoint.
// 关键约束 / Constraints : 显示状态和设备写入权限分别判断。
//                          Keep display state independent of device write permission.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 IoPoint 的输入输出点状态。
/// <para>Stable presentation identity with observable UI-thread updates. It does not acquire or write device data.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialIoPoint : INotifyPropertyChanged
{
    private readonly IDfuiDispatcher? _dispatcher;
    private readonly int _ownerThread;
    private string _label;
    private IndustrialIoState _state;

    /// <summary>
    /// 为 IndustrialIoPoint 绑定本次使用的依赖与初始条件（id, label, state, dispatcher）。
    /// <para>Initializes IndustrialIoPoint with the supplied id, label, state, dispatcher context.</para>
    /// </summary>
    /// <param name="id">用于初始化 Id 的 string 值。不可为空。 / string value used to initialize Id. Required.</param>
    /// <param name="label">传给 ValidateLabel 的 string 输入。省略时为 <c>""</c>。 / string input to ValidateLabel. Defaults to <c>""</c>.</param>
    /// <param name="state">传给 ValidateState 的 IndustrialIoState 输入。省略时为 <c>IndustrialIoState.Offline</c>。 / IndustrialIoState input to ValidateState. Defaults to <c>IndustrialIoState.Offline</c>.</param>
    /// <param name="dispatcher">把界面更新投递到控件所属线程，关闭期间需处理投递失败。省略时为 <c>null</c>。 / Dispatches UI updates to the owning thread. Handle rejection during shutdown. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>id.Length &gt; 128</c>。 / Rejected when a guard holds, including <c>id.Length &gt; 128</c>.</exception>
    public IndustrialIoPoint(string id, string label = "", IndustrialIoState state = IndustrialIoState.Offline, IDfuiDispatcher? dispatcher = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128) throw new ArgumentOutOfRangeException(nameof(id));
        ValidateState(state); ValidateLabel(label);
        Id = id; _label = label ?? ""; _state = state; _dispatcher = dispatcher; _ownerThread = Environment.CurrentManagedThreadId;
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 供 IndustrialIoPoint 呈现 Label，不作为持久化标识。
    /// <para>Presentation text for IndustrialIoPoint label. Do not use it as a persisted key.</para>
    /// </summary>
    public string Label { get => _label; set => Apply(State, value ?? ""); }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialIoState State { get => _state; set => Apply(value, Label); }
    /// <summary>
    /// 供 IndustrialIoPoint 呈现 State Text，不作为持久化标识。
    /// <para>Presentation text for IndustrialIoPoint state text. Do not use it as a persisted key.</para>
    /// </summary>
    public string StateText => ControlsText.Get("LedState" + State);
    /// <summary>
    /// 供 IndustrialIoPoint 呈现 Symbol Text，不作为持久化标识。
    /// <para>Presentation text for IndustrialIoPoint symbol text. Do not use it as a persisted key.</para>
    /// </summary>
    public string SymbolText => ControlsText.Get("LedSymbol" + State);
    /// <summary>
    /// 辅助技术读取的说明，避免只依赖视觉提示。
    /// <para>Description read by assistive technology without relying on visual cues.</para>
    /// </summary>
    public string AccessibleText => string.IsNullOrEmpty(Label)
        ? string.Format(System.Globalization.CultureInfo.CurrentCulture, ControlsText.Get("LedPointName"), Id, StateText)
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, ControlsText.Get("LedPointLabelName"), Id, Label, StateText);
    /// <summary>
    /// 在 IndustrialIoPoint 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialIoPoint subscribers of Property Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;
    /// <inheritdoc />
    /// <remarks>
    /// 生成 IndustrialIoPoint 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats IndustrialIoPoint for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => AccessibleText;

    /// <summary>
    /// 在 IndustrialIoPoint 中调度 Update，调用方需要观察异步结果及异常。
    /// <para>Publishes on the supplied UI dispatcher. Without one it must be called on the construction thread. Null label keeps the latest label.</para>
    /// </summary>
    /// <param name="state">传给 Apply 的 IndustrialIoState 输入。 / IndustrialIoState input to Apply.</param>
    /// <param name="label">传给 Apply 的 string? 输入。省略时为 <c>null</c>。 / string? input to Apply. Defaults to <c>null</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_dispatcher is not null &amp;&amp; !_dispatcher.IsAttached</c>。 / Rejected when a guard holds, including <c>_dispatcher is not null &amp;&amp; !_dispatcher.IsAttached</c>.</exception>
    public Task UpdateAsync(IndustrialIoState state, string? label = null)
    {
        ValidateState(state); if (label is not null) ValidateLabel(label);
        if (_dispatcher is not null && !_dispatcher.IsAttached) throw new InvalidOperationException("The IO presentation dispatcher is not attached.");
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (_dispatcher is not null && !_dispatcher.HasThreadAccess) return _dispatcher.EnqueueAsync(() => Apply(state, label ?? Label));
        Apply(state, label ?? Label); return Task.CompletedTask;
    }
    private void Apply(IndustrialIoState state, string label)
    {
        ValidateState(state); ValidateLabel(label);
        bool access = _dispatcher is null ? Environment.CurrentManagedThreadId == _ownerThread : _dispatcher.IsAttached && _dispatcher.HasThreadAccess;
        if (!access) throw new InvalidOperationException("Update IO presentation on its UI thread, or await UpdateAsync with an attached dispatcher.");
        bool stateChanged = _state != state, labelChanged = _label != label;
        if (!stateChanged && !labelChanged) return;
        _state = state; _label = label;
        if (labelChanged) PropertyChanged?.Invoke(this, new(nameof(Label)));
        if (stateChanged)
        {
            PropertyChanged?.Invoke(this, new(nameof(State)));
            PropertyChanged?.Invoke(this, new(nameof(StateText)));
            PropertyChanged?.Invoke(this, new(nameof(SymbolText)));
        }
        PropertyChanged?.Invoke(this, new(nameof(AccessibleText)));
    }
    private static void ValidateState(IndustrialIoState state)
    { if (state is < IndustrialIoState.Normal or > IndustrialIoState.Pulse) throw new ArgumentOutOfRangeException(nameof(state)); }
    private static void ValidateLabel(string? label)
    { if (label?.Length > 512) throw new ArgumentOutOfRangeException(nameof(label)); }
}
