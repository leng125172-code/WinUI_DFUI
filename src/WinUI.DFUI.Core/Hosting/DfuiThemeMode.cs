// ============================================================================
// 文件名称 / File Name   : DfuiThemeMode.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiThemeService.cs 拆分 / Extracted from IDfuiThemeService.cs
// 功能说明 / Description : 处理 ThemeService 中的窗口主题与资源。
//                          Application theme mode selectable at startup or runtime.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 ThemeService 的数据边界。
//                          Coordinates data exchanged with ThemeService in Hosting.
// 关键约束 / Constraints : 主题资源由所属窗口解析，不能缓存其他窗口的画刷。
//                          Resolve brushes in the owning window rather than sharing theme state across windows.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Windows.Foundation;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 ThemeService 中的窗口主题与资源。
/// <para>Application theme mode selectable at startup or runtime.</para>
/// </summary>
public enum DfuiThemeMode
{
    /// <summary>跟随当前系统设置。 / Follow the system preference.</summary>
    System,
    /// <summary>使用浅色主题资源。 / Resolve light theme resources.</summary>
    Light,
    /// <summary>使用深色主题资源。 / Resolve dark theme resources.</summary>
    Dark
}
