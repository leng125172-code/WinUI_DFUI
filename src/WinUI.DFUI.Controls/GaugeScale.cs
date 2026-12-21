// ============================================================================
// 文件名称 / File Name   : GaugeScale.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 GaugeScale 的仪表量程与刻度。
//                          Coordinates gauge ranges and ticks for GaugeScale in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 GaugeScale。
//                          Map view data and interaction results to GaugeScale.
// 关键约束 / Constraints : 换算显示位置前核对量程边界，避免零跨度。
//                          Check the range before projecting a value onto a scale.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;

namespace WinUI.DFUI.Controls;

internal static class GaugeScale
{
    internal static GaugeReading Read(double value, double minimum, double maximum, double warning, double fault)
    {
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum >= maximum) return new(GaugeCondition.InvalidRange, false, false, 0, 0, 0);
        bool Threshold(double threshold) => double.IsNaN(threshold) || double.IsFinite(threshold) && threshold >= minimum && threshold <= maximum;
        if (!Threshold(warning) || !Threshold(fault) || (!double.IsNaN(warning) && !double.IsNaN(fault) && warning > fault)) return new(GaugeCondition.InvalidThresholds, false, false, 0, 0, 0);
        double normalEnd = !double.IsNaN(warning) ? Normalize(warning, minimum, maximum) : !double.IsNaN(fault) ? Normalize(fault, minimum, maximum) : 1;
        double warningEnd = double.IsNaN(fault) ? 1 : Normalize(fault, minimum, maximum);
        if (!double.IsFinite(value)) return new(GaugeCondition.NoReading, true, false, 0, normalEnd, warningEnd);
        var condition = value < minimum ? GaugeCondition.BelowRange : value > maximum ? GaugeCondition.AboveRange
            : !double.IsNaN(fault) && value >= fault ? GaugeCondition.Fault
            : !double.IsNaN(warning) && value >= warning ? GaugeCondition.Warning : GaugeCondition.Normal;
        return new(condition, true, true, Normalize(value, minimum, maximum), normalEnd, warningEnd);
    }

    internal static double Normalize(double value, double minimum, double maximum)
    {
        if (value <= minimum) return 0;
        if (value >= maximum) return 1;
        double span = maximum - minimum;
        // Scaling only the overflowing-span case preserves subnormal and narrow same-sign ranges.
        return Math.Clamp(double.IsFinite(span) ? (value - minimum) / span : (value / 2 - minimum / 2) / (maximum / 2 - minimum / 2), 0, 1);
    }

    internal static bool ValidFormat(string? format)
    {
        if (string.IsNullOrEmpty(format) || format.Length > 3) return false;
        char kind = char.ToUpperInvariant(format[0]);
        if (kind == 'R') return format.Length == 1;
        if (kind is not ('G' or 'F' or 'N' or 'E')) return false;
        if (format.Length == 1) return true;
        return format[1..].All(c => c is >= '0' and <= '9') && int.TryParse(format[1..], NumberStyles.None, CultureInfo.InvariantCulture, out int precision) && precision <= 17;
    }

    internal static GaugeArc? Arc(double from, double to, double width, double height, double thickness)
    {
        if (!double.IsFinite(from) || !double.IsFinite(to) || from < 0 || to > 1 || from >= to || !Dimensions(width, height, thickness)) return null;
        double radius = Math.Min(width, height) / 2 - thickness / 2 - 4;
        if (radius <= 0) return null;
        var start = Polar(from, radius, width / 2, height / 2);
        var end = Polar(to, radius, width / 2, height / 2);
        return new(start.X, start.Y, end.X, end.Y, radius, (to - from) * 270 > 180);
    }
    internal static (double X, double Y) Polar(double fraction, double radius, double centerX, double centerY)
    {
        double radians = (135 + fraction * 270) * Math.PI / 180;
        return (centerX + radius * Math.Cos(radians), centerY + radius * Math.Sin(radians));
    }
    internal static GaugeTank? Tank(double fraction, double width, double height, double thickness)
    {
        if (!double.IsFinite(fraction) || fraction < 0 || fraction > 1 || !Dimensions(width, height, thickness)) return null;
        double tankWidth = Math.Min(48, width - 2 * thickness - 24), tankHeight = height - 78;
        if (tankWidth <= 0 || tankHeight <= 0) return null;
        double x = (width - tankWidth - thickness - 8) / 2, y = 4;
        double fillHeight = tankHeight * fraction;
        return new(x, y, tankWidth, tankHeight, y + tankHeight - fillHeight, fillHeight, y + tankHeight * (1 - fraction), x + tankWidth + 8 + thickness / 2);
    }
    private static bool Dimensions(double width, double height, double thickness) => double.IsFinite(width) && double.IsFinite(height) && double.IsFinite(thickness) && width > 0 && height > 0 && thickness > 0;
}
