// ============================================================================
// 文件名称 / File Name   : DemoText.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Localization
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Localization 中组织 DemoText 的界面文本与格式化。
//                          Coordinates UI text and formatting for DemoText in Localization.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoText。
//                          Map view data and interaction results to DemoText.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Demo.Localization;

internal static class DemoText
{
    private const string Prefix = "Dfui.Demo.";
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> Catalogs = new(ReadCatalogs);
    /// <summary>
    /// DemoText 处理 Get 时使用 TryGet，结果受本次调用上下文约束。
    /// <para>Uses TryGet in the DemoText path for get.</para>
    /// </summary>
    /// <param name="key">传给 KeyNotFoundException 的 string 输入。 / string input to KeyNotFoundException.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    /// <exception cref="System.Collections.Generic.KeyNotFoundException">当前状态无法完成 Get 所要求的操作。 / The current state prevents completion of get.</exception>
    public static string Get(string key)
    {
        if (TryGet(key, out var value)) return value;
        throw new KeyNotFoundException($"The Demo string '{key}' is not present in any language catalog.");
    }
    /// <summary>
    /// DemoText 处理 Get Or Fallback 时使用 TryGet，结果受本次调用上下文约束。
    /// <para>Uses TryGet in the DemoText path for get or fallback.</para>
    /// </summary>
    /// <param name="key">传给 TryGet 的 string 输入。 / string input to TryGet.</param>
    /// <param name="fallback">传给 GetOrFallback 的 string 输入。 / string input to GetOrFallback.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get or fallback.</returns>
    public static string GetOrFallback(string key, string fallback)
    {
        return TryGet(key, out var value) ? value : fallback;
    }
    private static bool TryGet(string key, out string value)
    {
        var catalogs = Catalogs.Value;
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        if (catalogs.TryGetValue(language, out var exact) && exact.TryGetValue(key, out value!)) return true;
        var neutral = language.Split('-')[0];
        foreach (var (tag, entries) in catalogs)
            if (tag.Split('-')[0].Equals(neutral, StringComparison.OrdinalIgnoreCase)
                && entries.TryGetValue(key, out value!)) return true;
        if (catalogs.TryGetValue("en-US", out var english) && english.TryGetValue(key, out value!)) return true;
        foreach (var entries in catalogs.Values)
            if (entries.TryGetValue(key, out value!)) return true;
        value = "";
        return false;
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ReadCatalogs()
    {
        var assembly = typeof(DemoText).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name[Prefix.Length..^5], name =>
            {
                using var stream = assembly.GetManifestResourceStream(name)!;
                return (IReadOnlyDictionary<string, string>)XElement.Load(stream).Elements("data")
                    .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
            }, StringComparer.OrdinalIgnoreCase);
    }
}
