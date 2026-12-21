// ============================================================================
// 文件名称 / File Name   : CommunicationCommandTicket.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 为 CommunicationCommandQueue 提供 GetSnapshot, Result, new 操作，调用范围由 CommunicationCommandTicket 限定。
//                          Provides GetSnapshot, Result, new operations for CommunicationCommandQueue through CommunicationCommandTicket.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandQueue in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationCommandQueue 中隔离 CommunicationCommandTicket 的命令执行与状态回报。
/// <para>Isolates command execution and status for CommunicationCommandTicket within CommunicationCommandQueue.</para>
/// </summary>
public sealed class CommunicationCommandTicket
{
    private readonly TaskCompletionSource<CommunicationCommandResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal CommunicationCommandTicket(CommunicationWriteRequest request) => Attempt = new(request);
    internal CommunicationWriteAttempt Attempt { get; }
    /// <summary>
    /// 供所有者观察最终结果，不能用任务已创建来推断成功。
    /// <para>Lets the owner observe the final outcome independently of task creation.</para>
    /// </summary>
    public Task<CommunicationCommandResult> Completion => _completion.Task;
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IReadOnlyDictionary&lt;string, CommunicationPointWriteProgress&gt; 结果。 / IReadOnlyDictionary&lt;string, CommunicationPointWriteProgress&gt; result for the caller of get snapshot.</returns>
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> GetSnapshot() => Attempt.GetSnapshot();
    internal CommunicationCommandResult Result(CommunicationCommandFailure failure) =>
        new(Attempt.Request.OperationId, Attempt.Request.Session, failure, Attempt.GetSnapshot());
    internal void Complete(CommunicationCommandResult result) => _completion.TrySetResult(result);
}
