using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery;

public sealed class GallerySession
{
    private static readonly IReadOnlyDictionary<string, string> English = Read("en-US"), Chinese = Read("zh-CN");
    internal IDfuiNavigationService? Navigation { get; set; }
    internal string Language { get; private set; } = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    internal event EventHandler? LanguageChanged;
    internal event EventHandler? AppearanceChanged;
    internal string Get(string key) => (Language == "zh-CN" ? Chinese : English)[key];
    internal static string SearchText(string key) => Chinese[key] + " " + English[key];
    internal void ToggleLanguage()
    {
        Language = Language == "zh-CN" ? "en-US" : "zh-CN";
        ApplicationLanguages.PrimaryLanguageOverride = Language;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
    internal void RefreshAppearance() => AppearanceChanged?.Invoke(this, EventArgs.Empty);
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(GallerySession).Assembly.GetManifestResourceStream("Dfui.Gallery." + language + ".resw")
            ?? throw new InvalidOperationException("Missing Gallery resources.");
        return XElement.Load(stream).Elements("data").ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")!.Value);
    }
}

// Deliberately isolated sample identities. Browsing the Gallery does not create a session.
public sealed class GalleryAuthenticator : IDfuiAuthenticator
{
    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DfuiRole? role = request.Identifier switch
        { "gallery-operator" => DfuiRole.Operator, "gallery-engineer" => DfuiRole.Engineer, "gallery-admin" => DfuiRole.Administrator, _ => null };
        return Task.FromResult(request.Kind == DfuiLoginKind.Password && request.SecretOrCode == "gallery" && role is { } value
            ? DfuiLoginResult.Success(new DfuiUserSession(request.Identifier, value.ToString(), value, "Gallery", DateTimeOffset.Now))
            : DfuiLoginResult.Failure("Gallery: gallery-operator / gallery-engineer / gallery-admin; gallery"));
    }
}
