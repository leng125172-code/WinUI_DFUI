// ============================================================================
// 文件名称 / File Name   : GalleryNavigationFilterTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryNavigationFilter 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryNavigationFilter.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对页面导航与选中状态。
//                          Checks page navigation and selection using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryNavigationFilter 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryNavigationFilter.</para>
/// </summary>
[TestClass]
public sealed class GalleryNavigationFilterTests
{
    private static readonly IReadOnlyDictionary<string, string> Labels = ReadLabels();
    private static IReadOnlyDictionary<string, string> ReadLabels()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string locale in new[] { "zh-CN", "en-US" })
        {
            using var stream = typeof(GalleryNavigationFilterTests).Assembly.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            foreach (var item in XElement.Load(stream).Elements("data"))
            {
                string key = (string)item.Attribute("name")!;
                result[key] = result.GetValueOrDefault(key, "") + " " + item.Element("value")!.Value;
            }
        }
        return result;
    }

    /// <summary>
    /// 在 GalleryNavigationFilter 场景下核对 <c>sections.Select(s =&gt; s.Category).ToArray()</c>，期望结果为 <c>GalleryCatalog.Categories.ToArray()</c>。
    /// <para>Checks that Clearing Restores Every Entry In The Eight Ordered Sections by comparing <c>sections.Select(s =&gt; s.Category).ToArray()</c> with <c>GalleryCatalog.Categories.ToArray()</c>.</para>
    /// </summary>
    [TestMethod]
    public void ClearingRestoresEveryEntryInTheEightOrderedSections()
    {
        foreach (string? query in new string?[] { null, "", "   " })
        {
            var sections = GalleryNavigationFilter.Create(query, key => Labels[key]);
            CollectionAssert.AreEqual(GalleryCatalog.Categories.ToArray(), sections.Select(s => s.Category).ToArray());
            CollectionAssert.AreEqual(GalleryCatalog.Entries.Select(e => e.Id).ToArray(), sections.SelectMany(s => s.Entries).Select(e => e.Id).ToArray());
        }
    }

    /// <summary>
    /// 验证 GalleryNavigationFilterTests 的场景 ChineseEnglishAndAliasSearchKeepOnlyTheOwningSection，核对触发条件和可观察结果。
    /// <para>Checks that chinese English And Alias Search Keep Only The Owning Section.</para>
    /// </summary>
    [TestMethod]
    public void ChineseEnglishAndAliasSearchKeepOnlyTheOwningSection()
    {
        foreach (string query in new[] { "表格", " DataTable ", "DATAGRID" })
        {
            var section = GalleryNavigationFilter.Create(query, key => Labels[key]).Single();
            Assert.AreEqual("Data", section.Category);
            Assert.AreEqual("table", section.Entries.Single().Id);
        }
        Assert.IsEmpty(GalleryNavigationFilter.Create("dfui-no-match-782", key => Labels[key]));
    }

    /// <summary>
    /// 验证 GalleryNavigationFilterTests 的场景 SidebarIsNotTruncatedToTheSuggestionPopupLimit，核对触发条件和可观察结果。
    /// <para>Checks that sidebar Is Not Truncated To The Suggestion Popup Limit.</para>
    /// </summary>
    [TestMethod]
    public void SidebarIsNotTruncatedToTheSuggestionPopupLimit()
    {
        var sections = GalleryNavigationFilter.Create("Industrial", key => Labels[key]);
        var ids = sections.SelectMany(s => s.Entries).Select(e => e.Id).ToArray();
        Assert.IsGreaterThan(12, ids.Length);
        CollectionAssert.Contains(ids, "logs");
        Assert.IsTrue(sections.All(s => s.Entries.All(e => e.Category == s.Category)));
        CollectionAssert.AreEqual(GalleryCatalog.Search("Industrial", null, key => Labels[key]).Select(e => e.Id).ToArray(), ids);
    }

    /// <summary>
    /// 验证 GalleryNavigationFilterTests 的场景 MultiCategoryMatchesRemainOrderedAndReadOnlyAcrossQueries，核对触发条件和可观察结果。
    /// <para>Checks that multi Category Matches Remain Ordered And Read Only Across Queries.</para>
    /// </summary>
    [TestMethod]
    public void MultiCategoryMatchesRemainOrderedAndReadOnlyAcrossQueries()
    {
        var before = GalleryNavigationFilter.Create("HMI", key => Labels[key]);
        Assert.IsTrue(before.SelectMany(s => s.Entries).All(e => e.Category == "Hmi" || e.Id == "getting-started"));
        var all = GalleryNavigationFilter.Create(null, key => Labels[key]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryNavigationSection>)all).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryEntry>)all[0].Entries).Clear());
        Assert.AreEqual("metric", before[0].Entries[0].Id);
        Assert.IsFalse(string.IsNullOrWhiteSpace(Labels["SearchNoResults"]));
    }
}
