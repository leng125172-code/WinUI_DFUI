using System.Globalization;

namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryServiceNumber
{
    internal static bool IsRequired(string action) => action is "WriteOptions" or "SqliteBenchmark";
    internal static (int Minimum, int Maximum) Bounds(string action) => action switch
    {
        "WriteOptions" => (1, 3600),
        "SqliteBenchmark" => (100, 200000),
        _ => throw new ArgumentException("This action has no integer input.", nameof(action))
    };
    internal static bool TryRead(string action, string text, CultureInfo culture, out int count)
    {
        count = 0;
        return double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double value)
            && TryGetCount(action, value, out count);
    }
    internal static bool TryGetCount(string action, double value, out int count)
    {
        count = 0;
        if (!IsRequired(action)) return false;
        var (minimum, maximum) = Bounds(action);
        if (!double.IsFinite(value) || value != Math.Truncate(value) || value < minimum || value > maximum) return false;
        count = (int)value;
        return true;
    }
}
