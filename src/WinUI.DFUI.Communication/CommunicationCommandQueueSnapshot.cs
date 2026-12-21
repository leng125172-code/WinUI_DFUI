// ============================================================================
// 文件名称 / File Name   : CommunicationCommandQueueSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 将 Started, Stopping, Outstanding, OutstandingBytes 等关联数据传给 CommunicationCommandQueue，保持同一份上下文。
//                          Groups Started, Stopping, Outstanding, OutstandingBytes in a single CommunicationCommandQueueSnapshot context for CommunicationCommandQueue.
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
/// <param name="Started">启动流程已经触发，是否可接纳请求需另查运行状态。 / Startup has been initiated. Check availability separately before submission.</param>
/// <param name="Stopping">已发出停止请求，后台工作可能仍在退出。 / A stop was requested. Background work may still be draining.</param>
/// <param name="Outstanding">已预留且尚未归还的命令名额，包含正在执行的命令。 / Reserved command slots not yet returned, including in-flight work.</param>
/// <param name="OutstandingBytes">当前所有未释放的命令载荷预留字节数。 / Payload bytes reserved by outstanding command leases.</param>
/// <param name="Queued">已接纳、尚待执行的请求数。 / Admitted requests still waiting for execution.</param>
/// <param name="Executing">已开始执行且尚未返回的请求数。 / Requests that have started but have yet to return.</param>
/// <param name="RememberedOperations">仍保留在去重记录中的操作标识数，不能据此计算在途请求数。 / Operation identifiers retained for duplicate detection, independent of in-flight count.</param>
/// <param name="Accepted">通过接纳检查的累计次数，实际执行结果另计。 / Cumulative admissions counted independently of execution results.</param>
/// <param name="Rejected">未通过接纳检查的累计次数，原因需查看各分类计数。 / Cumulative refusals across rejection categories.</param>
/// <param name="Completed">已进入完成状态的操作数，成功和失败需分别核对。 / Operations reaching a terminal state, with success checked separately.</param>
public sealed record CommunicationCommandQueueSnapshot(bool Started, bool Stopping, int Outstanding, long OutstandingBytes,
    int Queued, bool Executing, int RememberedOperations, long Accepted, long Rejected, long Completed);
