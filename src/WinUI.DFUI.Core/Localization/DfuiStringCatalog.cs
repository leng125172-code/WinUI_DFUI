// ============================================================================
// 文件名称 / File Name   : DfuiStringCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Localization
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 StringCatalog 中的日志记录与显示。
//                          Handles log capture and display in StringCatalog.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Localization 内协调调用方和 StringCatalog 的数据边界。
//                          Coordinates data exchanged with StringCatalog in Localization.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Microsoft.Windows.ApplicationModel.Resources;
using Microsoft.Windows.Globalization;
using MrtResourceManager = Microsoft.Windows.ApplicationModel.Resources.ResourceManager;

namespace WinUI.DFUI.Localization;

internal sealed class DfuiStringCatalog
{
    /// <summary>
    /// 供 DfuiStringCatalog 处理日志记录与显示时使用的 Core，按 DfuiStringCatalog 契约传递。
    /// <para>Carries core as DfuiStringCatalog for log capture and display in DfuiStringCatalog.</para>
    /// </summary>
    public static DfuiStringCatalog Core { get; } = new(typeof(DfuiStringCatalog).Assembly);

    private readonly Lazy<(MrtResourceManager Manager, ResourceMap Map)?> _resources;
    private readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> _catalogs;

    /// <summary>
    /// 为 DfuiStringCatalog 绑定本次使用的依赖与初始条件（assembly）。
    /// <para>Initializes DfuiStringCatalog with the supplied assembly context.</para>
    /// </summary>
    /// <param name="assembly">传给 ReadEmbedded 的 Assembly 输入。 / Assembly input to ReadEmbedded.</param>
    public DfuiStringCatalog(Assembly assembly)
    {
        _resources = new(() => LoadPri(assembly.GetName().Name + "/Resources"));
        _catalogs = new(() => ReadEmbedded(assembly));
    }

    /// <summary>
    /// DfuiStringCatalog 处理 Get 时使用 LanguageOverride，结果受本次调用上下文约束。
    /// <para>Uses LanguageOverride in the DfuiStringCatalog path for get.</para>
    /// </summary>
    /// <param name="name">传给 MissingManifestResourceException 的 string 输入。 / string input to MissingManifestResourceException.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    public string Get(string name)
    {
        string language = LanguageOverride();
        if (_resources.Value is { } resources)
        {
            try
            {
                // ResourceLoader captures its default context when constructed. A new
                // lookup context follows runtime language changes without mutating a
                // shared context that another thread may currently be using.
                var context = resources.Manager.CreateResourceContext();
                if (language.Length != 0) context.QualifierValues["Language"] = language;
                string text = resources.Map.GetValue(name, context).ValueAsString;
                if (text.Length != 0)
                    return text;
            }
            catch (COMException)
            {
                // A host can omit the catalog or ship a subset of its entries.
            }
        }

        if (language.Length == 0) language = CultureInfo.CurrentUICulture.Name;
        var catalogs = _catalogs.Value;
        if (catalogs.TryGetValue(language, out var exact) && exact.TryGetValue(name, out var value))
            return value;
        string neutral = language.Split('-')[0];
        foreach (var (tag, entries) in catalogs)
            if (tag.Split('-')[0].Equals(neutral, StringComparison.OrdinalIgnoreCase)
                && entries.TryGetValue(name, out value)) return value;
        if (catalogs.TryGetValue("en-US", out var english) && english.TryGetValue(name, out value))
            return value;
        foreach (var entries in catalogs.Values)
            if (entries.TryGetValue(name, out value)) return value;
        throw new MissingManifestResourceException($"Missing DFUI string '{name}' in {nameof(DfuiStringCatalog)}.");
    }

    private static (MrtResourceManager Manager, ResourceMap Map)? LoadPri(string map)
    {
        try
        {
            string path = ResourceLoader.GetDefaultResourceFilePath();
            if (!File.Exists(path)) return null;
            var manager = new MrtResourceManager(path);
            return (manager, manager.MainResourceMap.GetSubtree(map));
        }
        catch (Exception error) when (error is COMException or FileNotFoundException)
        {
            // A managed host can run without an initialized Windows App Runtime.
        }

        return null;
    }

    private static string LanguageOverride()
    {
        try { return ApplicationLanguages.PrimaryLanguageOverride; }
        catch (Exception error) when (error is COMException or FileNotFoundException) { return ""; }
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ReadEmbedded(Assembly assembly)
    {
        const string prefix = "Dfui.Strings.";
        var catalogs = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name[prefix.Length..^5], name =>
            {
                using Stream stream = assembly.GetManifestResourceStream(name)!;
                return (IReadOnlyDictionary<string, string>)XElement.Load(stream).Elements("data")
                    .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
            }, StringComparer.OrdinalIgnoreCase);
        if (catalogs.Count == 0)
            throw new MissingManifestResourceException(assembly.GetName().Name + ": " + prefix + "*.resw");
        return catalogs;
    }
}
