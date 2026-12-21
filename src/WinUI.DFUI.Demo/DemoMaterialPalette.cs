// ============================================================================
// 文件名称 / File Name   : DemoMaterialPalette.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-14
// 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoMaterialPalette 的主题材质。
//                          Coordinates theme materials for DemoMaterialPalette in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-14
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoMaterialPalette。
//                          Map view data and interaction results to DemoMaterialPalette.
// 关键约束 / Constraints : 切换主题后不能复用旧主题的颜色。
//                          Do not reuse colors from a previous theme.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Demo;

/// <summary>Adjusts the Demo's existing surface brushes while a window material is active.</summary>
internal sealed class DemoMaterialPalette
{
    private static readonly (string Key, byte LightAlpha, byte DarkAlpha)[] Surfaces =
    [
        ("DfCanvas", 0x00, 0x00),
        ("DfSurface", 0xC8, 0xF4),
        ("DfSubtleSurface", 0xB8, 0xF0),
        ("DfCardHover", 0xD0, 0xF4),
        ("DfCardPressed", 0xDC, 0xF6),
        ("DfRailTools", 0xA8, 0xD8),
        ("DfRailSelection", 0xD0, 0xF4),
        ("DfTagSurface", 0xC8, 0xF4),
        ("DfRoundBg", 0xD0, 0xF4)
    ];

    private readonly Dictionary<SolidColorBrush, Color> _originalColors = new(ReferenceEqualityComparer.Instance);

    internal void Apply(FrameworkElement root, bool materialActive)
    {
        if (!materialActive)
        {
            Restore();
            return;
        }

        var dark = root.ActualTheme == ElementTheme.Dark;
        foreach (var (key, lightAlpha, darkAlpha) in Surfaces)
        {
            if (DfuiThemeResources.GetBrush(root, key) is not SolidColorBrush brush)
                continue;
            if (!_originalColors.TryGetValue(brush, out var original))
            {
                original = brush.Color;
                _originalColors.Add(brush, original);
            }

            brush.Color = Color.FromArgb(dark ? darkAlpha : lightAlpha, original.R, original.G, original.B);
        }
    }

    internal void Restore()
    {
        foreach (var (brush, original) in _originalColors)
            brush.Color = original;
        _originalColors.Clear();
    }
}
