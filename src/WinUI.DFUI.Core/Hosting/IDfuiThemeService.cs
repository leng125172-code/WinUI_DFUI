// ============================================================================
// 文件名称 / File Name   : IDfuiThemeService.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ThemeService 中的窗口主题与资源。
//                          Handles window theme resources in ThemeService.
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
/// <para>Global theme &amp; accent service registered in <see cref="Microsoft.Extensions.Hosting.IHost"/>. Automatically initializes DFUI resources, binds windows (including native TitleBar caption contrast), applies an application accent palette, and lets pages inherit the theme from their window.</para>
/// </summary>
public interface IDfuiThemeService
{
    /// <summary>
    /// 供 IDfuiThemeService 处理窗口主题与资源时使用的 CurrentMode，按 DfuiThemeMode 契约传递。
    /// <para>Carries current mode as DfuiThemeMode for window theme resources in IDfuiThemeService.</para>
    /// </summary>
    DfuiThemeMode CurrentMode { get; }
    /// <summary>
    /// 当前实际生效的主题，用于选择控件资源。
    /// <para>Effective theme used to resolve control resources.</para>
    /// </summary>
    ElementTheme ActualTheme { get; }
    /// <summary>
    /// 供 IDfuiThemeService 处理窗口主题与资源时使用的 AccentColor，按 Color 契约传递。
    /// <para>Carries accent color as Color for window theme resources in IDfuiThemeService.</para>
    /// </summary>
    Color AccentColor { get; }
    /// <summary>
    /// 在 IDfuiThemeService 的 Theme Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiThemeService subscribers of Theme Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<ElementTheme>? ThemeChanged;
    /// <summary>
    /// 在 IDfuiThemeService 的 Accent Color Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiThemeService subscribers of Accent Color Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<Color>? AccentColorChanged;

    /// <summary>
    /// 为 IDfuiThemeService 约定 Ensure Resources Loaded 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Loads standard WinUI resources and any registered theme contributions into the application. Safe to call multiple times (idempotent) from <c>OnLaunched</c> or UI thread.</para>
    /// </summary>
    /// <param name="application">传给 EnsureResourcesLoaded 的 Application? 输入。省略时为 <c>null</c>。 / Application? input to EnsureResourcesLoaded. Defaults to <c>null</c>.</param>
    void EnsureResourcesLoaded(Application? application = null);

    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Attaches a WinUI <see cref="Window"/> so theme mode, accent color, and native TitleBar caption colors are initialized and synchronized automatically.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。省略时为 <c>null</c>。 / Root that bounds the lookup. Defaults to <c>null</c>.</param>
    void AttachWindow(Window window, FrameworkElement? root = null);

    /// <summary>
    /// 为 IDfuiThemeService 约定 Detach Window 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Detaches a closed window and its original XAML root.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。省略时为 <c>null</c>。 / Root that bounds the lookup. Defaults to <c>null</c>.</param>
    void DetachWindow(Window window, FrameworkElement? root = null) { }

    /// <summary>
    /// 为 IDfuiThemeService 约定 Register Element 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Registers any <see cref="FrameworkElement"/> (such as a DI-injected <see cref="Page"/> or <see cref="UserControl"/>) to immediately receive and track global theme changes without holding strong references.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
    void RegisterElement(FrameworkElement element);

    /// <summary>
    /// 为 IDfuiThemeService 约定 Set Theme 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Changes the theme on the attached UI thread once the application is initialized.</para>
    /// </summary>
    /// <param name="mode">传给 SetTheme 的 DfuiThemeMode 输入。 / DfuiThemeMode input to SetTheme.</param>
    void SetTheme(DfuiThemeMode mode);

    /// <summary>
    /// 为 IDfuiThemeService 约定 Set Accent Color 的调用边界，依据窗口主题与资源的当前状态处理。
    /// <para>Changes the application accent on the attached UI thread.</para>
    /// </summary>
    /// <param name="accentColor">传给 SetAccentColor 的 Color 输入。 / Color input to SetAccentColor.</param>
    void SetAccentColor(Color accentColor);
}
