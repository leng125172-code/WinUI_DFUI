namespace WinUI.DFUI.Hosting;

/// <summary>A window or monitor work-area rectangle in physical pixels.</summary>
public readonly record struct DfuiWindowBounds(int X, int Y, int Width, int Height)
{
    public bool IsValid => Width > 0 && Height > 0;
}

/// <summary>Normal restore bounds remain available when a window is maximized.</summary>
public sealed record DfuiWindowPlacement(DfuiWindowBounds NormalBounds, bool IsMaximized);

/// <summary>Pure placement recovery for the currently available monitor work areas.</summary>
public static class DfuiWindowPlacementGeometry
{
    /// <summary>Chooses the greatest intersecting work area, or the nearest work-area center
    /// if a monitor has disappeared. Equal choices use the supplied monitor order.
    /// Shrinks oversized windows and keeps the entire restored rectangle in that work area.</summary>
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
