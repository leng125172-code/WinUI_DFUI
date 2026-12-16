using System.Globalization;
using System.Reflection;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Localization;

/// <summary>A language for which the application has an embedded RESW catalog.</summary>
public sealed class DfuiLanguage(string tag, string nativeName)
{
    public string Tag { get; } = tag;
    public string NativeName { get; } = nativeName;
}

/// <summary>Discovers application languages and selects the language used by WinUI resources.</summary>
public interface IDfuiLanguageService
{
    IReadOnlyList<DfuiLanguage> AvailableLanguages { get; }
    string CurrentLanguage { get; }
    event EventHandler<string>? LanguageChanged;
    void SetLanguage(string tag);
}

internal sealed class DfuiLanguageService : IDfuiLanguageService
{
    private readonly string _preferenceFile;

    public DfuiLanguageService(Assembly assembly, string resourcePrefix, string preferenceFile, string? startupOverride)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcePrefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(preferenceFile);
        _preferenceFile = Path.GetFullPath(preferenceFile);
        AvailableLanguages = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(resourcePrefix, StringComparison.Ordinal)
                && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .Select(name => name[resourcePrefix.Length..^5])
            .Select(tag => TryCulture(tag))
            .Where(culture => culture is not null)
            .Select(culture => new DfuiLanguage(culture!.Name, culture.NativeName))
            .DistinctBy(language => language.Tag, StringComparer.OrdinalIgnoreCase)
            .OrderBy(language => language.Tag, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (AvailableLanguages.Count == 0)
            throw new InvalidOperationException($"No RESW language resources match '{resourcePrefix}' in {assembly.GetName().Name}.");

        if (startupOverride is not null && Match(startupOverride) is null)
            throw new ArgumentException("The requested startup language has no registered RESW resources.", nameof(startupOverride));
        string? preferred = startupOverride ?? ReadPreference() ?? ApplicationLanguages.PrimaryLanguageOverride;
        CurrentLanguage = Match(preferred) ?? Match(CultureInfo.CurrentUICulture.Name)
            ?? Match("en-US") ?? AvailableLanguages[0].Tag;
        ApplicationLanguages.PrimaryLanguageOverride = CurrentLanguage;
    }

    public IReadOnlyList<DfuiLanguage> AvailableLanguages { get; }
    public string CurrentLanguage { get; private set; }
    public event EventHandler<string>? LanguageChanged;

    public void SetLanguage(string tag)
    {
        string selected = AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag, tag, StringComparison.OrdinalIgnoreCase))?.Tag
            ?? throw new ArgumentException("The requested language has no registered RESW resources.", nameof(tag));
        if (string.Equals(CurrentLanguage, selected, StringComparison.OrdinalIgnoreCase)) return;
        string previous = ApplicationLanguages.PrimaryLanguageOverride;
        ApplicationLanguages.PrimaryLanguageOverride = selected;
        try
        {
            string directory = Path.GetDirectoryName(_preferenceFile)!;
            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, "." + Path.GetFileName(_preferenceFile) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, selected);
                File.Move(temporary, _preferenceFile, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        catch
        {
            ApplicationLanguages.PrimaryLanguageOverride = previous;
            throw;
        }
        CurrentLanguage = selected;
        LanguageChanged?.Invoke(this, selected);
    }

    private string? Match(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string? exact = AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag, tag, StringComparison.OrdinalIgnoreCase))?.Tag;
        if (exact is not null) return exact;
        string neutral = tag.Split('-')[0];
        return AvailableLanguages.FirstOrDefault(language =>
            string.Equals(language.Tag.Split('-')[0], neutral, StringComparison.OrdinalIgnoreCase))?.Tag;
    }

    private string? ReadPreference()
    {
        try { return File.Exists(_preferenceFile) ? File.ReadAllText(_preferenceFile).Trim() : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static CultureInfo? TryCulture(string tag)
    {
        try { return CultureInfo.GetCultureInfo(tag); }
        catch (CultureNotFoundException) { return null; }
    }
}
