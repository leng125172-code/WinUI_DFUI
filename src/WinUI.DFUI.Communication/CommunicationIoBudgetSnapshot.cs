// ============================================================================
// 文件名称 / File Name   : CommunicationIoBudgetSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationIoBudget.cs 拆分 / Extracted from CommunicationIoBudget.cs
// 功能说明 / Description : 将 Stopping, Active, SynchronousActive, Waiting 等关联数据传给 CommunicationIoBudget，保持同一份上下文。
//                          Groups Stopping, Active, SynchronousActive, Waiting in a single CommunicationIoBudgetSnapshot context for CommunicationIoBudget.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationIoBudget 的数据边界。
//                          Coordinates data exchanged with CommunicationIoBudget in Communication.
// 关键约束 / Constraints : 异步及同步回退分别计数，在途操作退出后归还配额。
//                          Account for asynchronous and synchronous fallback work separately and release slots on completion.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationIoBudget 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationIoBudget fields together for a single invocation.</para>
/// </summary>
/// <param name="Stopping">已发出停止请求，后台工作可能仍在退出。 / A stop was requested. Background work may still be draining.</param>
/// <param name="Active">本次调用的 Active 输入，按 int 约定处理。 / int input for active in this operation.</param>
/// <param name="SynchronousActive">正在占用同步 I/O 名额的调用数。 / Calls consuming synchronous I/O slots.</param>
/// <param name="Waiting">尚未取得执行名额的等待者数。 / Waiters that have not acquired execution slots.</param>
/// <param name="PeakActive">统计周期内同时处于活动状态的最高数量。 / Maximum simultaneous activity observed during the measurement period.</param>
/// <param name="PeakSynchronousActive">同步 I/O 同时占用的名额峰值。 / High-water mark of concurrent synchronous I/O slots.</param>
/// <param name="Rejected">未通过接纳检查的累计次数，原因需查看各分类计数。 / Cumulative refusals across rejection categories.</param>
public sealed record CommunicationIoBudgetSnapshot(bool Stopping, int Active, int SynchronousActive,
    int Waiting, int PeakActive, int PeakSynchronousActive, long Rejected);
