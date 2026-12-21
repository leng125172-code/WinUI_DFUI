// ============================================================================
// 文件名称 / File Name   : DfuiAlarmService.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 AlarmService 中的报警列表和确认状态。
//                          Handles alarm display and acknowledgement in AlarmService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Alarms 内协调调用方和 AlarmService 的数据边界。
//                          Coordinates data exchanged with AlarmService in Alarms.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Alarms;

internal sealed class DfuiAlarmService : IDfuiAlarmService
{
    private sealed class Signal(DfuiAlarmDefinition definition)
    {
    /// <summary>
    /// 供 Signal 处理报警列表和确认状态时使用的 Definition，按 DfuiAlarmDefinition 契约传递。
    /// <para>Carries definition as DfuiAlarmDefinition for alarm display and acknowledgement in Signal.</para>
    /// </summary>
    public DfuiAlarmDefinition Definition { get; } = definition;
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision = -1;
    /// <summary>
    /// 用于在 Signal 范围内关联 Active Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates active id records within Signal independently of display text.</para>
    /// </summary>
    public Guid? ActiveId; }
    private readonly object _gate = new();
    private readonly Dictionary<string, Signal> _signals = new(StringComparer.Ordinal);
    private readonly LinkedList<DfuiAlarmOccurrence> _entries = new();
    private readonly Dictionary<Guid, LinkedListNode<DfuiAlarmOccurrence>> _byId = new();
    private readonly TimeProvider _clock;
    private long _sequence, _revision, _evicted, _rejected;
    private DfuiAlarmSnapshot? _snapshot;
    /// <summary>
    /// 为 DfuiAlarmService 绑定本次使用的依赖与初始条件（options, clock）。
    /// <para>Initializes DfuiAlarmService with the supplied options, clock context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="clock">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value.Capacity is &lt; 1 or &gt; 10000 || value.Definitions.Count &gt; 10000</c>。 / Rejected when a guard holds, including <c>value.Capacity is &lt; 1 or &gt; 10000 || value.Definitions.Count &gt; 10000</c>.</exception>
    /// <exception cref="InvalidOperationException">当前状态无法完成 DfuiAlarmService 所要求的操作。 / The current state prevents completion of dfui alarm service.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiAlarmService(IOptions<DfuiAlarmOptions> options, TimeProvider clock)
    {
        var value = options.Value;
        if (value.Capacity is < 1 or > 10000 || value.Definitions.Count > 10000) throw new ArgumentOutOfRangeException(nameof(options));
        Capacity = value.Capacity; _clock = clock;
        foreach (var definition in value.Definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (_signals.TryGetValue(definition.Key, out var existing))
            {
                if (existing.Definition.Title != definition.Title || existing.Definition.Source != definition.Source || existing.Definition.Severity != definition.Severity)
                    throw new InvalidOperationException("Conflicting alarm definition: " + definition.Key);
            }
            else _signals.Add(definition.Key, new(definition));
        }
    }
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    public int Capacity { get; }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAlarmService 处理 Set Active 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiAlarmService path for set active.</para>
    /// </summary>
    /// <param name="key">传给 TryGetValue 的 string 输入。不可为空。 / string input to TryGetValue. Required.</param>
    /// <param name="active">传给 SetActive 的 bool 输入。 / bool input to SetActive.</param>
    /// <param name="sourceRevision">用于初始化 Revision 的 long 值。 / long value used to initialize Revision.</param>
    /// <returns>供调用方继续处理的 DfuiAlarmUpdateStatus 结果。 / DfuiAlarmUpdateStatus result for the caller of set active.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>sourceRevision &lt; 0</c>。 / Rejected when a guard holds, including <c>sourceRevision &lt; 0</c>.</exception>
    public DfuiAlarmUpdateStatus SetActive(string key, bool active, long sourceRevision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (sourceRevision < 0) throw new ArgumentOutOfRangeException(nameof(sourceRevision));
        var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (!_signals.TryGetValue(key, out var signal)) return DfuiAlarmUpdateStatus.UnknownKey;
            if (sourceRevision <= signal.Revision) return DfuiAlarmUpdateStatus.Stale;
            if (active && signal.ActiveId is null)
            {
                if (_entries.Count == Capacity)
                {
                    var expired = _entries.First;
                    while (expired is not null && !expired.Value.IsClosed) expired = expired.Next;
                    if (expired is null) { _rejected++; _revision++; return DfuiAlarmUpdateStatus.CapacityExceeded; }
                    _byId.Remove(expired.Value.Id); _entries.Remove(expired); _evicted++;
                }
                var row = new DfuiAlarmOccurrence(Guid.NewGuid(), ++_sequence, signal.Definition, now, true, null, null, null);
                var node = _entries.AddLast(row); _byId.Add(row.Id, node); signal.ActiveId = row.Id; signal.Revision = sourceRevision; _revision++;
                return DfuiAlarmUpdateStatus.Applied;
            }
            signal.Revision = sourceRevision;
            if (!active && signal.ActiveId is { } id)
            {
                var node = _byId[id]; var old = node.Value;
                node.Value = new(old.Id, old.Sequence, old.Definition, old.RaisedAt, false, Moment(old, now), old.AcknowledgedAt, old.AcknowledgedBy);
                signal.ActiveId = null; _revision++; return DfuiAlarmUpdateStatus.Applied;
            }
            return DfuiAlarmUpdateStatus.Unchanged;
        }
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAlarmService 处理 Acknowledge 时使用 ValidateText，结果受本次调用上下文约束。
    /// <para>Uses ValidateText in the DfuiAlarmService path for acknowledge.</para>
    /// </summary>
    /// <param name="occurrenceId">传给 TryGetValue 的 Guid 输入。 / Guid input to TryGetValue.</param>
    /// <param name="actor">传给 ValidateText 的 string 输入。 / string input to ValidateText.</param>
    /// <returns>供调用方继续处理的 DfuiAlarmAcknowledgeStatus 结果。 / DfuiAlarmAcknowledgeStatus result for the caller of acknowledge.</returns>
    public DfuiAlarmAcknowledgeStatus Acknowledge(Guid occurrenceId, string actor)
    {
        DfuiAlarmDefinition.ValidateText(actor, 128, nameof(actor)); var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (!_byId.TryGetValue(occurrenceId, out var node)) return DfuiAlarmAcknowledgeStatus.NotFound;
            var old = node.Value; if (old.IsAcknowledged) return DfuiAlarmAcknowledgeStatus.AlreadyAcknowledged;
            node.Value = new(old.Id, old.Sequence, old.Definition, old.RaisedAt, old.IsActive, old.RecoveredAt, Moment(old, now), actor);
            _revision++; return DfuiAlarmAcknowledgeStatus.Acknowledged;
        }
    }
    private static DateTimeOffset Moment(DfuiAlarmOccurrence row, DateTimeOffset now)
    { var last = row.RaisedAt; if (row.RecoveredAt is { } recovered && recovered > last) last = recovered; if (row.AcknowledgedAt is { } ack && ack > last) last = ack; return now < last ? last : now; }
    // Occurrences are immutable; reuse the snapshot until a visible transition commits.
    // Window-local banners can poll without allocating an array on every idle tick.
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiAlarmService 处理 Read 时使用 AsReadOnly，结果受本次调用上下文约束。
    /// <para>Uses AsReadOnly in the DfuiAlarmService path for read.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiAlarmSnapshot 结果。 / DfuiAlarmSnapshot result for the caller of read.</returns>
    public DfuiAlarmSnapshot Read()
    {
        lock (_gate)
        {
            if (_snapshot is null || _snapshot.Revision != _revision)
                _snapshot = new(_revision, _evicted, _rejected, Array.AsReadOnly(_entries.ToArray()));
            return _snapshot;
        }
    }
}
