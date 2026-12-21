// ============================================================================
// 文件名称 / File Name   : AppText.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 AppText 的界面文本与格式化。
//                          Coordinates UI text and formatting for AppText in DFUI_APP_NAMESPACE.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 AppText。
//                          Map view data and interaction results to AppText.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;

namespace DFUI_APP_NAMESPACE;

internal static class AppText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    /// <summary>
    /// AppText 处理 Get 时使用 StartsWith，结果受本次调用上下文约束。
    /// <para>Uses StartsWith in the AppText path for get.</para>
    /// </summary>
    /// <param name="key">传给 Get 的 string 输入。 / string input to Get.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    public static string Get(string key) =>
        (CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese.Value : English.Value)[key];
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(AppText).Assembly.GetManifestResourceStream("DFUI_APP_NAMESPACE." + language + ".resw")
            ?? throw new InvalidOperationException("Application string catalog missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
}
