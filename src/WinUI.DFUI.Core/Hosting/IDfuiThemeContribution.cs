// ============================================================================
// 文件名称 / File Name   : IDfuiThemeContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiThemeService.cs 拆分 / Extracted from IDfuiThemeService.cs
// 功能说明 / Description : 为 IDfuiThemeService 提供 ApplyResources 操作，调用范围由 IDfuiThemeContribution 限定。
//                          Provides ApplyResources operations for IDfuiThemeService through IDfuiThemeContribution.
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
/// 在 ThemeService 中隔离 IDfuiThemeContribution 的窗口主题与资源。
/// <para>Applies an optional module's application resources and accent on the UI thread.</para>
/// </summary>
public interface IDfuiThemeContribution
{
    /// <summary>
    /// 为 IDfuiThemeContribution 约定 Apply Resources 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Initializes resources or updates their accent. Repeat calls must be safe.</para>
    /// </summary>
    /// <param name="resources">传给 ApplyResources 的 ResourceDictionary 输入。 / ResourceDictionary input to ApplyResources.</param>
    /// <param name="accent">传给 ApplyResources 的 Color 输入。 / Color input to ApplyResources.</param>
    void ApplyResources(ResourceDictionary resources, Color accent);
}
