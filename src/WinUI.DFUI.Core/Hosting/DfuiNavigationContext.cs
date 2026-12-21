// ============================================================================
// 文件名称 / File Name   : DfuiNavigationContext.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNavigationService.cs 拆分 / Extracted from IDfuiNavigationService.cs
// 功能说明 / Description : 将 Key, Parameter, SelectionKey, Mode 等关联数据传给 IDfuiNavigationService，保持同一份上下文。
//                          Groups Key, Parameter, SelectionKey, Mode in a single DfuiNavigationContext context for IDfuiNavigationService.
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
/// <para>The active route and in-memory parameter for one Frame entry.</para>
/// </summary>
/// <param name="Key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="Parameter">本次调用的 Parameter 输入，按 object? 约定处理。 / object? input for parameter in this operation.</param>
/// <param name="SelectionKey">页面或菜单选中项的稳定标识，可跨语言切换保留。 / Stable selection identifier that survives a language change.</param>
/// <param name="Mode">本次调用的 Mode 输入，按 NavigationMode 约定处理。 / NavigationMode input for mode in this operation.</param>
/// <param name="Navigation">处理页面切换和返回路径的导航入口。 / Navigation entry point managing page changes and history.</param>
public sealed record DfuiNavigationContext(string Key, object? Parameter, string SelectionKey, NavigationMode Mode, IDfuiNavigationService Navigation);
