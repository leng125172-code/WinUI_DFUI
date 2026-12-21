// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisorFailure.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSupervisor.cs 拆分 / Extracted from CommunicationSupervisor.cs
// 功能说明 / Description : 按失败阶段区分资源争用、会话故障和清理失败。
//                          Identifies the failure stage so callers can distinguish contention, session errors and cleanup failures.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分首次就绪、后台退出和资源释放三个完成条件。
//                          Track initial readiness, worker termination and resource release separately.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 按失败阶段区分资源争用、会话故障和清理失败。
/// <para>Identifies the failure stage so callers can distinguish contention, session errors and cleanup failures.</para>
/// </summary>
public enum CommunicationSupervisorFailure {
    /// <summary>目标资源已被其他所有者占用。 / Another owner already holds the requested resource.</summary>
    LeaseConflict,
    /// <summary>Factory Resolution 阶段失败，保留该阶段错误。 / Factory Resolution failed. Retain the stage error.</summary>
    FactoryResolutionFailed,
    /// <summary>Startup 阶段失败，保留该阶段错误。 / Startup failed. Retain the stage error.</summary>
    StartupFailed,
    /// <summary>Session 阶段失败，保留该阶段错误。 / Session failed. Retain the stage error.</summary>
    SessionFailed,
    /// <summary>Scope Dispose 阶段失败，保留该阶段错误。 / Scope Dispose failed. Retain the stage error.</summary>
    ScopeDisposeFailed,
    /// <summary>Control 阶段失败，保留该阶段错误。 / Control failed. Retain the stage error.</summary>
    ControlFailed,
    /// <summary>重试预算耗尽，停止自动尝试。 / Stop automatic attempts after exhausting the retry budget.</summary>
    ReconnectExhausted }
