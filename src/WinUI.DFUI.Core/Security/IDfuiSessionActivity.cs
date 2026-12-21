// ============================================================================
// 文件名称 / File Name   : IDfuiSessionActivity.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 为 IDfuiAuthService 提供 RecordActivity 操作，调用范围由 IDfuiSessionActivity 限定。
//                          Provides RecordActivity operations for IDfuiAuthService through IDfuiSessionActivity.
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
/// 在 AuthService 中隔离 IDfuiSessionActivity 的身份验证和会话权限。
/// <para>Reports deliberate operator input to the built-in inactivity policy.</para>
/// </summary>
public interface IDfuiSessionActivity
{
    /// <summary>
    /// 为 IDfuiSessionActivity 约定 Record Activity 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the record activity operation for identity and session permissions within IDfuiSessionActivity.</para>
    /// </summary>
    void RecordActivity();
}
