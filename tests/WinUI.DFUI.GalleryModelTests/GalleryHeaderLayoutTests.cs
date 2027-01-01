// ============================================================================
// 文件名称 / File Name   : GalleryHeaderLayoutTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
//                          2026-12-29 Codex 检查标题栏和窄窗面板各自的父级 / Validate the parents of both toolbar panels
//                          2026-12-30 Codex 核对两种语言的标题栏按钮名称 / Check both title bar button names in both languages
//                          2027-01-01 Codex 检查工具行父级和标题栏实测边界 / Check toolbar parent and measured title slot bounds
//                          2027-01-01 Codex 核对自动窗格的两个阈值 / Check both adaptive pane thresholds
//                          2027-01-01 Codex 检查外观控件各自的父级和事件 / Check both appearance hosts and event bindings
// 功能说明 / Description : 验证搜索行、外观菜单和侧栏各自使用的窗口宽度。
//                          Check the independent search, appearance and pane width thresholds.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 核对中英文搜索标签、联想入口和可滚动内容所在的行。
//                          Check localized search labels, suggestions and the scrollable content row.
// 关键约束 / Constraints : 使用嵌入的原始 XAML 和资源文件，实际焦点与拖动须另做窗口验收。
//                          Inspect embedded XAML and resources. Verify actual focus and dragging in a window.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 核对窄窗独立搜索行及原有的标题栏和导航模式。
/// <para>Check narrow search placement alongside the existing title and pane modes.</para>
/// </summary>
[TestClass]
public sealed class GalleryHeaderLayoutTests
{
    /// <summary>
    /// 从实窗宽度往返跨越各临界值，切换搜索行不应改变侧栏和外观模式。
    /// <para>Resize from the reported width and back. Moving search must not change pane or appearance modes.</para>
    /// </summary>
    [TestMethod]
    public void NarrowSearchMovesWithoutChangingExistingBreakpoints()
    {
        var narrow = new GalleryHeaderLayout(false, true, true);
        var compact = new GalleryHeaderLayout(false, true, false);
        var medium = new GalleryHeaderLayout(false, false, false);
        var wide = new GalleryHeaderLayout(true, false, false);
        (double Width, GalleryHeaderLayout Layout)[] cases =
        [
            (320, narrow), (438, narrow), (719.99, narrow), (720, compact), (899.99, compact),
            (900, medium), (1099.99, medium), (1100, wide), (1280, wide)
        ];
        foreach (var (width, expected) in cases.Concat(cases.Reverse()))
            Assert.AreEqual(expected, GalleryHeaderLayout.For(width), $"Width {width} DIP");
    }

    /// <summary>
    /// 共用一个搜索框和外观按钮，保留原有自动化入口与输入事件，导航区只占剩余高度。
    /// <para>Share a search box and appearance button, retain input and automation hooks, and reserve remaining height for navigation.</para>
    /// </summary>
    [TestMethod]
    public void SharedSearchRetainsSuggestionsAndSeparateNavigationRow()
    {
        var window = Load("Gallery.Xaml.MainWindow.xaml");
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        XElement Control(string name) => window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == name);
        var search = window.Descendants().Single(node => node.Name.LocalName == "AutoSuggestBox");
        Assert.AreSame(Control("HeaderTools"), search.Parent);
        Assert.AreSame(search.Parent, Control("Appearance").Parent);
        Assert.AreEqual("GallerySearch", (string?)search.Attribute("AutomationProperties.AutomationId"));
        Assert.AreEqual("OnSuggestion", (string?)search.Attribute("SuggestionChosen"));
        Assert.AreEqual("OnSearch", (string?)search.Attribute("TextChanged"));
        Assert.AreEqual("OnQuery", (string?)search.Attribute("QuerySubmitted"));
        Assert.AreEqual("GalleryAppearance", (string?)Control("Appearance").Attribute("AutomationProperties.AutomationId"));
        Assert.AreEqual("False", (string?)search.Attribute("TitleBar.IsDragRegion"));
        Assert.AreEqual("False", (string?)Control("Appearance").Attribute("TitleBar.IsDragRegion"));
        Assert.AreEqual("OnBack", (string?)Control("AppTitleBar").Attribute("BackRequested"));
        Assert.AreEqual("OnPaneToggle", (string?)Control("AppTitleBar").Attribute("PaneToggleRequested"));

        var root = Control("Root");
        var rows = root.Elements().Single(e => e.Name.LocalName == "Grid.RowDefinitions");
        CollectionAssert.AreEqual(new[] { "Auto", "Auto", "*" },
            rows.Elements().Select(row => (string)row.Attribute("Height")!).ToArray());
        Assert.AreSame(root, Control("HeaderTools").Parent);
        Assert.AreEqual("1", (string?)Control("HeaderTools").Attribute("Grid.Row"));
        Assert.IsFalse(Control("TitleToolsHost").HasElements);
        Assert.AreEqual("False", (string?)Control("TitleToolsHost").Attribute("TitleBar.IsDragRegion"));
        Assert.AreEqual("OnTitleSlotChanged", (string?)Control("TitleToolsHost").Attribute("SizeChanged"));
        Assert.AreEqual("TitleBar.Content", Control("TitleToolsHost").Parent!.Name.LocalName);
        Assert.AreSame(Control("AppTitleBar"), Control("TitleToolsHost").Parent!.Parent);
        Assert.AreEqual("2", (string?)Control("Navigation").Attribute("Grid.Row"));
        Assert.AreEqual("Auto", (string?)Control("Navigation").Attribute("PaneDisplayMode"));
        Assert.AreEqual("1100", (string?)Control("Navigation").Attribute("CompactModeThresholdWidth"));
        Assert.AreEqual("1100", (string?)Control("Navigation").Attribute("ExpandedModeThresholdWidth"));
        Assert.IsNull(Control("Navigation").Attribute("IsPaneOpen"));
        Assert.AreEqual("2", (string?)Control("NavigationError").Attribute("Grid.Row"));
        Assert.AreSame(Control("Navigation"), Control("PageFrame").Parent);
    }

    /// <summary>
    /// 两种布局下语言和主题各有独立控件，事件及当前可见的自动化入口保持一致。
    /// <para>Keep distinct language and theme controls for each layout with matching events and automation IDs.</para>
    /// </summary>
    [TestMethod]
    public void FlyoutDoesNotBorrowTheInlineControls()
    {
        var window = Load("Gallery.Xaml.MainWindow.xaml");
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        XElement Control(string name) => window.Descendants().Single(e => (string?)e.Attribute(x + "Name") == name);
        Assert.AreSame(Control("InlineToolsHost"), Control("AppearanceTools").Parent);
        Assert.AreEqual("Flyout", Control("FlyoutToolsHost").Parent!.Name.LocalName);
        foreach (var name in new[] { "Theme", "Language", "AccentButtons" })
        {
            var inline = Control(name);
            var popup = Control("Flyout" + name);
            Assert.AreSame(Control("AppearanceTools"), inline.Parent);
            Assert.AreSame(Control("FlyoutToolsHost"), popup.Parent);
            if (name == "AccentButtons") continue;
            foreach (var control in new[] { inline, popup })
            {
                Assert.AreEqual("Gallery" + name, (string?)control.Attribute("AutomationProperties.AutomationId"));
                Assert.AreEqual("On" + name, (string?)control.Attribute(name == "Theme" ? "SelectionChanged" : "Click"));
            }
        }
    }

    /// <summary>
    /// 中文和英文标题长度变化时保留系统按钮和标题区域，跨断点后重新测量。
    /// <para>Reserve the real title and caption button area across language changes and repeated resizing.</para>
    /// </summary>
    [TestMethod]
    public void ToolbarFollowsMeasuredSlotAcrossRepeatedResizes()
    {
        var regular = GalleryHeaderLayout.For(1264);
        Assert.AreEqual((0, 154d, 154d), regular.PlaceTools(1264, 154, 964));
        Assert.AreEqual((0, 229.5, 154d), regular.PlaceTools(1264, 229.5, 888.5));
        foreach (var width in new[] { 438d, 700d, 800d, 1264d, 720d, 719.9, 438d })
        {
            var layout = GalleryHeaderLayout.For(width);
            Assert.AreEqual(width < 720 ? 1 : 0, layout.PlaceTools(width, 120, width - 266).Row);
        }
    }

    /// <summary>
    /// 首次加载与过期的尺寸通知均不能覆盖系统按钮。
    /// <para>Use a separate row before measurement and while obsolete slot coordinates are reported.</para>
    /// </summary>
    [TestMethod]
    public void InvalidOrStaleTitleSlotUsesSecondRow()
    {
        var layout = GalleryHeaderLayout.For(900);
        foreach (var (left, available) in new[] { (0d, 0d), (-1, 640), (124, 0), (124, 900), (double.NaN, 740), (110, double.PositiveInfinity) })
            Assert.AreEqual((1, 0d, 0d), layout.PlaceTools(900, left, available));
    }

    /// <summary>
    /// 标题栏按钮、搜索、外观和主题的辅助名称应与展厅语言一致。
    /// <para>Check that the title buttons, search, appearance and theme have names in the Gallery language.</para>
    /// </summary>
    [TestMethod]
    public void BothLanguagesSupplySearchAndAppearanceNames()
    {
        foreach (var language in new[] { "en-US", "zh-CN" })
        {
            var labels = Load($"Gallery.{language}.resw").Descendants("data")
                .ToDictionary(node => (string)node.Attribute("name")!, node => (string)node.Element("value")!);
            foreach (var key in new[] { "Search", "Appearance", "ThemeLabel", "SearchNoResults", "TitleBarBack", "TitleBarToggleNavigation" })
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[key]));
                Assert.AreEqual(language == "zh-CN", labels[key].Any(c => c is >= '\u4e00' and <= '\u9fff'));
            }
        }
    }

    private static XDocument Load(string name)
    {
        using var input = typeof(GalleryHeaderLayoutTests).Assembly.GetManifestResourceStream(name)!;
        return XDocument.Load(input);
    }
}
