// ============================================================================
// 文件名称 / File Name   : GalleryRecoveryResourceTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
//                          2026-12-29 Codex 检查窄窗读数和告警布局 / Verify narrow reading and alarm layout
//                          2026-12-30 Codex 核对完整列表和模拟告警翻译 / Check full rows and both sets of alarm strings
//                          2026-12-30 Codex 核对原地更新和语言切换 / Verify in-place updates and language changes
// 功能说明 / Description : 验证断线提示及趋势和告警行的刷新行为。
//                          Verify disconnect feedback and refresh behavior of trend and alarm rows.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 检查断线和恢复的双语文案与状态区域。
//                          Check bilingual messages and the status region.
// 关键约束 / Constraints : 仅检查模型通知与界面声明，实窗需另验布局和过渡效果。
//                          Check model notifications and markup here. Verify layout and transitions in a real window.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 在两套语言资源和 Gallery 页面的原始 XAML 中核对断线提示。
/// <para>Check disconnect feedback against both language catalogs and the Gallery XAML.</para>
/// </summary>
[TestClass]
public sealed class GalleryRecoveryResourceTests
{
    /// <summary>
    /// 两种语言均需区分请求、等待读数、重试、恢复、离线及停止恢复。
    /// <para>Both languages must distinguish requests, pending readings, retries, recovery, offline and failure.</para>
    /// </summary>
    [TestMethod]
    public void SimulationStatesHaveDistinctLocalizedMessages()
    {
        string[] keys = ["CommunicationDisconnectRequested", "CommunicationWaitingForReading",
            "CommunicationSimulationReady", "CommunicationSimulationRetrying", "CommunicationSimulationRecovered",
            "CommunicationSimulationOffline", "CommunicationRecoveryFailed"];
        foreach (string language in new[] { "zh-CN", "en-US" })
        {
            var resources = Load($"Gallery.{language}.resw").Descendants("data")
                .ToDictionary(item => (string)item.Attribute("name")!, item => (string)item.Element("value")!);
            var texts = keys.Select(key => resources[key]).ToArray();
            Assert.IsFalse(texts.Any(string.IsNullOrWhiteSpace));
            Assert.AreEqual(keys.Length, texts.Distinct().Count());
            foreach (var text in texts)
                Assert.AreEqual(language == "zh-CN", text.Any(c => c is >= '\u4e00' and <= '\u9fff'));
        }
    }

    /// <summary>
    /// 状态允许换行并提供辅助技术标识，断线按钮收到有效数据前保持禁用。
    /// <para>Status wraps and has an automation ID. Disconnect starts disabled until live data arrives.</para>
    /// </summary>
    [TestMethod]
    public void StatusWrapsAndDisconnectStartsDisabled()
    {
        var page = Load("Boundaries.Gallery.CommunicationPage.xaml");
        XElement Find(string id) => page.Descendants().Single(node =>
            (string?)node.Attribute("AutomationProperties.AutomationId") == id);
        var status = Find("CommunicationOperationStatus");
        Assert.AreEqual("Wrap", (string?)status.Attribute("TextWrapping"));
        Assert.AreEqual("Polite", (string?)status.Attribute("AutomationProperties.LiveSetting"));
        Assert.AreEqual("Grid", status.Parent!.Name.LocalName);
        Assert.AreEqual("OnOperationSizeChanged", (string?)status.Parent.Attribute("SizeChanged"));
        Assert.AreEqual("False", (string?)Find("CommunicationSimulateDisconnect").Attribute("IsEnabled"));
    }

    /// <summary>
    /// 核对读数的单行显示、窄窗布局入口及告警文本换行。
    /// <para>Check single-line readings, the reflow handler and wrapping alarm text.</para>
    /// </summary>
    [TestMethod]
    public void MeasurementsStayTogetherAndLongAlarmTextWraps()
    {
        var page = Load("Boundaries.Gallery.CommunicationPage.xaml");
        XElement Find(string id) => page.Descendants().Single(node =>
            (string?)node.Attribute("AutomationProperties.AutomationId") == id);
        var grid = page.Descendants().Single(element =>
            (string?)element.Attribute("SizeChanged") == "OnMetricsSizeChanged");
        foreach (var id in new[] { "CommunicationSupervisorState", "CommunicationTemperatureValue", "CommunicationReadCount" })
        {
            var text = Find(id);
            Assert.IsTrue(text.Ancestors().Contains(grid));
            Assert.AreEqual("NoWrap", (string?)text.Attribute("TextWrapping"));
            Assert.AreEqual("Viewbox", text.Parent!.Name.LocalName);
            Assert.AreEqual("DownOnly", (string?)text.Parent.Attribute("StretchDirection"));
        }

        var alarms = Find("CommunicationAlarmEntries");
        Assert.AreEqual("Disabled", (string?)alarms.Attribute("ScrollViewer.HorizontalScrollMode"));
        var message = alarms.Descendants().Single(element => element.Name.LocalName == "TextBlock");
        Assert.AreEqual("Wrap", (string?)message.Attribute("TextWrapping"));
    }

    /// <summary>
    /// 趋势和告警随内容测量，垂直滚动由页面负责，文本放大时可以换行。
    /// <para>Let the page scroll both lists at their measured height and allow text to wrap at larger scales.</para>
    /// </summary>
    [TestMethod]
    public void SimulatorListsLeaveScrollingToThePage()
    {
        var page = Load("Boundaries.Gallery.CommunicationPage.xaml");
        foreach (var id in new[] { "CommunicationTrendPoints", "CommunicationAlarmEntries" })
        {
            var list = page.Descendants().Single(node => (string?)node.Attribute("AutomationProperties.AutomationId") == id);
            Assert.IsTrue(list.Ancestors().Any(node => node.Name.LocalName == "ScrollViewer"));
            Assert.IsNull(list.Attribute("Height"));
            Assert.IsNull(list.Attribute("MaxHeight"));
            Assert.AreEqual("Disabled", (string?)list.Attribute("ScrollViewer.VerticalScrollMode"));
            Assert.AreEqual("Disabled", (string?)list.Attribute("ScrollViewer.VerticalScrollBarVisibility"));
            var text = list.Descendants().Single(node => node.Name.LocalName == "TextBlock");
            Assert.AreEqual("Wrap", (string?)text.Attribute("TextWrapping"));
            Assert.AreEqual("{x:Bind Text, Mode=OneWay}", (string?)text.Attribute("Text"));
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            Assert.AreEqual("models:GalleryHistoryRow", (string?)text.Parent!.Attribute(x + "DataType"));
        }
    }

    /// <summary>
    /// 五种告警与两种等级分别有中英文说明，采样统计的四个值按原顺序显示。
    /// <para>Verify five alarm messages and two severities per language, plus the order of all four sampling counters.</para>
    /// </summary>
    [TestMethod]
    public void BothLanguagesDescribeEachSimulationAlarmAndCounter()
    {
        string[] suffixes = ["Warning", "Error", "Uncertain", "Bad", "Stale", "Offline", "Timeout"];
        foreach (var language in new[] { "zh-CN", "en-US" })
        {
            var resources = Load($"Gallery.{language}.resw").Descendants("data")
                .ToDictionary(item => (string)item.Attribute("name")!, item => (string)item.Element("value")!);
            var messages = suffixes.Select(key => resources["CommunicationAlarm" + key]).ToArray();
            Assert.AreEqual(suffixes.Length, messages.Distinct().Count());
            foreach (string message in messages)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(message));
                Assert.AreEqual(language == "zh-CN", message.Any(c => c is >= '\u4e00' and <= '\u9fff'));
            }
            var summary = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                resources["CommunicationPipelineSummary"], 1, 2, 3, 4);
            Assert.AreEqual("1234", string.Concat(summary.Where(char.IsDigit)));
        }
    }

    /// <summary>
    /// 连续滚动八行读数时只通知文字变化，不能移除、替换或重置列表项。
    /// <para>Rolling eight readings must update text without removing, replacing or resetting list items.</para>
    /// </summary>
    [TestMethod]
    public void RollingTrendPreservesAllEightRows()
    {
        ObservableCollection<GalleryHistoryRow> rows = [];
        GalleryHistoryRow.Update(rows, Enumerable.Range(0, 8).Select(n => n.ToString()));
        var original = rows.ToArray();
        int notifications = 0;
        rows.CollectionChanged += (_, _) => Assert.Fail("The trend collection changed at a fixed length.");
        foreach (var row in rows)
            row.PropertyChanged += (sender, args) =>
            {
                Assert.AreSame(row, sender);
                Assert.AreEqual(nameof(GalleryHistoryRow.Text), args.PropertyName);
                notifications++;
            };
        for (int tick = 1; tick <= 100; tick++)
        {
            GalleryHistoryRow.Update(rows, Enumerable.Range(tick, 8).Select(n => n.ToString()));
            for (int i = 0; i < 8; i++)
            {
                Assert.AreSame(original[i], rows[i]);
                Assert.AreEqual((tick + i).ToString(), rows[i].Text);
            }
        }
        Assert.AreEqual(800, notifications);
    }

    /// <summary>
    /// 复用空态和第一条告警的显示位置。状态未变时不通知，切换语言只改对应文字。
    /// <para>Reuse the first slot for an empty list or alarm. Refresh silently until the displayed language or state changes.</para>
    /// </summary>
    [TestMethod]
    public void AlarmChangesNotifyOnlyAffectedRowsAndResizeAtTheTail()
    {
        static string Message(string language, string key) => Load($"Gallery.{language}.resw")
            .Descendants("data").Single(node => (string?)node.Attribute("name") == key).Element("value")!.Value;
        string empty = Message("zh-CN", "CommunicationNoActiveAlarm");
        string offline = Message("zh-CN", "CommunicationAlarmOffline");
        string timeout = Message("zh-CN", "CommunicationAlarmTimeout");
        string translated = Message("en-US", "CommunicationAlarmOffline");
        ObservableCollection<GalleryHistoryRow> rows = [];
        GalleryHistoryRow.Update(rows, [empty]);
        var first = rows[0];
        List<NotifyCollectionChangedEventArgs> edits = [];
        rows.CollectionChanged += (_, args) => edits.Add(args);
        List<string> notifications = [];
        first.PropertyChanged += (_, _) => notifications.Add(first.Text);
        GalleryHistoryRow.Update(rows, [empty]);
        GalleryHistoryRow.Update(rows, [offline]);
        GalleryHistoryRow.Update(rows, [offline, timeout]);
        rows[1].PropertyChanged += (_, _) => Assert.Fail("Unchanged alarm row was refreshed.");
        GalleryHistoryRow.Update(rows, [offline, timeout]);
        GalleryHistoryRow.Update(rows, [translated, timeout]);
        GalleryHistoryRow.Update(rows, [empty]);
        Assert.AreSame(first, rows.Single());
        Assert.AreEqual(empty, first.ToString());
        CollectionAssert.AreEqual(new[] { offline, translated, empty }, notifications);
        Assert.HasCount(2, edits);
        Assert.AreEqual(NotifyCollectionChangedAction.Add, edits[0].Action);
        Assert.AreEqual(1, edits[0].NewStartingIndex);
        Assert.AreEqual(NotifyCollectionChangedAction.Remove, edits[1].Action);
        Assert.AreEqual(1, edits[1].OldStartingIndex);
        GalleryHistoryRow.Update(rows, []);
        Assert.IsEmpty(rows);
    }

    private static XDocument Load(string name)
    {
        using var stream = typeof(GalleryRecoveryResourceTests).Assembly.GetManifestResourceStream(name)!;
        return XDocument.Load(stream);
    }
}
