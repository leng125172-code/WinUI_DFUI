// ============================================================================
// 文件名称 / File Name   : CommunicationSessionState.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSessionOwner.cs 拆分 / Extracted from CommunicationSessionOwner.cs
// 功能说明 / Description : 区分 CommunicationSessionOwner 中的 Created, Creating, Opening, Online 等取值，供调用方选择处理分支。
//                          Distinguishes Created, Creating, Opening, Online in CommunicationSessionOwner for callers handling each case.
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
/// 限定 CommunicationSessionOwner 可识别的 CommunicationSessionState 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Session State cases recognized by CommunicationSessionOwner. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationSessionState {
    /// <summary>已完成构造，尚不能据此认定就绪。 / Constructed without a readiness guarantee.</summary>
    Created,
    /// <summary>初始化尚在进行，暂不能假定可用。 / Initialization in progress, readiness not confirmed.</summary>
    Creating,
    /// <summary>初始化尚在进行，暂不能假定可用。 / Initialization in progress, readiness not confirmed.</summary>
    Opening,
    /// <summary>连接处于在线阶段，仍须核对数据时效。 / Connection online. Check freshness separately.</summary>
    Online,
    /// <summary>正在结束已有工作，不应接纳新请求。 / Outstanding work is draining. Avoid new admissions.</summary>
    Stopping,
    /// <summary>正在请求中断，仍要等待实际退出。 / Interruption requested. Termination is pending.</summary>
    Aborting,
    /// <summary>已结束本次生命周期。 / The current lifetime has ended.</summary>
    Stopped,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Faulted }
