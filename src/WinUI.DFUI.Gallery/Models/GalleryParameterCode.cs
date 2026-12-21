// ============================================================================
// 文件名称 / File Name   : GalleryParameterCode.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryParameterCode 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryParameterCode in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryParameterCode。
//                          Map view data and interaction results to GalleryParameterCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryParameterCode 的代码展示与格式处理。
/// <para>Coordinates source presentation for GalleryParameterCode in Models.</para>
/// </summary>
public static class GalleryParameterCode
{
    /// <summary>
    /// 供 GalleryParameterCode 处理代码展示与格式处理时使用的 LabelKeys，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries label keys as IReadOnlyList&lt;string&gt; for source presentation in GalleryParameterCode.</para>
    /// </summary>
    public static IReadOnlyList<string> LabelKeys { get; } = Array.AsReadOnly(new[]
    {
        "Cycle", "Pressure", "Mode", "Manual", "Auto", "Inspection", "Serial", "ReadOnly", "UnknownDevice",
        "NoPermission", "WrongDevice", "Conflict", "InvalidField", "Maintenance", "ConfirmationLost"
    }.Select(k => "LabParameter" + k).ToArray());

    /// <summary>
    /// GalleryParameterCode 处理 CSharp 时使用 GetManifestResourceStream，结果受本次调用上下文约束。
    /// <para>Uses GetManifestResourceStream in the GalleryParameterCode path for csharp.</para>
    /// </summary>
    /// <param name="text">本次调用使用的 text 委托，由调用方提供。 / Caller-provided delegate for text.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of csharp.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 CSharp 所要求的操作。 / The current state prevents completion of csharp.</exception>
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
