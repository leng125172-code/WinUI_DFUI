// ============================================================================
// 文件名称 / File Name   : AlarmBannerSelection.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 AlarmBannerSelection 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for AlarmBannerSelection in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 AlarmBannerSelection。
//                          Map view data and interaction results to AlarmBannerSelection.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Alarms;

namespace WinUI.DFUI.Controls;

// Kept independent of XAML so selection identity and late device transitions can be tested directly.
internal sealed class AlarmBannerSelection
{
    private long? _revision;
    private DfuiAlarmOccurrence[] _items = [];
    /// <summary>
    /// 由当前实例的 <c>_items.Length == 0 ? null : _items[Index]</c> 计算，读取时以 AlarmBannerSelection 的状态为准。
    /// <para>Derived from <c>_items.Length == 0 ? null : _items[Index]</c> in the current AlarmBannerSelection context.</para>
    /// </summary>
    public DfuiAlarmOccurrence? Current => _items.Length == 0 ? null : _items[Index];
    /// <summary>
    /// 供 AlarmBannerSelection 处理报警列表和确认状态时使用的 Index，按 int 契约传递。
    /// <para>Carries index as int for alarm display and acknowledgement in AlarmBannerSelection.</para>
    /// </summary>
    public int Index { get; private set; }
    /// <summary>
    /// 供 AlarmBannerSelection 核对 Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed count in AlarmBannerSelection. Read again after concurrent updates.</para>
    /// </summary>
    public int Count => _items.Length;
    /// <summary>
    /// 尚未确认的报警数量，与当前显示条数分开统计。
    /// <para>Counts pending acknowledgements independently of the visible subset.</para>
    /// </summary>
    public int UnacknowledgedCount { get; private set; }
    /// <summary>
    /// 供 AlarmBannerSelection 处理报警列表和确认状态时使用的 HighestUnacknowledgedSeverity，按 DfuiAlarmSeverity? 契约传递。
    /// <para>Carries highest unacknowledged severity as DfuiAlarmSeverity? for alarm display and acknowledgement in AlarmBannerSelection.</para>
    /// </summary>
    public DfuiAlarmSeverity? HighestUnacknowledgedSeverity { get; private set; }

    /// <summary>
    /// AlarmBannerSelection 处理 Update 时使用 Where，结果受本次调用上下文约束。
    /// <para>Uses Where in the AlarmBannerSelection path for update.</para>
    /// </summary>
    /// <param name="snapshot">本次调用的 snapshot 输入，按 DfuiAlarmSnapshot 约定处理。不可为空。 / DfuiAlarmSnapshot input for snapshot in this operation. Required.</param>
    /// <returns>满足 Update 判定条件时为真。 / True when the update condition holds.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool Update(DfuiAlarmSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (_revision == snapshot.Revision) return false;
        Guid? selected = Current?.Id;
        _items = snapshot.Entries.Where(row => !row.IsClosed)
            .OrderByDescending(row => row.Definition.Severity).ThenBy(row => row.Sequence).ToArray();
        UnacknowledgedCount = _items.Count(row => !row.IsAcknowledged);
        HighestUnacknowledgedSeverity = _items.FirstOrDefault(row => !row.IsAcknowledged)?.Definition.Severity;
        int index = selected.HasValue ? Array.FindIndex(_items, row => row.Id == selected.Value) : -1;
        Index = Math.Max(0, index);
        _revision = snapshot.Revision;
        return true;
    }

    /// <summary>
    /// 为 AlarmBannerSelection 约定 Move 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Defines the move operation for alarm display and acknowledgement within AlarmBannerSelection.</para>
    /// </summary>
    /// <param name="next">传给 Move 的 bool 输入。 / bool input to Move.</param>
    public void Move(bool next)
    {
        if (Count > 1) Index = (Index + (next ? 1 : Count - 1)) % Count;
    }

    /// <summary>
    /// 为 AlarmBannerSelection 约定 Reset 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Defines the reset operation for alarm display and acknowledgement within AlarmBannerSelection.</para>
    /// </summary>
    public void Reset()
    {
        _revision = null; _items = []; Index = 0; UnacknowledgedCount = 0; HighestUnacknowledgedSeverity = null;
    }
}
