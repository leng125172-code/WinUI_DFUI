// ============================================================================
// 文件名称 / File Name   : CommunicationSessionFailure.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSessionOwner.cs 拆分 / Extracted from CommunicationSessionOwner.cs
// 功能说明 / Description : 区分 CommunicationSessionOwner 中的 FactoryFailed, AbortFailed, ReadNotSupported, ReadCancellationCallbackFailed 等取值，供调用方选择处理分支。
//                          Distinguishes FactoryFailed, AbortFailed, ReadNotSupported, ReadCancellationCallbackFailed in CommunicationSessionOwner for callers handling each case.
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
/// 限定 CommunicationSessionOwner 可识别的 CommunicationSessionFailure 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Session Failure cases recognized by CommunicationSessionOwner. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationSessionFailure
{
    /// <summary>Factory 阶段失败，保留该阶段错误。 / Factory failed. Retain the stage error.</summary>
    FactoryFailed,
        /// <summary>Factory 等待超时，仍须检查在途操作。 / Factory timed out. Check pending work.</summary>
        FactoryTimedOut,
        /// <summary>Open 阶段失败，保留该阶段错误。 / Open failed. Retain the stage error.</summary>
        OpenFailed,
        /// <summary>Open 等待超时，仍须检查在途操作。 / Open timed out. Check pending work.</summary>
        OpenTimedOut,
        /// <summary>Stop 阶段失败，保留该阶段错误。 / Stop failed. Retain the stage error.</summary>
        StopFailed,
        /// <summary>Stopped Signal 阶段失败，保留该阶段错误。 / Stopped Signal failed. Retain the stage error.</summary>
        StoppedSignalFailed,
    /// <summary>Abort 阶段失败，保留该阶段错误。 / Abort failed. Retain the stage error.</summary>
    AbortFailed,
        /// <summary>Dispose 阶段失败，保留该阶段错误。 / Dispose failed. Retain the stage error.</summary>
        DisposeFailed,
        /// <summary>Cancellation Callback 阶段失败，保留该阶段错误。 / Cancellation Callback failed. Retain the stage error.</summary>
        CancellationCallbackFailed,
        /// <summary>Control 阶段失败，保留该阶段错误。 / Control failed. Retain the stage error.</summary>
        ControlFailed,
        /// <summary>传输通道未按预定停机流程退出。 / The transport stopped outside normal shutdown.</summary>
        TransportStoppedUnexpectedly,
        /// <summary>Command Drain 阶段失败，保留该阶段错误。 / Command Drain failed. Retain the stage error.</summary>
        CommandDrainFailed,
    /// <summary>Read 当前配置不支持此操作。 / Read is not supported in this configuration.</summary>
    ReadNotSupported,
        /// <summary>当前会话没有可用的读取流。 / No read stream is available in the current session.</summary>
        ReadStreamUnavailable,
        /// <summary>Read 阶段失败，保留该阶段错误。 / Read failed. Retain the stage error.</summary>
        ReadFailed,
        /// <summary>Read 等待超时，仍须检查在途操作。 / Read timed out. Check pending work.</summary>
        ReadTimedOut,
        /// <summary>读取结果与计划要求不符。 / The result violates the read plan.</summary>
        ReadEvidenceInvalid,
        /// <summary>执行预算不足，暂不能开始操作。 / No execution capacity is available to begin work.</summary>
        ReadBudgetUnavailable,
    /// <summary>Read Cancellation Callback 阶段失败，保留该阶段错误。 / Read Cancellation Callback failed. Retain the stage error.</summary>
    ReadCancellationCallbackFailed,
        /// <summary>Read Drain 阶段失败，保留该阶段错误。 / Read Drain failed. Retain the stage error.</summary>
        ReadDrainFailed,
        /// <summary>底层通道主动上报故障。 / The underlying transport reported a failure.</summary>
        TransportReportedFailure,
    /// <summary>Message 当前配置不支持此操作。 / Message is not supported in this configuration.</summary>
    MessageNotSupported,
        /// <summary>Message Receive 阶段失败，保留该阶段错误。 / Message Receive failed. Retain the stage error.</summary>
        MessageReceiveFailed,
        /// <summary>缓冲区拒绝接纳消息。 / The inbox rejected admission.</summary>
        MessageBufferRejected,
        /// <summary>接收流在正常停机前意外结束。 / The receive stream ended before normal shutdown.</summary>
        MessageStreamEndedUnexpectedly,
    /// <summary>Message Cancellation Callback 阶段失败，保留该阶段错误。 / Message Cancellation Callback failed. Retain the stage error.</summary>
    MessageCancellationCallbackFailed,
        /// <summary>Message Drain 阶段失败，保留该阶段错误。 / Message Drain failed. Retain the stage error.</summary>
        MessageDrainFailed,
        /// <summary>Publisher 当前配置不支持此操作。 / Publisher is not supported in this configuration.</summary>
        PublisherNotSupported,
        /// <summary>Publish Drain 阶段失败，保留该阶段错误。 / Publish Drain failed. Retain the stage error.</summary>
        PublishDrainFailed
}
