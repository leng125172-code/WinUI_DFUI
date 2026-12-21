// ============================================================================
// 文件名称 / File Name   : IDfuiSessionTransitions.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 为 IDfuiAuthService 单独定义 IDfuiSessionTransitions，调用方沿用现有类型标识。
//                          Defines IDfuiSessionTransitions independently for IDfuiAuthService while preserving its type identity.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 AuthService 的数据边界。
//                          Coordinates data exchanged with AuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Security;

/// <summary>
/// 在 AuthService 中隔离 IDfuiSessionTransitions 的身份验证和会话权限。
/// <para>Detailed session transitions delivered in the order in which changes were applied.</para>
/// </summary>
public interface IDfuiSessionTransitions
{
    /// <summary>
    /// 在 IDfuiSessionTransitions 的 Session Transitioned 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiSessionTransitions subscribers of Session Transitioned. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<DfuiSessionChangedEventArgs>? SessionTransitioned;
}
