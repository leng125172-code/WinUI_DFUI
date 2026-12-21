// ============================================================================
// 文件名称 / File Name   : CommunicationSessionSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSessionOwner.cs 拆分 / Extracted from CommunicationSessionOwner.cs
// 功能说明 / Description : 处理 CommunicationSessionOwner 中的会话所有权。
//                          Handles session ownership in CommunicationSessionOwner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSessionOwner 的数据边界。
//                          Coordinates data exchanged with CommunicationSessionOwner in Communication.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationSessionOwner 中的会话所有权。
/// <para>Handles session ownership in CommunicationSessionOwner.</para>
/// </summary>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="State">本次调用的 State 输入，按 CommunicationSessionState 约定处理。 / CommunicationSessionState input for state in this operation.</param>
/// <param name="StopRequested">已发出停止请求，后台工作可能仍在退出。 / A stop was requested. Background work may still be draining.</param>
/// <param name="HasOwnedSession">当前是否仍持有待清理的会话实例。 / Whether an owned session remains to be released.</param>
/// <param name="ActiveLifecycleCalls">已进入但尚未返回的生命周期调用数，停机时要等这些调用退出。 / Lifecycle calls still in flight when checking whether shutdown has drained.</param>
/// <param name="ActiveAbortCalls">已发起但尚未返回的中止调用数。 / Abort calls issued but still in flight.</param>
/// <param name="CreateCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="OpenCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="StopCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="AbortCalls">该入口被调用的累计次数，包含未成功完成的尝试。 / Invocation count for this entry point, including unsuccessful attempts.</param>
/// <param name="DisposeAttempts">已发起的释放尝试次数，不能据此判定全部清理成功。 / Disposal attempts counted independently of successful cleanup.</param>
/// <param name="Failures">本次处理使用的 Failures 集合，调用期间保持内容稳定。 / Input sequence for failures. Keep it stable during the call.</param>
/// <param name="DiagnosticFailures">诊断路径自身的失败次数，需与业务调用故障分开排查。 / Diagnostic failures tracked separately from operation failures.</param>
public sealed record CommunicationSessionSnapshot(CommunicationSessionId Session, CommunicationSessionState State,
    bool StopRequested, bool HasOwnedSession, int ActiveLifecycleCalls, int ActiveAbortCalls,
    int CreateCalls, int OpenCalls, int StopCalls, int AbortCalls, int DisposeAttempts,
    IReadOnlyList<CommunicationSessionFailure> Failures, int DiagnosticFailures)
{
/// <summary>
/// 供 CommunicationSessionSnapshot 处理会话所有权时使用的 Faults，按 IReadOnlyList&lt;CommunicationSessionFault&gt; 契约传递。
/// <para>Carries faults as IReadOnlyList&lt;CommunicationSessionFault&gt; for session ownership in CommunicationSessionSnapshot.</para>
/// </summary>
public IReadOnlyList<CommunicationSessionFault> Faults { get; init; } = Array.Empty<CommunicationSessionFault>(); }
