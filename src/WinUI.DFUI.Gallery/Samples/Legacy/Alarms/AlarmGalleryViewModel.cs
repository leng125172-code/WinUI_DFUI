// ============================================================================
// 文件名称 / File Name   : AlarmGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Alarms 中组织 AlarmGalleryViewModel 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for AlarmGalleryViewModel in Alarms.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 AlarmGalleryViewModel。
//                          Map view data and interaction results to AlarmGalleryViewModel.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Alarms;

/// <summary>
/// 在 Alarms 中组织 AlarmGalleryViewModel 的报警列表和确认状态。
/// <para>Coordinates alarm display and acknowledgement for AlarmGalleryViewModel in Alarms.</para>
/// </summary>
public sealed class AlarmGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDfuiAlarmService _service;
    private DfuiAlarmSnapshot? _snapshot;
    private IReadOnlyList<DfuiAlarmOccurrence> _rows = Array.Empty<DfuiAlarmOccurrence>();
    private DfuiAlarmOccurrence? _selected;
    private Guid? _selectedId;
    private string _filter = "";
    private int _stateSelection, _severitySelection;
    private bool _active = true, _applying;
    /// <summary>
    /// 为 AlarmGalleryViewModel 绑定本次使用的依赖与初始条件（service）。
    /// <para>Initializes AlarmGalleryViewModel with the supplied service context.</para>
    /// </summary>
    /// <param name="service">传给 AlarmGalleryViewModel 的 IDfuiAlarmService 输入。 / IDfuiAlarmService input to AlarmGalleryViewModel.</param>
    public AlarmGalleryViewModel(IDfuiAlarmService service)
    { _service = service; ClearSelectionCommand = new RelayCommand(() => { _selectedId = null; _selected = null; OnPropertyChanged(nameof(Selected)); }); Refresh(); }
    /// <summary>
    /// 将 AlarmGalleryViewModel 的 Clear Selection 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear Selection through the command bound to AlarmGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearSelectionCommand { get; }
    /// <summary>
    /// 由当前实例的 <c>_rows</c> 计算，读取时以 AlarmGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_rows</c> in the current AlarmGalleryViewModel context.</para>
    /// </summary>
    public IReadOnlyList<DfuiAlarmOccurrence> Rows => _rows;
    /// <summary>
    /// 供 AlarmGalleryViewModel 处理报警列表和确认状态时使用的 Selected，按 DfuiAlarmOccurrence? 契约传递。
    /// <para>Carries selected as DfuiAlarmOccurrence? for alarm display and acknowledgement in AlarmGalleryViewModel.</para>
    /// </summary>
    public DfuiAlarmOccurrence? Selected
    {
        get => _selected;
        set
        {
            if (_applying) return;
            if (value is null && _selectedId is { } id && Rows.Any(row => row.Id == id)) { OnPropertyChanged(); return; }
            if (value is not null && !Rows.Any(row => ReferenceEquals(row, value))) return;
            _selectedId = value?.Id; SetProperty(ref _selected, value);
        }
    }
    /// <summary>
    /// 供 AlarmGalleryViewModel 处理报警列表和确认状态时使用的 Filter，按 string 契约传递。
    /// <para>Carries filter as string for alarm display and acknowledgement in AlarmGalleryViewModel.</para>
    /// </summary>
    public string Filter { get => _filter; set { if (SetProperty(ref _filter, value ?? "")) Apply(); } }
    /// <summary>
    /// 供 AlarmGalleryViewModel 处理报警列表和确认状态时使用的 StateSelection，按 int 契约传递。
    /// <para>Carries state selection as int for alarm display and acknowledgement in AlarmGalleryViewModel.</para>
    /// </summary>
    public int StateSelection { get => _stateSelection; set { if (value is >= 0 and <= 4 && SetProperty(ref _stateSelection, value)) Apply(); } }
    /// <summary>
    /// 供 AlarmGalleryViewModel 处理报警列表和确认状态时使用的 SeveritySelection，按 int 契约传递。
    /// <para>Carries severity selection as int for alarm display and acknowledgement in AlarmGalleryViewModel.</para>
    /// </summary>
    public int SeveritySelection { get => _severitySelection; set { if (value is >= 0 and <= 2 && SetProperty(ref _severitySelection, value)) Apply(); } }
    /// <summary>
    /// 供 AlarmGalleryViewModel 在处理 Has Rows 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has rows in AlarmGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasRows => Rows.Count > 0;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status => $"显示 {Rows.Count} 条；活动 {_snapshot?.Entries.Count(row => row.IsActive) ?? 0} 条；未确认 {_snapshot?.Entries.Count(row => !row.IsAcknowledged) ?? 0} 条；容量 {_service.Capacity}；已淘汰 {_snapshot?.EvictedCount ?? 0} 条；拒绝新增 {_snapshot?.RejectedCount ?? 0} 次。";
    /// <summary>
    /// AlarmGalleryViewModel 处理 Refresh 时使用 Read，结果受本次调用上下文约束。
    /// <para>Uses Read in the AlarmGalleryViewModel path for refresh.</para>
    /// </summary>
    public void Refresh()
    {
        if (!_active) return;
        var snapshot = _service.Read(); if (_snapshot?.Revision == snapshot.Revision) return;
        _snapshot = snapshot; Apply();
    }
    private void Apply()
    {
        var minimum = _severitySelection switch { 1 => DfuiAlarmSeverity.Error, 2 => DfuiAlarmSeverity.Critical, _ => DfuiAlarmSeverity.Warning };
        string filter = Filter.Trim();
        _rows = (_snapshot?.Entries ?? []).Where(row => row.Definition.Severity >= minimum && (_stateSelection switch { 1 => row.IsActive, 2 => !row.IsAcknowledged, 3 => !row.IsActive, 4 => row.IsClosed, _ => true }) && (filter.Length == 0 || row.Definition.Key.Contains(filter, StringComparison.OrdinalIgnoreCase) || row.Definition.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) || row.Definition.Source.Contains(filter, StringComparison.OrdinalIgnoreCase))).OrderByDescending(row => row.Definition.Severity).ThenBy(row => row.Sequence).ToArray();
        _applying = true;
        try { OnPropertyChanged(nameof(Rows)); _selected = _rows.FirstOrDefault(row => row.Id == _selectedId); if (_selected is null) _selectedId = null; OnPropertyChanged(nameof(Selected)); }
        finally { _applying = false; }
        OnPropertyChanged(nameof(HasRows)); OnPropertyChanged(nameof(Status));
    }
    /// <summary>
    /// AlarmGalleryViewModel 处理 Acknowledge 时使用 Refresh，结果受本次调用上下文约束。
    /// <para>Uses Refresh in the AlarmGalleryViewModel path for acknowledge.</para>
    /// </summary>
    /// <param name="occurrence">传给 Acknowledge 的 DfuiAlarmOccurrence 输入。 / DfuiAlarmOccurrence input to Acknowledge.</param>
    /// <param name="actor">传给 Acknowledge 的 string 输入。 / string input to Acknowledge.</param>
    /// <returns>供调用方继续处理的 DfuiAlarmAcknowledgeStatus 结果。 / DfuiAlarmAcknowledgeStatus result for the caller of acknowledge.</returns>
    public DfuiAlarmAcknowledgeStatus Acknowledge(DfuiAlarmOccurrence occurrence, string actor)
    { var result = _service.Acknowledge(occurrence.Id, actor); Refresh(); return result; }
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
