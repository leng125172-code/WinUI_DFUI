// ============================================================================
// 文件名称 / File Name   : GalleryActivityCodeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryActivityCode 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryActivityCode.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对代码展示与格式处理。
//                          Checks source presentation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryActivityCode 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryActivityCode.</para>
/// </summary>
[TestClass]
public sealed class GalleryActivityCodeTests
{
    /// <summary>
    /// 验证 GalleryActivityCodeTests 的场景 LivePropertiesPreserveMarkupAndCanBeChangedRepeatedly，核对触发条件和可观察结果。
    /// <para>Checks that live Properties Preserve Markup And Can Be Changed Repeatedly.</para>
    /// </summary>
    [TestMethod]
    public void LivePropertiesPreserveMarkupAndCanBeChangedRepeatedly()
    {
        const string markup = "<c:IndustrialNotificationCenter xmlns:c=\"using:WinUI.DFUI.Controls\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Name=\"Sample\" Height=\"300\" IsEnabled=\"False\"/>";
        var first = GalleryActivityCode.Xaml(markup, "notifications", false, 3);
        var second = GalleryActivityCode.Xaml(first, "notifications", true, 3);
        var root = XElement.Parse(second);
        Assert.AreEqual("True", (string?)root.Attribute("IncludeHistory"));
        Assert.AreEqual("False", (string?)XElement.Parse(first).Attribute("IncludeHistory"));
        Assert.AreEqual("False", (string?)root.Attribute("IsEnabled"));
        Assert.AreEqual("Sample", (string?)root.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")));
        Assert.AreEqual("using:WinUI.DFUI.Controls", root.Name.NamespaceName);
    }

    /// <summary>
    /// 验证 GalleryActivityCodeTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Task Limits Use The Same Integers In Markup And Reject Invalid Input by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void TaskLimitsUseTheSameIntegersInMarkupAndRejectInvalidInput()
    {
        foreach (int maximum in new[] { 1, 3, 10 })
            Assert.AreEqual(maximum, (int)XElement.Parse(GalleryActivityCode.Xaml("<IndustrialTaskPanel/>", "tasks", true, maximum)).Attribute("MaximumItems")!);
        foreach (int maximum in new[] { 0, -1, 11, int.MaxValue })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryActivityCode.Xaml("<IndustrialTaskPanel/>", "tasks", true, maximum));
        Assert.ThrowsExactly<ArgumentException>(() => GalleryActivityCode.Xaml("<TextBlock/>", "other", true, 3));
    }

    /// <summary>
    /// 验证 GalleryActivityCodeTests 的场景 EveryActualNotificationStatusAndTaskAdmissionHasBothTranslations，核对触发条件和可观察结果。
    /// <para>Checks that every Actual Notification Status And Task Admission Has Both Translations.</para>
    /// </summary>
    [TestMethod]
    public void EveryActualNotificationStatusAndTaskAdmissionHasBothTranslations()
    {
        var asm = typeof(GalleryActivityCodeTests).Assembly;
        using var source = new StreamReader(asm.GetManifestResourceStream("Gallery.NotificationContract.cs")!);
        // [AI-Note] 双语摘要可能含逗号，按成员分割前只去除 XML 文档行。
        // [AI-Note] Bilingual summaries may contain commas. Remove only XML documentation lines before splitting members.
        var contract = Regex.Replace(source.ReadToEnd(), @"(?m)^[ \t]*///[^\r\n]*", string.Empty);
        var body = Regex.Match(contract, @"enum DfuiNotificationStatus\s*\{([^}]+)\}").Groups[1].Value;
        CollectionAssert.AreEquivalent(body.Split(',').Select(s => s.Trim()).ToArray(), GalleryActivityCode.NotificationStatuses.ToArray());
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = asm.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var labels = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            foreach (string status in GalleryActivityCode.NotificationStatuses) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Notification" + status]));
            Assert.AreEqual(GalleryActivityCode.NotificationStatuses.Count, GalleryActivityCode.NotificationStatuses.Select(s => labels["Notification" + s]).Distinct().Count());
            Assert.IsTrue(string.Format(labels["TaskSubmitted"], "execution-42").Contains("execution-42", StringComparison.Ordinal));
        }
    }
}
