// ============================================================================
// 文件名称 / File Name   : GalleryTableTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryTable 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryTable.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对表格列与行数据。
//                          Checks table columns and rows using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryTable 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryTable.</para>
/// </summary>
[TestClass]
public sealed class GalleryTableTests
{
    /// <summary>
    /// 验证 GalleryTableTests 的场景 PressureUsesNumericOrderAndStableIdsForTies，核对触发条件和可观察结果。
    /// <para>Checks that pressure Uses Numeric Order And Stable Ids For Ties.</para>
    /// </summary>
    [TestMethod]
    public void PressureUsesNumericOrderAndStableIdsForTies()
    {
        CollectionAssert.AreEqual(new double[] { 5, 9, 12, 28, 35, 42, 75, 100 }, GalleryTableData.Query("", "Pressure", false).Select(r => r.Pressure).ToArray());
        CollectionAssert.AreEqual(new double[] { 100, 75, 42, 35, 28, 12, 9, 5 }, GalleryTableData.Query("", "Pressure", true).Select(r => r.Pressure).ToArray());
        var same = new[] { new GalleryTableItem("B", "TEST", 35, "READY"), new GalleryTableItem("A", "TEST", 35, "READY") };
        foreach (bool descending in new[] { false, true })
            CollectionAssert.AreEqual(new[] { "A", "B" }, GalleryTableData.Query("", "Pressure", descending, same).Select(r => r.Id).ToArray());
    }
    /// <summary>
    /// 验证 GalleryTableTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Filtering Is Culture Independent And Does Not Mutate Samples by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void FilteringIsCultureIndependentAndDoesNotMutateSamples()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.AreEqual("LINE-A", GalleryTableData.Query("  line-a ", "Id", false).Single().Id);
            Assert.AreEqual(3, GalleryTableData.Query("assembly", "Id", false).Count);
            Assert.AreEqual(2, GalleryTableData.Query("offline", "Id", false).Count);
            Assert.AreEqual(0, GalleryTableData.Query("no-such-device", "Id", false).Count);
            Assert.AreEqual(8, GalleryTableData.Query(" ", "Id", false).Count);
            Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryTableItem>)GalleryTableData.Rows).Clear());
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
    /// <summary>
    /// 验证 GalleryTableTests 的场景 FourColumnsCarryCurrentWidthsPermissionsAndBindingPaths，核对触发条件和可观察结果。
    /// <para>Checks that four Columns Carry Current Widths Permissions And Binding Paths.</para>
    /// </summary>
    [TestMethod]
    public void FourColumnsCarryCurrentWidthsPermissionsAndBindingPaths()
    {
        var options = new GalleryTableOptions(CanSort: false, CanResize: false, IdWidth: 193.5, SortKey: "Pressure", Descending: true);
        var root = XElement.Parse(GalleryTableCode.Xaml(options, "Busy", key => key + " & \"label\""));
        var columns = root.Descendants().Where(e => e.Name.LocalName == "IndustrialTableColumn").ToArray();
        CollectionAssert.AreEqual(new[] { "Id", "Area", "Pressure", "Status" }, columns.Select(e => (string)e.Attribute("Key")!).ToArray());
        Assert.AreEqual("193.5", (string?)columns[0].Attribute("Width"));
        Assert.IsTrue(columns.All(c => (string?)c.Attribute("CanSort") == "False" && (string?)c.Attribute("CanResize") == "False"));
        Assert.IsTrue(root.Descendants().Any(e => (string?)e.Attribute("Text") == "{Binding PressureText}"));
        Assert.AreEqual("Busy", (string?)root.Attribute("State"));
        Assert.AreEqual("Pressure", (string?)root.Attribute("SortKey"));
        Assert.AreEqual("True", (string?)root.Attribute("IsSortDescending"));
    }
    /// <summary>
    /// 验证 GalleryTableTests 的场景 BothLanguagesProvideAllActualTableLabels，核对触发条件和可观察结果。
    /// <para>Checks that both Languages Provide All Actual Table Labels.</para>
    /// </summary>
    [TestMethod]
    public void BothLanguagesProvideAllActualTableLabels()
    {
        foreach (string language in new[] { "en-US", "zh-CN" })
        {
            using var stream = typeof(GalleryTableTests).Assembly.GetManifestResourceStream("Gallery." + language + ".resw")!;
            var labels = XElement.Load(stream).Elements("data").ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")!.Value);
            var markup = XElement.Parse(GalleryTableCode.Xaml(new(), "Default", key => labels[key]));
            foreach (string key in new[] { "TableFilter", "TableSorting", "TableResizing", "TableWidth", "TableHint", "TableCount" })
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[key]));
            Assert.AreEqual(labels["TableGuide"], (string?)markup.Attribute("Description"));
            Assert.AreEqual(4, markup.Descendants().Count(e => e.Name.LocalName == "IndustrialTableColumn"));
        }
    }
    /// <summary>
    /// 验证 GalleryTableTests 的场景 InvalidWidthsCannotCreateAnUnrunnableExample，核对触发条件和可观察结果。
    /// <para>Checks that invalid Widths Cannot Create An Unrunnable Example.</para>
    /// </summary>
    [TestMethod]
    public void InvalidWidthsCannotCreateAnUnrunnableExample()
    {
        foreach (double width in new[] { double.NaN, double.PositiveInfinity, 95, 361 })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryTableCode.Xaml(new(IdWidth: width), "Default", x => x));
        Assert.AreEqual("False", (string?)XElement.Parse(GalleryTableCode.Xaml(new(), "Disabled", x => x)).Attribute("IsEnabled"));
    }
    /// <summary>
    /// 验证 GalleryTableTests 的场景 CopyContainsTheActualQueryAndLifetimeCodeAndEscapesFilter，核对触发条件和可观察结果。
    /// <para>Checks that copy Contains The Actual Query And Lifetime Code And Escapes Filter.</para>
    /// </summary>
    [TestMethod]
    public void CopyContainsTheActualQueryAndLifetimeCodeAndEscapesFilter()
    {
        const string filter = "A\"\\\n测试";
        string code = GalleryTableCode.CSharp(GalleryTableCode.Xaml(new(), "Default", x => x), filter);
        StringAssert.Contains(code, "GalleryTableData.Query(Filter, View.SortKey, View.IsSortDescending)");
        StringAssert.Contains(code, "View.SortRequested -= OnSort;");
        StringAssert.Contains(code, "[Microsoft.UI.Xaml.Data.Bindable]");
        StringAssert.Contains(code, "public sealed class GalleryTablePreview");
        StringAssert.Contains(code, "new GalleryTablePreview(markup, " + JsonSerializer.Serialize(filter) + ")");
        Assert.IsFalse(code.Contains("namespace WinUI.DFUI.Gallery.Models", StringComparison.Ordinal));
    }
}
