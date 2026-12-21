// ============================================================================
// 文件名称 / File Name   : CommunicationSampleReadResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleSubscription.cs 拆分 / Extracted from CommunicationSampleSubscription.cs
// 功能说明 / Description : 将 Session, Samples, Completed, Statistics 等关联数据传给 CommunicationSampleSubscription，保持同一份上下文。
//                          Groups Session, Samples, Completed, Statistics in a single CommunicationSampleReadResult context for CommunicationSampleSubscription.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleSubscription 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleSubscription in Communication.
// 关键约束 / Constraints : 订阅释放后不得继续将回调派发给原使用者。
//                          Stop delivery to a subscriber after it is released.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationSampleSubscription 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationSampleSubscription fields together for a single invocation.</para>
/// </summary>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="Samples">本次处理使用的 Samples 集合，调用期间保持内容稳定。 / Input sequence for samples. Keep it stable during the call.</param>
/// <param name="Completed">数据源已结束，读取方应结合剩余数据判断何时退出。 / The source has completed. Check remaining buffered data before ending the read loop.</param>
/// <param name="Statistics">本次调用的 Statistics 输入，按 CommunicationSampleSubscriptionSnapshot 约定处理。 / CommunicationSampleSubscriptionSnapshot input for statistics in this operation.</param>
public sealed record CommunicationSampleReadResult(CommunicationSessionId Session, IReadOnlyList<CommunicationSample> Samples,
    bool Completed, CommunicationSampleSubscriptionSnapshot Statistics);
