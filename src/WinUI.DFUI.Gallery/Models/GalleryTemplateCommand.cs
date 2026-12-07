using System.Text.RegularExpressions;

namespace WinUI.DFUI.Gallery.Models;

internal enum GalleryTemplate { App, Workbench }

/// <summary>Produces a reviewable PowerShell command; never invokes the template engine.</summary>
internal sealed record GalleryTemplateCommand(
    GalleryTemplate Template = GalleryTemplate.App, string Name = "MyApp", string Version = "2.1.0",
    bool WithSqlite = false, bool WithHmi = false, bool DemoAuth = false, bool WithAuth = true)
{
    internal const string TemplatePackageVersion = "2.1.0";
    internal static bool WorkbenchAvailable => true;
    internal bool IsAvailable => Template == GalleryTemplate.App || WorkbenchAvailable;
    // Distributed as a package bundle; do not assume the package exists on nuget.org.
    // Library overrides must not switch to an older template without workbench support.
    internal string InstallCommand { get { Validate(); return "dotnet new install \".\\packages\\WinUI.DFUI.Templates." + TemplatePackageVersion + ".nupkg\""; } }
    internal string CreateCommand
    {
        get
        {
            Validate();
            string command = "dotnet new " + (Template == GalleryTemplate.App ? "dfui-app" : "dfui-workbench") + " -n " + Name + " -o " + Name + " --dfui-version " + Version;
            if (WithSqlite) command += " --with-sqlite";
            if (WithHmi) command += " --with-hmi";
            if (Template == GalleryTemplate.App && DemoAuth) command += " --demo-auth";
            if (Template == GalleryTemplate.Workbench) command += " --with-auth " + (WithAuth ? "true" : "false");
            return command;
        }
    }
    private void Validate()
    {
        if (!Enum.IsDefined(Template)) throw new ArgumentOutOfRangeException(nameof(Template));
        if (Name is null || Name.Length > 80 || !Regex.IsMatch(Name, @"\A[A-Za-z_][A-Za-z0-9_.-]*\z", RegexOptions.CultureInvariant))
            throw new ArgumentException("Invalid project name.", nameof(Name));
        if (Version is null || Version.Length > 128 || !Regex.IsMatch(Version, @"\A[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?\z", RegexOptions.CultureInvariant))
            throw new ArgumentException("Invalid package version.", nameof(Version));
    }
}
