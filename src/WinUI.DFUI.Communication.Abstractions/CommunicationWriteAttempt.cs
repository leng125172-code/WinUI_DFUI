// ============================================================================
// 文件名称 / File Name   : CommunicationWriteAttempt.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 追踪一次写入中每个点位的实际发送阶段。
//                          Tracks the send stage of each point in a write attempt.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在同一把锁下核对会话归属并推进点位状态。
//                          Checks ownership and advances point states under one lock.
// 关键约束 / Constraints : 进入发送阶段后不能改记为未发送，也不自动重放。
//                          Never relabel a potential send as unsent or replay it automatically.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Collections.ObjectModel;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 线程安全地记录单次写入的发送边界。执行器必须在可能影响设备前登记发送，登记失败时禁止下发。
/// <para>Tracks one write attempt under a lock. Executors must register before any possible device effect and never send after registration fails.</para>
/// </summary>
public sealed class CommunicationWriteAttempt
{
    private readonly object _gate = new();
    private readonly Dictionary<string, CommunicationPointWriteProgress> _points;

    /// <summary>
    /// 将所有点位初始化为待发送，尚不占用发送队列。
    /// <para>Initializes all points as pending without occupying queue capacity.</para>
    /// </summary>
    /// <param name="request">绑定连接及变更集的写入请求。 / Write request binding the connection and changes.</param>
    /// <exception cref="ArgumentNullException">请求为空。 / The request is null.</exception>
    public CommunicationWriteAttempt(CommunicationWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request;
        _points = request.Changes.Keys.ToDictionary(key => key,
            _ => new CommunicationPointWriteProgress(CommunicationWriteStage.PendingSend, CommunicationWriteFailure.None),
            StringComparer.Ordinal);
    }

    /// <summary>
    /// 所有阶段转换必须遵守的原始连接和点位范围。
    /// <para>Original connection and point set governing every transition.</para>
    /// </summary>
    public CommunicationWriteRequest Request { get; }

    /// <summary>
    /// 在锁内复制逐点结果，后续状态变化不影响已返回的快照。
    /// <para>Copies per-point progress under the lock so later updates cannot alter the snapshot.</para>
    /// </summary>
    /// <returns>按点位标识索引的只读进度副本。 / Read-only progress copy indexed by point ID.</returns>
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> GetSnapshot()
    {
        lock (_gate)
            return new ReadOnlyDictionary<string, CommunicationPointWriteProgress>(
                new Dictionary<string, CommunicationPointWriteProgress>(_points, StringComparer.Ordinal));
    }

    /// <summary>
    /// 对一组待发送点执行原子登记。即使在实际调用前取消，登记后也保留可能已发送的状态。
    /// <para>Atomically registers pending points. Cancellation before the actual call still leaves a possible external effect on record.</para>
    /// </summary>
    /// <param name="ownerSession">发起传输的会话。 / Session initiating the transfer.</param>
    /// <param name="pointIds">本次请求中的非空、不重复点位集合。 / Nonempty distinct subset of the requested points.</param>
    /// <returns>仅当会话匹配且所有点位仍待发送时返回真。 / True only for a matching session with all points still pending.</returns>
    /// <exception cref="ArgumentNullException">会话或集合为空。 / Session or collection is null.</exception>
    /// <exception cref="ArgumentException">点位为空、未知、重复或数量超限。 / Missing, unknown, duplicate or excessive points.</exception>
    public bool TryBeginSend(CommunicationSessionId ownerSession, IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        // [AI-Note] 在锁外有界枚举，避免调用方迭代器阻塞状态转换。
        // [AI-Note] Bound enumeration outside the lock so caller iterators cannot block state transitions.
        var points = CopyPointIds(pointIds);
        lock (_gate)
        {
            if (ownerSession != Request.Session || points.Any(key => _points[key].Stage != CommunicationWriteStage.PendingSend))
                return false;
            foreach (var key in points)
                _points[key] = new(CommunicationWriteStage.Sent, CommunicationWriteFailure.None);
            return true;
        }
    }

    /// <summary>
    /// 仅拒绝仍在等待发送的点，保留已发送点的证据。
    /// <para>Rejects only pending points and preserves evidence for all possible sends.</para>
    /// </summary>
    /// <param name="reason">已定义且非 None 的失败原因。 / Defined failure reason other than None.</param>
    /// <returns>本次新拒绝的点位数。 / Number of newly rejected points.</returns>
    /// <exception cref="ArgumentOutOfRangeException">原因为 None 或未定义。 / The reason is None or undefined.</exception>
    public int RejectUnsent(CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        lock (_gate)
        {
            var count = 0;
            foreach (var key in _points.Keys)
            {
                if (_points[key].Stage != CommunicationWriteStage.PendingSend) continue;
                _points[key] = new(CommunicationWriteStage.RejectedBeforeSend, reason);
                count++;
            }
            return count;
        }
    }

    /// <summary>
    /// 记录当前会话收到的写入应答，不能用作设备回读。
    /// <para>Records a write acknowledgement from the owning session without implying readback.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <param name="pointId">必须属于本次请求的点位键。 / Key of a point in this request.</param>
    /// <returns>仅当当前会话的点位从已发送转为已应答时为真。 / True only for a matching sent point newly acknowledged.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentException">点位不属于本次写入。 / The point is not in this write request.</exception>
    public bool TryAcknowledge(CommunicationSessionId ownerSession, string pointId)
        => CompleteSent(ownerSession, pointId, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

    /// <summary>
    /// 为一个尚未开始发送的点登记拒绝原因。
    /// <para>Records rejection for a single point before any send.</para>
    /// </summary>
    /// <param name="pointId">必须属于本次请求的点位键。 / Key of a point in this request.</param>
    /// <param name="reason">已定义且非 None 的失败原因。 / Defined failure reason other than None.</param>
    /// <returns>点位仍待发送且本次登记成功时为真。 / True when a pending point was rejected.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentException">点位不属于本次写入。 / The point is not in this write request.</exception>
    /// <exception cref="ArgumentOutOfRangeException">原因为 None 或未定义。 / The reason is None or undefined.</exception>
    public bool TryRejectBeforeSend(string pointId, CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        ArgumentNullException.ThrowIfNull(pointId);
        lock (_gate)
        {
            if (!_points.TryGetValue(pointId, out var point)) throw new ArgumentException("Unknown write point.", nameof(pointId));
            if (point.Stage != CommunicationWriteStage.PendingSend) return false;
            _points[pointId] = new(CommunicationWriteStage.RejectedBeforeSend, reason);
            return true;
        }
    }

    /// <summary>
    /// 保留无法核实的外部影响，仍由会话所有者等待原始读写结束。
    /// <para>Records unresolved external effects. The session owner must still drain the original I/O.</para>
    /// </summary>
    /// <param name="ownerSession">持有当前传输通道的会话。 / Session owning the active transport.</param>
    /// <param name="pointId">必须属于本次请求的点位键。 / Key of a point in this request.</param>
    /// <param name="reason">已定义且非 None 的失败原因。 / Defined failure reason other than None.</param>
    /// <returns>仅当本会话的已发送点转为结果未知时为真。 / True only for a matching sent point newly marked indeterminate.</returns>
    /// <exception cref="ArgumentNullException">必需的引用参数为空。 / A required reference argument is null.</exception>
    /// <exception cref="ArgumentException">点位不属于本次写入。 / The point is not in this write request.</exception>
    /// <exception cref="ArgumentOutOfRangeException">原因为 None 或未定义。 / The reason is None or undefined.</exception>
    public bool TryMarkIndeterminate(CommunicationSessionId ownerSession, string pointId, CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        return CompleteSent(ownerSession, pointId, CommunicationWriteStage.Indeterminate, reason);
    }

    private bool CompleteSent(CommunicationSessionId session, string pointId,
        CommunicationWriteStage stage, CommunicationWriteFailure reason)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(pointId);
        lock (_gate)
        {
            if (!_points.TryGetValue(pointId, out var point)) throw new ArgumentException("Unknown write point.", nameof(pointId));
            if (session != Request.Session || point.Stage != CommunicationWriteStage.Sent) return false;
            _points[pointId] = new(stage, reason);
            return true;
        }
    }

    private string[] CopyPointIds(IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(pointIds);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in pointIds)
        {
            if (key is null || !Request.Changes.ContainsKey(key) || !keys.Add(key))
                throw new ArgumentException("Sending points must be unique and belong to this request.", nameof(pointIds));
            if (keys.Count > Request.Changes.Count) throw new ArgumentException("Sending point budget exceeded.", nameof(pointIds));
        }
        if (keys.Count == 0) throw new ArgumentException("A send needs at least one point.", nameof(pointIds));
        return keys.ToArray();
    }

    private static void ValidateFailure(CommunicationWriteFailure reason)
    {
        if (!Enum.IsDefined(reason) || reason == CommunicationWriteFailure.None)
            throw new ArgumentOutOfRangeException(nameof(reason));
    }
}
