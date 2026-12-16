// ============================================================================
// 文件名称 / File Name   : ICommunicationWriteExecutor.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 约束单个通讯会话的写入执行与结果记录。
//                          Defines write execution and result tracking for a single session.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在可能产生外部影响前登记发送，逐项保留已知结果。
//                          Registers a send before any external effect and preserves per-point outcomes.
// 关键约束 / Constraints : 应答不能证明现场已经执行，原调用结束前不能释放依赖。
//                          An acknowledgement does not prove application. Retain dependencies until the original call ends.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 由单个会话所有者调用的写入执行接口。构造时不得连接设备，队列排空前须保留执行器及其依赖。
/// <para>Executes writes for one session owner. Construction must not open a connection. Keep the executor and dependencies alive until the queue drains.</para>
/// </summary>
public interface ICommunicationWriteExecutor
{
    /// <summary>
    /// 每次可能影响设备的操作前，必须以当前会话调用 <c>TryBeginSend</c> 并获准发送。
    /// <para>Each operation that may affect a device requires a successful <c>TryBeginSend</c> for the current session.</para>
    /// </summary>
    /// <remarks>
    /// 部分成功时保留各点位的已知结果。收到应答只能记为已应答，执行状态须另行核实。
    /// <para>Preserve known outcomes on partial success. An acknowledgement alone confirms neither application nor readback.</para>
    /// </remarks>
    /// <param name="attempt">记录本次写入各点位发送阶段的对象。 / Tracks the send stage of each point in this attempt.</param>
    /// <param name="cancellationToken">请求中止执行，不能撤销已发送的指令。 / Requests cancellation without undoing commands already sent.</param>
    /// <returns>原始调用和相关读写实际结束后才完成的任务。 / A task completing only after the original call and associated I/O end.</returns>
    Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken);
}
