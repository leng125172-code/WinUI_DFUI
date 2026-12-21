// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacitySnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacity.cs 拆分 / Extracted from CommunicationCommandCapacity.cs
// 功能说明 / Description : 在同一锁内采集当前占用、历史峰值和拒绝统计。
//                          Captures current reservations, peaks and rejection counts under one lock.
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
/// 在同一锁内采集当前占用、历史峰值和拒绝统计。
/// <para>Captures current reservations, peaks and rejection counts under one lock.</para>
/// </summary>
/// <param name="Outstanding">已预留且尚未归还的命令名额，包含正在执行的命令。 / Reserved command slots not yet returned, including in-flight work.</param>
/// <param name="OutstandingBytes">当前所有未释放的命令载荷预留字节数。 / Payload bytes reserved by outstanding command leases.</param>
/// <param name="PeakOutstanding">同时占用命令名额的历史峰值。 / Largest number of command slots reserved at once.</param>
/// <param name="PeakOutstandingBytes">同时预留的载荷字节数峰值，未必与条数峰值同时出现。 / Peak reserved payload bytes, which may occur independently of peak count.</param>
/// <param name="Accepted">通过接纳检查的累计次数，实际执行结果另计。 / Cumulative admissions counted independently of execution results.</param>
/// <param name="Rejected">未通过接纳检查的累计次数，原因需查看各分类计数。 / Cumulative refusals across rejection categories.</param>
public sealed record CommunicationCommandCapacitySnapshot(int Outstanding, long OutstandingBytes,
    int PeakOutstanding, long PeakOutstandingBytes, long Accepted, long Rejected)
{
/// <summary>
/// 因命令名额已满而拒绝的次数，此时不再检查字节限制。
/// <para>Refusals at the slot limit before the byte check.</para>
/// </summary>
public long CountLimitRejections { get; init; }
/// <summary>
/// 尚有命令名额但剩余字节不足的拒绝次数。
/// <para>Refusals with a free slot but insufficient payload bytes.</para>
/// </summary>
public long ByteLimitRejections { get; init; } }
