using System.Security;
using System.Text.Json;
using System.Xml.Linq;

namespace WinUI.DFUI.Gallery.Models;

internal static class GallerySecurityCode
{
    internal static IReadOnlyList<string> Roles { get; } = Array.AsReadOnly<string>(["Operator", "Engineer", "Administrator"]);
    internal static IReadOnlyList<string> Modes { get; } = Array.AsReadOnly<string>(["Disable", "Collapse"]);
    internal static IReadOnlyList<string> ReviewStatuses { get; } = Array.AsReadOnly<string>(
        ["Approved", "Denied", "Dismissed", "QueueFull", "WindowClosed", "SessionChanged", "Unavailable", "AuditFailed", "LockedOut"]);

    private static void Validate(string role, string mode)
    {
        if (!Roles.Contains(role)) throw new ArgumentOutOfRangeException(nameof(role));
        if (!Modes.Contains(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
    }
    internal static string AccessXaml(string label, string role, bool permission, string mode, bool disabled)
    {
        Validate(role, mode);
        return "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\"" +
            ">\n  <Button x:Name=\"Protected\"" + (disabled ? " IsEnabled=\"False\"" : "") + " Content=\"" + SecurityElement.Escape(label) +
            "\" c:Access.RequiredRole=\"" + role + "\"" + (permission ? " c:Access.RequiredPermission=\"Parameters.Write\"" : "") +
            " c:Access.UnauthorizedMode=\"" + mode + "\" AutomationProperties.AutomationId=\"GalleryProtectedAction\"/>\n</Grid>";
    }
    internal static string AccessLoaderXaml(string markup)
    {
        var root = XElement.Parse(markup);
        foreach (var attribute in root.Descendants().Attributes().Where(a => a.Name.NamespaceName == "using:WinUI.DFUI.Controls"
                     && a.Name.LocalName.StartsWith("Access.", StringComparison.Ordinal)).ToArray()) attribute.Remove();
        return root.ToString();
    }
    internal static string AccessCSharp(string markup, string role, bool permission, string mode)
    {
        Validate(role, mode);
        return "using System;\nusing Microsoft.Extensions.DependencyInjection;\nusing Microsoft.UI.Xaml.Markup;\nusing WinUI.DFUI.Controls;\nusing WinUI.DFUI.Security;\n\n" +
            "// Before building the host, register your IDfuiAuthenticator and grant\n// Parameters.Write to Engineer (and higher roles) with DfuiAuthorizationOptions.\n" +
            "// Attach the hosting window through DfuiHostLifecycle so Access resolves its services.\n" +
            "// The XAML tab is for compiled page markup. Dynamic loading uses the public setters.\n" +
            "var sample = (Microsoft.UI.Xaml.Controls.Grid)XamlReader.Load(\n    \"\"\"\n" + AccessLoaderXaml(markup) + "\n\"\"\");\n" +
            "var action = sample.FindName(\"Protected\") as Microsoft.UI.Xaml.Controls.Button\n    ?? throw new InvalidOperationException(\"Missing protected action.\");\n" +
            "Access.SetRequiredRole(action, DfuiRole." + role + ");\nAccess.SetRequiredPermission(action, " + (permission ? "\"Parameters.Write\"" : "null") + ");\nAccess.SetUnauthorizedMode(action, DfuiUnauthorizedMode." + mode + ");\n" +
            "action.Click += (_, _) =>\n{\n    if (!services.GetRequiredService<IDfuiAuthorizationService>().IsAuthorized(DfuiRole." + role + ", " +
            (permission ? "\"Parameters.Write\"" : "null") + ")) return;\n    // Perform the protected operation only after this authorization check.\n};\n";
    }
    internal static string ReviewCSharp(string title, string message) =>
        "using Microsoft.Extensions.DependencyInjection;\nusing WinUI.DFUI.Security;\n\n" + GalleryWindowCode.Context +
        "var result = await services.GetRequiredService<IDfuiReAuthService>().VerifyAsync(window.WindowId,\n    new() { Title = " + JsonSerializer.Serialize(title) +
        ", Message = " + JsonSerializer.Serialize(message) + ", Action = \"Gallery.Review\", Target = \"Gallery\", RequiredRole = DfuiRole.Engineer }, cancellationToken);\n" +
        "// Only Approved permits the reviewed operation; the active operator is unchanged.\n";
    internal static string ReviewResult(Func<string, string> text, string status, string? account, string? reviewer)
    {
        if (!ReviewStatuses.Contains(status)) throw new ArgumentOutOfRangeException(nameof(status));
        var parts = new List<string> { text("Review" + status) };
        if (!string.IsNullOrWhiteSpace(account)) parts.Add(string.Format(text("ReviewOperator"), account));
        if (!string.IsNullOrWhiteSpace(reviewer)) parts.Add(string.Format(text("ReviewReviewer"), reviewer));
        return string.Join(" / ", parts);
    }
}
