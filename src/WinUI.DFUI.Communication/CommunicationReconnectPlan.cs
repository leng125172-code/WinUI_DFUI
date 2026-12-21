// ============================================================================
// 文件名称 / File Name   : CommunicationReconnectPlan.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationReconnectPolicy.cs 拆分 / Extracted from CommunicationReconnectPolicy.cs
// 功能说明 / Description : 处理 CommunicationReconnectPolicy 中的断线重连。
//                          Handles connection recovery in CommunicationReconnectPolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationReconnectPolicy 的数据边界。
//                          Coordinates data exchanged with CommunicationReconnectPolicy in Communication.
// 关键约束 / Constraints : 旧会话释放前不得重复占用端口，不能自动重放写入。
//                          Release the prior session before reacquiring its port. Never replay writes implicitly.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationReconnectPolicy 中的断线重连。
/// <para>Handles connection recovery in CommunicationReconnectPolicy.</para>
/// </summary>
/// <param name="Decision">本次调用的 Decision 输入，按 CommunicationReconnectDecision 约定处理。 / CommunicationReconnectDecision input for decision in this operation.</param>
/// <param name="RetryNumber">用于计算本次退避间隔的重试序号。 / Retry ordinal used to calculate the backoff delay.</param>
/// <param name="Delay">本次处理的 Delay 字节区间，不得超出可用长度。 / Byte range for delay, bounded by the available length.</param>
/// <param name="BlockingFault">阻止继续重试的故障，用于区分不可恢复错误和预算耗尽。 / Fault preventing another attempt, distinct from retry exhaustion.</param>
public sealed record CommunicationReconnectPlan(CommunicationReconnectDecision Decision, int RetryNumber,
    TimeSpan Delay, CommunicationSessionFault? BlockingFault);
