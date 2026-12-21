// ============================================================================
// 文件名称 / File Name   : DfuiThemeResources.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ThemeResources 中的窗口主题与资源。
//                          Handles window theme resources in ThemeResources.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 ThemeResources 的数据边界。
//                          Coordinates data exchanged with ThemeResources in Hosting.
// 关键约束 / Constraints : 主题资源由所属窗口解析，不能缓存其他窗口的画刷。
//                          Resolve brushes in the owning window rather than sharing theme state across windows.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 ThemeResources 中的窗口主题与资源。
/// <para>Resolves DFUI theme brushes respecting a <see cref="FrameworkElement"/>'s <see cref="FrameworkElement.ActualTheme"/> (including per-window Light/Dark overrides and Windows High Contrast).</para>
/// </summary>
public static class DfuiThemeResources
{
    private static readonly AccessibilitySettings Accessibility = new();
    internal static bool IsHighContrast => Accessibility.HighContrast;

    /// <summary>
    /// DfuiThemeResources 处理 Get Brush 时使用 ThrowIfNullOrEmpty，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrEmpty in the DfuiThemeResources path for get brush.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <param name="key">传给 TryFindInDictionary 的 string 输入。不可为空。 / string input to TryFindInDictionary. Required.</param>
    /// <returns>可用时返回 Brush，否则为空。 / A Brush when available, otherwise null.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static Brush? GetBrush(FrameworkElement element, string key)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentException.ThrowIfNullOrEmpty(key);

        string themeKey = Accessibility.HighContrast
            ? "HighContrast"
            : element.ActualTheme == ElementTheme.Dark
                ? "Dark"
                : "Light";

        if (TryFindInDictionary(element.Resources, themeKey, key, out var localBrush))
            return localBrush;

        if (Application.Current?.Resources is { } appResources &&
            TryFindInDictionary(appResources, themeKey, key, out var appBrush))
            return appBrush;

        return null;
    }

    private static bool TryFindInDictionary(ResourceDictionary dict, string themeKey, string key, out Brush? brush)
    {
        if (dict.ThemeDictionaries.TryGetValue(themeKey, out var themeObj) &&
            themeObj is ResourceDictionary themeDict &&
            themeDict.TryGetValue(key, out var val) &&
            val is Brush found)
        {
            brush = found;
            return true;
        }

        for (int i = dict.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            if (TryFindInDictionary(dict.MergedDictionaries[i], themeKey, key, out brush))
                return true;
        }

        if (themeKey != "Default" &&
            dict.ThemeDictionaries.TryGetValue("Default", out var defObj) &&
            defObj is ResourceDictionary defDict &&
            defDict.TryGetValue(key, out var defVal) &&
            defVal is Brush defBrush)
        {
            brush = defBrush;
            return true;
        }

        if (dict.TryGetValue(key, out var direct) && direct is Brush directBrush)
        {
            brush = directBrush;
            return true;
        }

        brush = null;
        return false;
    }
}
