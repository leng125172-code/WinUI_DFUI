// ============================================================================
// 文件名称 / File Name   : GalleryTemplateCommand.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryTemplateCommand 的命令执行与状态回报。
//                          Coordinates command execution and status for GalleryTemplateCommand in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTemplateCommand。
//                          Map view data and interaction results to GalleryTemplateCommand.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.RegularExpressions;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>Produces a reviewable PowerShell command; never invokes the template engine.</summary>
internal sealed record GalleryTemplateCommand(
    GalleryTemplate Template = GalleryTemplate.App, string Name = "MyApp", string Version = "2.2.0",
    bool WithSqlite = false, bool WithHmi = false, bool DemoAuth = false, bool WithAuth = true)
{
    internal const string TemplatePackageVersion = "2.2.0";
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
