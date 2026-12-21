// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacity.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在同一把锁内核对命令条数与载荷字节，任一额度不足时均不扣减。
//                          Reserves count and bytes under one lock. A failed check consumes neither quota.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按租约归还容量，并分开统计条数和字节不足导致的拒绝。
//                          Release capacity through leases and count slot and byte refusals independently.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 在同一把锁内核对命令条数与载荷字节，任一额度不足时均不扣减。
/// <para>Reserves count and bytes under one lock. A failed check consumes neither quota.</para>
/// </summary>
public sealed class CommunicationCommandCapacity
{
    private readonly object _gate = new();
    private readonly CommunicationCommandCapacityOptions _options;
    private int _outstanding, _peak;
    private long _bytes, _peakBytes, _accepted, _rejected, _countRejections, _byteRejections;

    /// <summary>
    /// 在同一把锁内核对命令条数与载荷字节，任一额度不足时均不扣减。
    /// <para>Reserves count and bytes under one lock. A failed check consumes neither quota.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    public CommunicationCommandCapacity(CommunicationCommandCapacityOptions? options = null) => _options = options ?? new();
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>本次采集的诊断值，后续操作不会刷新这份结果。 / Diagnostic values captured for this read without subsequent refresh.</returns>
    public CommunicationCommandCapacitySnapshot GetSnapshot()
    { lock (_gate) return new(_outstanding, _bytes, _peak, _peakBytes, _accepted, _rejected)
        { CountLimitRejections = _countRejections, ByteLimitRejections = _byteRejections }; }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 先检查命令名额，再按剩余字节判断能否容纳整份载荷。
    /// <para>Checks for a free command slot before comparing the payload with remaining bytes.</para>
    /// </summary>
    /// <param name="payloadBytes">当前命令需要预留的载荷字节数，必须大于零。 / Positive number of payload bytes required by this command.</param>
    /// <returns>成功时返回需释放的租约，失败时返回限制类别且租约为空。 / Lease to release on success, or the limiting quota with a null lease on refusal.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>payloadBytes &lt; 1</c>。 / Rejected when a guard holds, including <c>payloadBytes &lt; 1</c>.</exception>
    public CommunicationCommandCapacityReservation TryReserve(int payloadBytes)
    {
        if (payloadBytes < 1) throw new ArgumentOutOfRangeException(nameof(payloadBytes));
        lock (_gate)
        {
            if (_outstanding == _options.MaximumOutstanding)
            { _rejected++; _countRejections++; return new(CommunicationCommandCapacityAdmission.CountLimit, null); }
            if (payloadBytes > _options.MaximumOutstandingBytes - _bytes)
            { _rejected++; _byteRejections++; return new(CommunicationCommandCapacityAdmission.ByteLimit, null); }
            var lease = new CommunicationCommandCapacityLease(this, payloadBytes);
            _outstanding++; _bytes += payloadBytes; _accepted++;
            _peak = Math.Max(_peak, _outstanding); _peakBytes = Math.Max(_peakBytes, _bytes);
            return new(CommunicationCommandCapacityAdmission.Granted, lease);
        }
    }
    internal void Release(int bytes)
    { lock (_gate) { _outstanding--; _bytes -= bytes; } }
}
