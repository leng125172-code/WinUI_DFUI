// ============================================================================
// 文件名称 / File Name   : DfuiReAuthStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 处理 ReAuthService 中的身份验证和会话权限。
//                          Handles identity and session permissions in ReAuthService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthService 的数据边界。
//                          Coordinates data exchanged with ReAuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

/// <summary>
/// 处理 ReAuthService 中的身份验证和会话权限。
/// <para>Handles identity and session permissions in ReAuthService.</para>
/// </summary>
public enum DfuiReAuthStatus {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Approved,
    /// <summary>准入条件不满足，不继续执行。 / Admission failed. Do not proceed.</summary>
    Denied,
    /// <summary>交互已关闭，不视作显式确认。 / Dismissed without treating closure as confirmation.</summary>
    Dismissed,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    QueueFull,
    /// <summary>目标窗口已关闭，不再向其派发操作。 / Do not dispatch to the closed window.</summary>
    WindowClosed,
    /// <summary>当前身份上下文已变化，不能沿用旧复核结果。 / The session changed. Discard the old review result.</summary>
    SessionChanged,
    /// <summary>当前无法取得所需资源。 / The required resource is unavailable.</summary>
    Unavailable,
    /// <summary>Audit 阶段失败，保留该阶段错误。 / Audit failed. Retain the stage error.</summary>
    AuditFailed,
    /// <summary>登录被临时限制，需等待或按策略解锁。 / Sign-in restricted until policy permits unlocking.</summary>
    LockedOut }
