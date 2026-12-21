// ============================================================================
// 文件名称 / File Name   : CommunicationReconnectDecision.cs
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
public enum CommunicationReconnectDecision {
    /// <summary>未启用，不能发起该操作。 / is disabled. Do not start this operation.</summary>
    Disabled,
    /// <summary>尚未观察到故障。 / No failure has been reported.</summary>
    NoFailure,
    /// <summary>当前失败不允许自动重试。 / The failure is ineligible for automatic retry.</summary>
    NotRetryable,
    /// <summary>尚无法确认旧会话安全退出。 / Safe termination of the previous session is unconfirmed.</summary>
    UnsafeLifecycle,
    /// <summary>诊断记录超过限制，不能继续累积。 / The diagnostic evidence limit was reached.</summary>
    EvidenceLimitExceeded,
    /// <summary>重试预算耗尽，停止自动尝试。 / Stop automatic attempts after exhausting the retry budget.</summary>
    RetryLimitReached,
    /// <summary>可按策略重新尝试，不能据此自动重放写入。 / Eligible for retry without implicit replay of writes.</summary>
    RetryEligible }
