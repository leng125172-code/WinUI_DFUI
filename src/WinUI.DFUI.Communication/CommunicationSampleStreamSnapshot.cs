// ============================================================================
// 文件名称 / File Name   : CommunicationSampleStreamSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 将 Session, Completed, Points, Subscriptions 等关联数据传给 CommunicationSampleHub，保持同一份上下文。
//                          Groups Session, Completed, Points, Subscriptions in a single CommunicationSampleStreamSnapshot context for CommunicationSampleHub.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationSampleHub 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationSampleHub fields together for a single invocation.</para>
/// </summary>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="Completed">数据源已结束，读取方应结合剩余数据判断何时退出。 / The source has completed. Check remaining buffered data before ending the read loop.</param>
/// <param name="Points">本次调用的 Points 输入，按 int 约定处理。 / int input for points in this operation.</param>
/// <param name="Subscriptions">本次调用的 Subscriptions 输入，按 int 约定处理。 / int input for subscriptions in this operation.</param>
public sealed record CommunicationSampleStreamSnapshot(CommunicationSessionId Session, bool Completed, int Points, int Subscriptions);
