using System.ComponentModel;
using System.Runtime.InteropServices;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Storage;

/// <summary>
/// Configuration options for the host data directory and local JSON preferences.
/// </summary>
public sealed class DfuiStorageOptions
{
    private const int NoPackageIdentity = 15700;
    private const int InsufficientBuffer = 122;
    private string _legacyFolderName = "";

    /// <summary>
    /// Root folder for local application configuration and SQLite database files.
    /// Defaults to the package LocalFolder, or <c>%LocalAppData%\&lt;AppId&gt;</c> for unpackaged apps.
    /// </summary>
    public string DataDirectory { get; set; } = "";

    /// <summary>
    /// Preserves the data folder of hosts configured before 1.3.
    /// </summary>
    [Obsolete("Set DfuiHostOptions.AppId, or use DataDirectory for a custom location.")]
    public string ApplicationFolderName
    {
        get => _legacyFolderName;
        set => _legacyFolderName = value;
    }

    public string ConfigFileName { get; set; } = "dfui-config.json";

    /// <summary>
    /// Automatically loads and saves theme mode, accent color, and UI layout preferences.
    /// </summary>
    public bool AutoPersistPreferences { get; set; } = true;

    /// <summary>Whether the preferences JSON may store the previous account identifier.</summary>
    public bool RememberLastSignedInAccount { get; set; } = true;

    /// <summary>Resolves the data path for the configured application identity.</summary>
    public string ResolveApplicationDataDirectory(DfuiHostOptions host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!string.IsNullOrWhiteSpace(DataDirectory))
            return Path.GetFullPath(DataDirectory);
        if (HasPackageIdentity())
            return Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        return host.HasExplicitAppId ? UnderLocalAppData(host.AppId) : ResolveDataDirectory(host.LegacyApplicationName ?? host.AppId);
    }

    public string ResolveDataDirectory(string fallbackAppName)
    {
        if (!string.IsNullOrWhiteSpace(DataDirectory))
            return Path.GetFullPath(DataDirectory);
        string folderSource = !string.IsNullOrWhiteSpace(_legacyFolderName) ? _legacyFolderName : fallbackAppName;
        string safeName = SanitizeFolderName(folderSource ?? "");
        return UnderLocalAppData(string.IsNullOrEmpty(safeName) ? DfuiHostOptions.DefaultAppId : safeName);
    }

    private static string UnderLocalAppData(string folder)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = AppContext.BaseDirectory;
        return Path.Combine(localAppData, folder);
    }

    private static bool HasPackageIdentity()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, nint.Zero) switch
        {
            InsufficientBuffer => true,
            NoPackageIdentity => false,
            var error => throw new Win32Exception(error)
        };
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, nint packageFullName);

    private static string SanitizeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars).Trim().Trim('.');
    }
}
