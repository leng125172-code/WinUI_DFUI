// ============================================================================
// 文件名称 / File Name   : GalleryCatalogTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryCatalog 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryCatalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对日志记录与显示。
//                          Checks log capture and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryCatalog 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryCatalog.</para>
/// </summary>
[TestClass]
public sealed class GalleryCatalogTests
{
    private static IReadOnlyDictionary<string, string> Labels(string language)
    {
        using var stream = typeof(GalleryCatalogTests).Assembly.GetManifestResourceStream("Gallery." + language + ".resw")!;
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
    private static string SearchText(string key) => Labels("zh-CN")[key] + " " + Labels("en-US")[key];

    /// <summary>
    /// 检查 GalleryCatalog 场景结束时 <c>string.IsNullOrWhiteSpace(labels[e.DescriptionKey])</c> 为假。
    /// <para>Checks that Exactly Eight Categories And Every Entry Has Bilingual Content. The final condition <c>string.IsNullOrWhiteSpace(labels[e.DescriptionKey])</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ExactlyEightCategoriesAndEveryEntryHasBilingualContent()
    {
        CollectionAssert.AreEquivalent(new[] { "Input", "Navigation", "Data", "Hmi", "Feedback", "Security", "Storage", "Start" }, GalleryCatalog.Categories.ToArray());
        Assert.AreEqual(GalleryCatalog.Entries.Count, GalleryCatalog.Entries.Select(e => e.Id).Distinct().Count());
        foreach (string lang in new[] { "zh-CN", "en-US" })
        {
            var labels = Labels(lang);
            foreach (string category in GalleryCatalog.Categories)
            { Assert.IsTrue(labels.ContainsKey("Category_" + category)); Assert.IsTrue(GalleryCatalog.Entries.Any(e => e.Category == category)); }
            foreach (var e in GalleryCatalog.Entries)
            {
                CollectionAssert.Contains(GalleryCatalog.Categories.ToArray(), e.Category);
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[e.TitleKey]));
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[e.DescriptionKey]));
            }
        }
    }

    /// <summary>
    /// 检查 GalleryCatalog 场景结束时 <c>GalleryCatalog.Search(type, null, SearchText).Count &gt; 0, type</c> 为真。
    /// <para>Checks that All Shipped Public Controls Have An Entry Or An Owning Sample. The final condition <c>GalleryCatalog.Search(type, null, SearchText).Count &gt; 0, type</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void AllShippedPublicControlsHaveAnEntryOrAnOwningSample()
    {
        var asm = typeof(GalleryCatalogTests).Assembly;
        var bases = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Source.", StringComparison.Ordinal)))
        {
            using var stream = asm.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            foreach (Match m in Regex.Matches(reader.ReadToEnd(), @"public\s+(?:(?:sealed|partial|abstract)\s+)*class\s+(\w+)\s*:\s*(\w+)"))
                bases.Add(m.Groups[1].Value, m.Groups[2].Value);
        }
        var types = bases.Keys.Where(name =>
        {
            string root = name;
            while (bases.TryGetValue(root, out string? parent)) root = parent;
            return root is "Control" or "ContentControl" or "Button" or "ButtonBase" or "UserControl";
        }).ToArray();
        Assert.IsGreaterThan(30, types.Length);
        foreach (string type in types) Assert.IsTrue(GalleryCatalog.Search(type, null, SearchText).Count > 0, type);
    }

    /// <summary>
    /// 验证 GalleryCatalogTests 的场景 SearchFindsChineseEnglishAliasesAndServices，核对触发条件和可观察结果。
    /// <para>Checks that search Finds Chinese English Aliases And Services.</para>
    /// </summary>
    [TestMethod]
    public void SearchFindsChineseEnglishAliasesAndServices()
    {
        foreach (var (query, id) in new[] { ("表格", "table"), ("DATATABLE", "table"), ("小键盘", "numpad"), ("二次复核", "reauth"), ("IndustrialLedCell", "leds"), ("dfui-workbench", "getting-started"), ("WritableOptions", "configuration") })
            Assert.AreEqual(id, GalleryCatalog.Search("  " + query + " ", null, SearchText).Single().Id, query);
        Assert.AreEqual(0, GalleryCatalog.Search("表格", "Security", SearchText).Count);
        Assert.AreEqual(0, GalleryCatalog.Search("no-such-control", null, SearchText).Count);
    }

    /// <summary>
    /// 验证 GalleryCatalogTests 拒绝不符合约束的输入，预期抛出 KeyNotFoundException。
    /// <para>Checks that Search Is Culture Independent And Does Not Mutate Catalog by requiring KeyNotFoundException.</para>
    /// </summary>
    [TestMethod]
    public void SearchIsCultureIndependentAndDoesNotMutateCatalog()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.AreEqual("numpad", GalleryCatalog.Search("INDUSTRIALNUMPAD", null, SearchText).Single().Id);
            Assert.AreEqual(GalleryCatalog.Entries.Count, GalleryCatalog.Search(null, null, SearchText).Count);
            Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryEntry>)GalleryCatalog.Entries).Clear());
            Assert.AreEqual("communication-simulation", GalleryCatalog.Find("communication").Route);
            Assert.IsTrue(GalleryCatalog.Entries.Where(entry => entry.Id != "communication").All(entry => entry.Route == "sample"));
            Assert.ThrowsExactly<KeyNotFoundException>(() => GalleryCatalog.Find("unknown"));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
    /// <summary>
    /// 验证 GalleryCatalogTests 的场景 EveryServiceActionAndDialogOutcomeIsLocalized，核对触发条件和可观察结果。
    /// <para>Checks that every Service Action And Dialog Outcome Is Localized.</para>
    /// </summary>
    [TestMethod]
    public void EveryServiceActionAndDialogOutcomeIsLocalized()
    {
        foreach (string language in new[] { "zh-CN", "en-US" })
        {
            var labels = Labels(language);
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["ServiceIntegerRequired"]));
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Appearance"]));
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["ThemeLabel"]));
            foreach (string id in new[] { "dialogs", "configuration", "sqlite" })
            foreach (string action in GalleryServiceActions.For(id)) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Action" + action]));
            foreach (string status in new[] { "Accepted", "Dismissed", "QueueFull", "WindowClosed" }) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Dialog" + status]));
        }
    }
}
