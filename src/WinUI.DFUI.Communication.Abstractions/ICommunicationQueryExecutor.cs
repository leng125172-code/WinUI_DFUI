// ============================================================================
// 文件名称 / File Name   : ICommunicationQueryExecutor.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 定义会话内按需查询的驱动边界。
//                          Define the session driver contract for on-demand queries.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 定义会话内按需查询的驱动边界。
//                          Define the session driver contract for on-demand queries.
// 关键约束 / Constraints : 禁止透传命令、启动设备动作和自动重试。
//                          Forbid raw commands, actuation and automatic retries.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 只读查询能力。仅允许无副作用的固定操作，禁止启动扫码、复位和写入。
/// <para>Allow only fixed side-effect-free queries. Never initiate scans, resets or writes.</para>
/// </summary>
public interface ICommunicationQueryExecutor
{
    /// <summary>
    /// 发送前核对当前连接和驱动允许的操作，完成收发后才可返回。
    /// <para>Check the connection and driver allowlist before sending. Return only after transport work ends.</para>
    /// </summary>
    /// <remarks>
    /// 不重试。若无法排除迟到报文，驱动须将连接标记为故障，禁止复用。
    /// <para>Do not retry. Fault the connection before reuse if a late frame could be mistaken for a reply.</para>
    /// </remarks>
    /// <param name="request">本次调用独有的请求。 / Request unique to this invocation.</param>
    /// <param name="cancellationToken">取消等待，实际退出前仍占用会话。 / Cancellation retains ownership until work exits.</param>
    /// <returns>关联原请求且通过协议校验的应答。 / Validated reply tied to the original request.</returns>
    /// <exception cref="CommunicationTransportException">仅允许在发送前以 UnsupportedOperation 拒绝未知操作。 / Use UnsupportedOperation only to reject an unknown key before transmission.</exception>
    ValueTask<CommunicationQueryResponse> QueryAsync(CommunicationQueryRequest request, CancellationToken cancellationToken);
}
