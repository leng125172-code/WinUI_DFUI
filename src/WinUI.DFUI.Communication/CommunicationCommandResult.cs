// ============================================================================
// 文件名称 / File Name   : CommunicationCommandResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 将 OperationId, Session, Failure, string 等关联数据传给 CommunicationCommandQueue，保持同一份上下文。
//                          Groups OperationId, Session, Failure, string in a single CommunicationCommandResult context for CommunicationCommandQueue.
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
/// 将 CommunicationCommandQueue 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationCommandQueue fields together for a single invocation.</para>
/// </summary>
/// <param name="OperationId">用于关联提交、完成和重复请求的操作标识。 / Correlation key shared by submission, completion and duplicate checks.</param>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="Failure">本次调用的 Failure 输入，按 CommunicationCommandFailure 约定处理。 / CommunicationCommandFailure input for failure in this operation.</param>
/// <param name="Progress">本次处理使用的 Progress 集合，调用期间保持内容稳定。 / Input sequence for progress. Keep it stable during the call.</param>
public sealed record CommunicationCommandResult(Guid OperationId, CommunicationSessionId Session,
    CommunicationCommandFailure Failure, IReadOnlyDictionary<string, CommunicationPointWriteProgress> Progress);
