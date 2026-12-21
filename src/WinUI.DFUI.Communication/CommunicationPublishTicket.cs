// ============================================================================
// 文件名称 / File Name   : CommunicationPublishTicket.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPublishQueue.cs 拆分 / Extracted from CommunicationPublishQueue.cs
// 功能说明 / Description : 为 CommunicationPublishQueue 提供 new, Complete 操作，调用范围由 CommunicationPublishTicket 限定。
//                          Provides new, Complete operations for CommunicationPublishQueue through CommunicationPublishTicket.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishQueue in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationPublishQueue 中隔离 CommunicationPublishTicket 的消息发布与应答。
/// <para>Isolates publication and acknowledgement for CommunicationPublishTicket within CommunicationPublishQueue.</para>
/// </summary>
public sealed class CommunicationPublishTicket
{
    private readonly TaskCompletionSource<CommunicationPublishProgress> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal CommunicationPublishTicket(CommunicationPublishRequest request) => Attempt = new(request);
    /// <summary>
    /// 供 CommunicationPublishTicket 处理消息发布与应答时使用的 Attempt，按 CommunicationPublishAttempt 契约传递。
    /// <para>Carries attempt as CommunicationPublishAttempt for publication and acknowledgement in CommunicationPublishTicket.</para>
    /// </summary>
    public CommunicationPublishAttempt Attempt { get; }
    /// <summary>
    /// 供所有者观察最终结果，不能用任务已创建来推断成功。
    /// <para>Lets the owner observe the final outcome independently of task creation.</para>
    /// </summary>
    public Task<CommunicationPublishProgress> Completion => _completion.Task;
    internal void Complete() => _completion.TrySetResult(Attempt.GetSnapshot());
}
