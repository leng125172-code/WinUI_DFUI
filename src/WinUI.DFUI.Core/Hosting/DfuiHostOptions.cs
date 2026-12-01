using Windows.UI;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Configuration options for a WinUI.DFUI hosted desktop application.
/// </summary>
public sealed class DfuiHostOptions
{
    internal const string DefaultAppId = "WinUI.DFUI";
    private string? _appId;
    private string? _legacyApplicationName;

    /// <summary>
    /// Maximum duration to wait for <see cref="Microsoft.Extensions.Hosting.IHost.StopAsync"/> during window shutdown.
    /// </summary>
    public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Stable ASCII application identifier for storage, activation and logs.</summary>
    public string AppId
    {
        get => _appId ?? DefaultAppId;
        set
        {
            if (!IsValidAppId(value))
                throw new ArgumentException("AppId must be 1–100 ASCII letters, digits, dots, hyphens or underscores, and a valid Windows folder name.", nameof(value));
            _appId = value;
        }
    }

    /// <summary>Human-readable application name. May be localized.</summary>
    public string DisplayName { get; set; } = DefaultAppId;

    /// <summary>Compatibility alias that also preserves the data location of hosts configured before 1.3.</summary>
    [Obsolete("Use AppId for stable storage and DisplayName for UI labels.")]
    public string ApplicationName
    {
        get => DisplayName;
        set
        {
            _legacyApplicationName = value;
            DisplayName = value;
        }
    }

    internal bool HasExplicitAppId => _appId is not null;
    internal string? LegacyApplicationName => _legacyApplicationName;

    private static bool IsValidAppId(string? value)
    {
        if (value is not { Length: > 0 and <= 100 } || !char.IsAsciiLetterOrDigit(value[0])
            || value.EndsWith('.') || value.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('.' or '-' or '_')))
            return false;
        string firstSegment = value.Split('.', 2)[0].ToUpperInvariant();
        return firstSegment is not ("CON" or "PRN" or "AUX" or "NUL")
            && !(firstSegment.Length == 4 && firstSegment[3] is >= '0' and <= '9'
                && (firstSegment.StartsWith("COM", StringComparison.Ordinal) || firstSegment.StartsWith("LPT", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Initial global theme applied automatically to attached windows and DI-created pages.
    /// </summary>
    public DfuiThemeMode DefaultTheme { get; set; } = DfuiThemeMode.Light;

    /// <summary>
    /// Optional global accent color override applied across all DFUI controls and theme dictionaries.
    /// When null, the built-in Signal Yellow (#FFF044) is used.
    /// </summary>
    public Color? AccentColor { get; set; }

    /// <summary>
    /// Loads standard WinUI and registered theme resources before creating windows.
    /// </summary>
    public bool AutoLoadThemeResources { get; set; } = true;

    /// <summary>
    /// Optional idle timeout after which <see cref="IDfuiAuthService.Lock"/> is triggered automatically.
    /// Null disables automatic idle locking.
    /// </summary>
    public TimeSpan? IdleLockTimeout { get; set; }
}

/// <summary>
/// Built-in industrial accent color presets for quick global theming.
/// </summary>
public static class DfuiAccentPresets
{
    public static Color SignalYellow => Color.FromArgb(255, 255, 240, 68);
    public static Color SafetyOrange => Color.FromArgb(255, 255, 138, 28);
    public static Color ProtocolCyan => Color.FromArgb(255, 0, 217, 245);
    public static Color PrecisionGreen => Color.FromArgb(255, 34, 211, 122);
    public static Color CobaltBlue => Color.FromArgb(255, 76, 141, 255);
}
