// ============================================================================
// 文件名称 / File Name   : GallerySession.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 复用窗口调度器刷新模拟页 / Refresh simulation snapshots on the window dispatcher
//                          2026-12-29 Codex 关联宿主内的模拟设备读数 / Share session readings within one simulation Host
// 功能说明 / Description : 在 Gallery 中组织 GallerySession 的会话所有权。
//                          Coordinates session ownership for GallerySession in Gallery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySession。
//                          Map view data and interaction results to GallerySession.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Gallery.Communication;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery;

/// <summary>
/// 在 Gallery 中组织 GallerySession 的会话所有权。
/// <para>Coordinates session ownership for GallerySession in Gallery.</para>
/// </summary>
public sealed class GallerySession
{
    private static readonly IReadOnlyDictionary<string, string> English = Read("en-US"), Chinese = Read("zh-CN");
    internal GallerySimulationReadings Simulation { get; init; } = new();
    internal IDfuiDispatcher? Dispatcher { get; init; }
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
