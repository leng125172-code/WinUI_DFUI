using System.Text.Json;

namespace WinUI.DFUI.Gallery.Models;

public static class GalleryParameterCode
{
    public static IReadOnlyList<string> LabelKeys { get; } = Array.AsReadOnly(new[]
    {
        "Cycle", "Pressure", "Mode", "Manual", "Auto", "Inspection", "Serial", "ReadOnly", "UnknownDevice",
        "NoPermission", "WrongDevice", "Conflict", "InvalidField", "Maintenance", "ConfirmationLost"
    }.Select(k => "LabParameter" + k).ToArray());

    public static string CSharp(Func<string,string> text)
    {
        using var stream = typeof(GalleryParameterCode).Assembly.GetManifestResourceStream("Dfui.Gallery.ParameterAdapter.cs")
            ?? throw new InvalidOperationException("Missing shared parameter adapter source.");
        using var reader = new StreamReader(stream);
        string adapter = reader.ReadToEnd().Replace("namespace WinUI.DFUI.Gallery.Samples.Parameters;", "namespace DfuiParameterExample;", StringComparison.Ordinal);
        string labels = string.Join(",\n", LabelKeys.Select(k => "        [" + JsonSerializer.Serialize(k) + "] = " + JsonSerializer.Serialize(text(k))));
        return "using System;\nusing System.IO;\nusing System.Linq;\nusing System.Collections.Generic;\nusing System.Threading;\nusing System.Threading.Tasks;\nusing Microsoft.Extensions.DependencyInjection;\nusing WinUI.DFUI.Controls;\n" + adapter + "\n" +
            "public static class ParameterExample\n{\n    private static readonly IReadOnlyDictionary<string,string> Labels = new Dictionary<string,string>\n    {\n" + labels + "\n    };\n" +
            "    // The caller owns the returned session. Dispose it when removing the preview.\n" +
            "    public static async Task<(IndustrialParameterEditor Editor, DfuiParameterEditSession Session)> CreateAsync(IServiceProvider services, CancellationToken token = default)\n    {\n" +
            "        var auth = services.GetRequiredService<IDfuiAuthService>();\n        var authorization = services.GetRequiredService<IDfuiAuthorizationService>();\n" +
            "        var session = new DfuiParameterEditSession(new DemoParameterAdapter(authorization, auth, key => Labels[key]), \"SIM-LINE-A\",\n            () => authorization.IsAuthorized(DfuiRole.Engineer, \"Parameters.Write\"), () => auth.CurrentSession?.Account ?? \"\");\n" +
            "        var editor = new IndustrialParameterEditor { Session = session };\n        session.SetActive(true);\n        try { await session.ReadAsync().WaitAsync(token); return (editor, session); }\n        catch { session.Dispose(); throw; }\n    }\n}\n";
    }
}
