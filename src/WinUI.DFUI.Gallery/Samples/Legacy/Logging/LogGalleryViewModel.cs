// ============================================================================
// 文件名称 / File Name   : LogGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Logging 中组织 LogGalleryViewModel 的日志记录与显示。
//                          Coordinates log capture and display for LogGalleryViewModel in Logging.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LogGalleryViewModel。
//                          Map view data and interaction results to LogGalleryViewModel.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Logging;

/// <summary>
/// 在 Logging 中组织 LogGalleryViewModel 的日志记录与显示。
/// <para>UI-thread projection. Producers never touch this model; one page timer reconciles immutable bounded snapshots.</para>
/// </summary>
public sealed class LogGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDfuiLogBuffer _buffer;
    private DfuiLogSnapshot? _snapshot;
    private IReadOnlyList<DfuiLogEntry> _rows = Array.Empty<DfuiLogEntry>();
    private DfuiLogEntry? _selected;
    private string _filter = "";
    private int _minimum;
    private bool _paused, _active = true, _applying;
    /// <summary>
    /// 为 LogGalleryViewModel 绑定本次使用的依赖与初始条件（buffer）。
    /// <para>Initializes LogGalleryViewModel with the supplied buffer context.</para>
    /// </summary>
    /// <param name="buffer">参与本次传输的缓冲区，访问不得超过实际容量。 / Buffer for this transfer. Stay within its capacity.</param>
    public LogGalleryViewModel(IDfuiLogBuffer buffer) { _buffer = buffer; ClearCommand = new RelayCommand(Clear); ClearSelectionCommand = new RelayCommand(() => { _selected = null; OnPropertyChanged(nameof(Selected)); }); Refresh(); }
    /// <summary>
    /// 将 LogGalleryViewModel 的 Clear 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear through the command bound to LogGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearCommand { get; }
    /// <summary>
    /// 将 LogGalleryViewModel 的 Clear Selection 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear Selection through the command bound to LogGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearSelectionCommand { get; }
    /// <summary>
    /// 由当前实例的 <c>_rows</c> 计算，读取时以 LogGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_rows</c> in the current LogGalleryViewModel context.</para>
    /// </summary>
    public IReadOnlyList<DfuiLogEntry> Rows => _rows;
    /// <summary>
    /// 供 LogGalleryViewModel 处理日志记录与显示时使用的 Selected，按 DfuiLogEntry? 契约传递。
    /// <para>Carries selected as DfuiLogEntry? for log capture and display in LogGalleryViewModel.</para>
    /// </summary>
    public DfuiLogEntry? Selected
    {
        get => _selected;
        set
        {
            if (_applying) return;
            // Source replacement can emit a transient null; explicit clearing has its own command.
            if (value is null && _selected is not null && Rows.Contains(_selected)) { OnPropertyChanged(); return; }
            if (value is not null && !Rows.Contains(value)) return;
            SetProperty(ref _selected, value);
        }
    }
    /// <summary>
    /// 供 LogGalleryViewModel 处理日志记录与显示时使用的 Filter，按 string 契约传递。
    /// <para>Carries filter as string for log capture and display in LogGalleryViewModel.</para>
    /// </summary>
    public string Filter { get => _filter; set { if (SetProperty(ref _filter, value ?? "")) Apply(); } }
    /// <summary>
    /// 用于 LogGalleryViewModel 的 Minimum Selection 边界判断，应在分配或执行前核对。
    /// <para>Bounds minimum selection in LogGalleryViewModel. Check it before allocating or starting work.</para>
    /// </summary>
    public int MinimumSelection { get => _minimum; set { if (value is >= 0 and <= 3 && SetProperty(ref _minimum, value)) Apply(); } }
    /// <summary>
    /// 供 LogGalleryViewModel 在处理 Is Paused 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is paused in LogGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsPaused { get => _paused; set { if (SetProperty(ref _paused, value)) { if (!value) Refresh(); OnPropertyChanged(nameof(Status)); } } }
    /// <summary>
    /// 供 LogGalleryViewModel 在处理 Has Rows 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has rows in LogGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasRows => Rows.Count > 0;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status => $"显示 {Rows.Count} 条；容量 {_buffer.Capacity}；已淘汰 {_snapshot?.EvictedCount ?? 0} 条；已截断 {_snapshot?.TruncatedCount ?? 0} 条" + (IsPaused ? "；显示已暂停，后台仍收集。" : "；实时刷新。");
    /// <summary>
    /// LogGalleryViewModel 处理 Refresh 时使用 Read，结果受本次调用上下文约束。
    /// <para>Uses Read in the LogGalleryViewModel path for refresh.</para>
    /// </summary>
    public void Refresh()
    {
        if (!_active || IsPaused) return;
        var snapshot = _buffer.Read();
        if (_snapshot?.Revision == snapshot.Revision) return;
        _snapshot = snapshot; Apply();
    }
    private void Apply()
    {
        var minimum = _minimum switch { 1 => LogLevel.Warning, 2 => LogLevel.Error, 3 => LogLevel.Critical, _ => LogLevel.Trace };
        string filter = Filter.Trim();
        var selected = _selected;
        _rows = (_snapshot?.Entries ?? []).Where(entry => entry.Level >= minimum && (filter.Length == 0 || entry.Message.Contains(filter, StringComparison.OrdinalIgnoreCase) || entry.Category.Contains(filter, StringComparison.OrdinalIgnoreCase) || (entry.Exception?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))).ToArray();
        _applying = true;
        try { OnPropertyChanged(nameof(Rows)); _selected = selected is not null && _rows.Contains(selected) ? selected : null; OnPropertyChanged(nameof(Selected)); }
        finally { _applying = false; }
        OnPropertyChanged(nameof(HasRows)); OnPropertyChanged(nameof(Status));
    }
    private void Clear() { _snapshot = _buffer.Clear(); Apply(); }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context) { _active = true; Refresh(); }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context) => _active = false;
}
