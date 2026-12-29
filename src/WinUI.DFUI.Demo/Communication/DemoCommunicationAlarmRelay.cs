// ============================================================================
// 文件名称 / File Name   : DemoCommunicationAlarmRelay.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 将每次连接内的告警修订映射到同一工作台。
//                          Map per-connection alarm revisions to the lifetime of the workbench.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 将每次连接内的告警修订映射到同一工作台。
//                          Map per-connection alarm revisions to the lifetime of the workbench.
// 关键约束 / Constraints : 停止后拒绝旧连接的更新。只在资源释放得到确认后撤销模拟状态。
//                          Fence retired connections and withdraw simulated conditions only after a confirmed drain.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Alarms;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 每个模拟 Host 独占一个转发器，工作台保留告警历史和操作员确认记录。
/// <para>Each simulator Host has a dedicated relay. The shell owns alarm history and acknowledgements.</para>
/// </summary>
/// <param name="catalog">允许更新的模拟信号。 / Simulator signals this Host owns.</param>
/// <param name="target">工作台告警服务。 / Alarm service owned by the workbench.</param>
/// <param name="nextRevision">跨连接递增的工作台修订号。 / Monotonic revision shared across connections.</param>
internal sealed class DemoCommunicationAlarmRelay(
    DemoCommunicationAlarmCatalog catalog, IDfuiAlarmService target, Func<long> nextRevision) : IDfuiAlarmService
{
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _seen = new(StringComparer.Ordinal);
    private readonly HashSet<string> _active = new(StringComparer.Ordinal);
    private bool _sealed;

    /// <summary>
    /// 返回本轮尚未撤销的模拟告警数。封住回调后仍保留该数，直至工作台接受撤销。
    /// <para>Count conditions still owned by this Host until the shell accepts their withdrawal.</para>
    /// </summary>
    internal int ActiveCount { get { lock (_gate) return _active.Count; } }

    /// <inheritdoc />
    public int Capacity => target.Capacity;

    /// <inheritdoc />
    public DfuiAlarmUpdateStatus SetActive(string key, bool active, long sourceRevision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        if (!catalog.Owns(key)) return DfuiAlarmUpdateStatus.UnknownKey;
        lock (_gate)
        {
            if (_sealed || _seen.TryGetValue(key, out long previous) && previous >= sourceRevision)
                return DfuiAlarmUpdateStatus.Stale;

            // [AI-Note] 先检查当前子宿主的顺序。每次重连从头计数，不能把旧修订直接提交给工作台。
            // [AI-Note] Check local order before allocating a shell revision. A new child restarts its own counter.
            var status = target.SetActive(key, active, nextRevision());
            if (status is DfuiAlarmUpdateStatus.Applied or DfuiAlarmUpdateStatus.Unchanged)
            {
                _seen[key] = sourceRevision;
                if (active) _active.Add(key);
                else _active.Remove(key);
            }
            return status;
        }
    }

    /// <inheritdoc />
    public DfuiAlarmSnapshot Read() => target.Read();

    /// <inheritdoc />
    public DfuiAlarmAcknowledgeStatus Acknowledge(Guid occurrenceId, string actor)
    {
        lock (_gate)
        {
            // 前一轮已经结束的告警只能由工作台从历史记录确认。
            // Only the shell may acknowledge a historical occurrence from an earlier Host.
            if (_sealed || !target.Read().Entries.Any(entry =>
                    entry.Id == occurrenceId && entry.IsActive && _active.Contains(entry.Definition.Key)))
                return DfuiAlarmAcknowledgeStatus.NotFound;
            return target.Acknowledge(occurrenceId, actor);
        }
    }

    /// <summary>
    /// 开始停止时封住采集回调，保留仍活动的模拟告警。
    /// <para>Fence incoming callbacks when shutdown begins, retaining any outstanding simulator conditions.</para>
    /// </summary>
    internal void BeginStop()
    {
        lock (_gate) _sealed = true;
    }

    /// <summary>
    /// 确认停止后结束仅在本轮模拟期间有效的条件。不确认告警，也不发设备恢复通知。
    /// <para>End conditions scoped to this simulation. Do not acknowledge them or announce equipment recovery.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">仍在采集或工作台拒绝撤销。 / Polling is still enabled or the shell refused a withdrawal.</exception>
    internal void EndSimulation()
    {
        lock (_gate)
        {
            if (!_sealed) throw new InvalidOperationException("Seal alarm updates before ending the simulation.");
            foreach (string key in _active.ToArray())
            {
                var status = target.SetActive(key, false, nextRevision());
                if (status is not (DfuiAlarmUpdateStatus.Applied or DfuiAlarmUpdateStatus.Unchanged))
                    throw new InvalidOperationException("The workbench could not clear a simulator condition.");
                _active.Remove(key);
            }
        }
    }
}
