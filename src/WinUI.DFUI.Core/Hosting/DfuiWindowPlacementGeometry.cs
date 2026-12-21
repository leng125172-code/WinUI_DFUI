// ============================================================================
// 文件名称 / File Name   : DfuiWindowPlacementGeometry.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowPlacement.cs 拆分 / Extracted from DfuiWindowPlacement.cs
// 功能说明 / Description : 处理 WindowPlacement 中的窗口位置恢复。
//                          Pure placement recovery for the currently available monitor work areas.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowPlacement 的数据边界。
//                          Coordinates data exchanged with WindowPlacement in Hosting.
// 关键约束 / Constraints : 恢复窗口时应考虑显示器变化和可用工作区。
//                          Account for monitor changes and available work area during restoration.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 WindowPlacement 中的窗口位置恢复。
/// <para>Pure placement recovery for the currently available monitor work areas.</para>
/// </summary>
public static class DfuiWindowPlacementGeometry
{
    /// <summary>
    /// DfuiWindowPlacementGeometry 处理 Clamp 时使用 Any，结果受本次调用上下文约束。
    /// <para>Chooses the greatest intersecting work area, or the nearest work-area center if a monitor has disappeared. Equal choices use the supplied monitor order. Shrinks oversized windows and keeps the entire restored rectangle in that work area.</para>
    /// </summary>
    /// <param name="placement">窗口的还原位置与尺寸，应用前需检查当前显示器工作区。不可为空。 / Window restore geometry to check against the current monitor work area. Required.</param>
    /// <param name="workAreas">本次处理使用的 workAreas 集合，调用期间保持内容稳定。不可为空。 / Input sequence for work areas. Keep it stable during the call. Required.</param>
    /// <returns>供调用方继续处理的 DfuiWindowPlacement 结果。 / DfuiWindowPlacement result for the caller of clamp.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>!placement.NormalBounds.IsValid</c>, <c>workAreas.Count == 0 || workAreas.Any(area =&gt; !area.IsValid)</c>。 / Rejected when a guard holds, including <c>!placement.NormalBounds.IsValid</c>, <c>workAreas.Count == 0 || workAreas.Any(area =&gt; !area.IsValid)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static DfuiWindowPlacement Clamp(DfuiWindowPlacement placement, IReadOnlyList<DfuiWindowBounds> workAreas)
    {
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(workAreas);
        if (!placement.NormalBounds.IsValid)
            throw new ArgumentException("The saved normal bounds must have a positive size.", nameof(placement));
        if (workAreas.Count == 0 || workAreas.Any(area => !area.IsValid))
            throw new ArgumentException("At least one valid monitor work area is required.", nameof(workAreas));
        var source = placement.NormalBounds;
        var selected = workAreas[0];
        long bestOverlap = -1;
        double bestDistance = double.PositiveInfinity;
        foreach (var area in workAreas)
        {
            // Promote before adding coordinates or multiplying dimensions: stored data may
            // contain int extremes even though real desktop work areas are much smaller.
            long width = Math.Max(0L, Math.Min((long)source.X + source.Width, (long)area.X + area.Width) - Math.Max(source.X, area.X));
            long height = Math.Max(0L, Math.Min((long)source.Y + source.Height, (long)area.Y + area.Height) - Math.Max(source.Y, area.Y));
            long overlap = width * height;
            double dx = source.X + source.Width / 2d - (area.X + area.Width / 2d);
            double dy = source.Y + source.Height / 2d - (area.Y + area.Height / 2d);
            double distance = dx * dx + dy * dy;
            if (overlap > bestOverlap || overlap == bestOverlap && distance < bestDistance)
            {
                bestOverlap = overlap;
                bestDistance = distance;
                selected = area;
            }
        }
        int restoredWidth = Math.Min(source.Width, selected.Width);
        int restoredHeight = Math.Min(source.Height, selected.Height);
        int x = checked((int)Math.Clamp((long)source.X, selected.X, (long)selected.X + selected.Width - restoredWidth));
        int y = checked((int)Math.Clamp((long)source.Y, selected.Y, (long)selected.Y + selected.Height - restoredHeight));
        return placement with { NormalBounds = new(x, y, restoredWidth, restoredHeight) };
    }
}
