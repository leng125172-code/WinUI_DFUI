// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacityLease.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacity.cs 拆分 / Extracted from CommunicationCommandCapacity.cs
// 功能说明 / Description : 代表一个命令名额及其载荷字节，首次释放时一起归还。
//                          Owns one command slot and its payload bytes until first disposal.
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
/// 代表一个命令名额及其载荷字节，首次释放时一起归还。
/// <para>Owns one command slot and its payload bytes until first disposal.</para>
/// </summary>
public sealed class CommunicationCommandCapacityLease : IDisposable
{
    private readonly CommunicationCommandCapacity _owner;
    private readonly int _bytes;
    private int _released;
    internal CommunicationCommandCapacityLease(CommunicationCommandCapacity owner, int bytes) { _owner = owner; _bytes = bytes; }
    /// <inheritdoc />
    /// <remarks>
    /// 仅首次调用归还名额和字节，避免并发释放重复扣减。
    /// <para>Returns the slot and bytes once, even when callers dispose concurrently.</para>
    /// </remarks>
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _owner.Release(_bytes); }
}
