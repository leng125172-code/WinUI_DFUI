// ============================================================================
// 文件名称 / File Name   : DfuiNavigationOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNavigationService.cs 拆分 / Extracted from IDfuiNavigationService.cs
// 功能说明 / Description : 将 ResetHistory, SelectionKey 等关联数据传给 IDfuiNavigationService，保持同一份上下文。
//                          Groups ResetHistory, SelectionKey in a single DfuiNavigationOptions context for IDfuiNavigationService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 NavigationService 的数据边界。
//                          Coordinates data exchanged with NavigationService in Hosting.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 将 NavigationService 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related NavigationService fields together for a single invocation.</para>
/// </summary>
/// <param name="ResetHistory">决定导航后是否保留原有返回路径。省略时为 <c>false</c>。 / Whether navigation should clear the existing back stack. Defaults to <c>false</c>.</param>
/// <param name="SelectionKey">页面或菜单选中项的稳定标识，可跨语言切换保留。省略时为 <c>null</c>。 / Stable selection identifier that survives a language change. Defaults to <c>null</c>.</param>
public sealed record DfuiNavigationOptions(bool ResetHistory = false, string? SelectionKey = null);
