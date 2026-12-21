// ============================================================================
// 文件名称 / File Name   : AlarmBannerTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 AlarmBanner 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for AlarmBanner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对报警列表和确认状态。
//                          Checks alarm display and acknowledgement using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 AlarmBanner 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for AlarmBanner.</para>
/// </summary>
[TestClass]
public sealed class AlarmBannerTests
{
    private static ServiceProvider Build(int capacity = 16) => new ServiceCollection().AddDfuiAlarms(options =>
    {
        options.Capacity = capacity;
        options.Definitions.Add(new("W", "Warning", "Line", DfuiAlarmSeverity.Warning));
        options.Definitions.Add(new("E", "Error", "Line", DfuiAlarmSeverity.Error));
        options.Definitions.Add(new("C", "Critical", "Line", DfuiAlarmSeverity.Critical));
    }).BuildServiceProvider();

    /// <summary>
    /// 在 AlarmBanner 场景下核对 <c>selection.Index</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Banner Empty And Single Occurrence Navigation Is Stable by comparing <c>selection.Index</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void BannerEmptyAndSingleOccurrenceNavigationIsStable()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        Assert.IsTrue(selection.Update(service.Read())); selection.Move(true); selection.Move(false);
        Assert.IsNull(selection.Current); Assert.AreEqual(0, selection.Count); Assert.AreEqual(0, selection.UnacknowledgedCount);
        service.SetActive("W", true, 1); selection.Update(service.Read()); var row = selection.Current;
        selection.Move(true); selection.Move(false); Assert.AreSame(row, selection.Current); Assert.AreEqual(0, selection.Index);
    }
    /// <summary>
    /// 在 AlarmBanner 场景下核对 <c>selection.UnacknowledgedCount</c>，期望结果为 <c>3</c>。
    /// <para>Checks that Banner Severity Orders First Selection And Navigation Wraps by comparing <c>selection.UnacknowledgedCount</c> with <c>3</c>.</para>
    /// </summary>
    [TestMethod]
    public void BannerSeverityOrdersFirstSelectionAndNavigationWraps()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>();
        foreach (string key in new[] { "W", "E", "C" }) service.SetActive(key, true, 1);
        var selection = new AlarmBannerSelection(); selection.Update(service.Read());
        Assert.AreEqual("C", selection.Current!.Definition.Key); selection.Move(true); Assert.AreEqual("E", selection.Current!.Definition.Key);
        selection.Move(true); Assert.AreEqual("W", selection.Current!.Definition.Key); selection.Move(true); Assert.AreEqual("C", selection.Current!.Definition.Key);
        selection.Move(false); Assert.AreEqual("W", selection.Current!.Definition.Key); Assert.AreEqual(3, selection.UnacknowledgedCount);
    }
    /// <summary>
    /// 验证 AlarmBannerTests 的场景 BannerRetainsCurrentIdentityWhenNewCriticalAlarmArrives，核对触发条件和可观察结果。
    /// <para>Checks that banner Retains Current Identity When New Critical Alarm Arrives.</para>
    /// </summary>
    [TestMethod]
    public void BannerRetainsCurrentIdentityWhenNewCriticalAlarmArrives()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var id = selection.Current!.Id;
        service.SetActive("C", true, 1); selection.Update(service.Read()); Assert.AreEqual(id, selection.Current!.Id); Assert.AreEqual(1, selection.Index);
        Assert.AreEqual(DfuiAlarmSeverity.Critical, selection.HighestUnacknowledgedSeverity);
        selection.Move(false); Assert.AreEqual("C", selection.Current!.Definition.Key);
    }
    /// <summary>
    /// 验证 AlarmBannerTests 的场景 BannerRecoveredUnacknowledgedRemainsAndAcknowledgmentClosesIt，核对触发条件和可观察结果。
    /// <para>Checks that banner Recovered Unacknowledged Remains And Acknowledgment Closes It.</para>
    /// </summary>
    [TestMethod]
    public void BannerRecoveredUnacknowledgedRemainsAndAcknowledgmentClosesIt()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var old = selection.Current!;
        service.SetActive("W", false, 2); selection.Update(service.Read()); Assert.AreEqual(old.Id, selection.Current!.Id); Assert.IsFalse(selection.Current.IsActive); Assert.AreEqual(1, selection.UnacknowledgedCount);
        service.Acknowledge(old.Id, "operator"); selection.Update(service.Read()); Assert.AreEqual(0, selection.Count); Assert.IsNull(selection.Current);
    }
    /// <summary>
    /// 在 AlarmBanner 场景下核对 <c>selection.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Banner Acknowledged Active Alarm Remains Until Device Recovers by comparing <c>selection.Count</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void BannerAcknowledgedActiveAlarmRemainsUntilDeviceRecovers()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var old = selection.Current!;
        service.Acknowledge(old.Id, "operator"); selection.Update(service.Read()); Assert.AreEqual(1, selection.Count); Assert.AreEqual(0, selection.UnacknowledgedCount);
        Assert.IsTrue(selection.Current!.IsActive && selection.Current.IsAcknowledged); Assert.AreNotSame(old, selection.Current);
        service.SetActive("W", false, 2); selection.Update(service.Read()); Assert.AreEqual(0, selection.Count);
    }
    /// <summary>
    /// 在 AlarmBanner 场景下核对 <c>selection.UnacknowledgedCount</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Banner Late Acknowledgment Cannot Confirm New Occurrence by comparing <c>selection.UnacknowledgedCount</c> with <c>1</c>.</para>
    /// </summary>
    [TestMethod]
    public void BannerLateAcknowledgmentCannotConfirmNewOccurrence()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var displayed = selection.Current!;
        service.SetActive("W", false, 2); service.SetActive("W", true, 3); service.Acknowledge(displayed.Id, "operator"); selection.Update(service.Read());
        Assert.AreNotEqual(displayed.Id, selection.Current!.Id); Assert.IsFalse(selection.Current.IsAcknowledged); Assert.AreEqual(1, selection.UnacknowledgedCount);
    }
    /// <summary>
    /// 在 AlarmBanner 场景下核对 <c>selection.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Banner Closed Selection Falls Back To Highest Severity by comparing <c>selection.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod]
    public void BannerClosedSelectionFallsBackToHighestSeverity()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        foreach (string key in new[] { "W", "E", "C" }) service.SetActive(key, true, 1);
        selection.Update(service.Read()); selection.Move(true); var selected = selection.Current!;
        service.Acknowledge(selected.Id, "operator"); service.SetActive("E", false, 2); selection.Update(service.Read());
        Assert.AreEqual("C", selection.Current!.Definition.Key); Assert.AreEqual(2, selection.Count);
    }
    /// <summary>
    /// 验证 AlarmBannerTests 的场景 BannerResetAcceptsSameRevisionFromAnotherHost，核对触发条件和可观察结果。
    /// <para>Checks that banner Reset Accepts Same Revision From Another Host.</para>
    /// </summary>
    [TestMethod]
    public void BannerResetAcceptsSameRevisionFromAnotherHost()
    {
        using var first = Build(); using var second = Build(); var a = first.GetRequiredService<IDfuiAlarmService>(); var b = second.GetRequiredService<IDfuiAlarmService>();
        a.SetActive("W", true, 1); b.SetActive("E", true, 1); var selection = new AlarmBannerSelection(); selection.Update(a.Read());
        Assert.IsFalse(selection.Update(a.Read())); selection.Reset(); Assert.IsNull(selection.Current); Assert.AreEqual(0, selection.UnacknowledgedCount);
        Assert.IsTrue(selection.Update(b.Read())); Assert.AreEqual("E", selection.Current!.Definition.Key);
    }
    /// <summary>
    /// 验证 AlarmBannerTests 的场景 AlarmIdleReadsReuseImmutableSnapshotAndTransitionsInvalidateIt，核对触发条件和可观察结果。
    /// <para>Checks that alarm Idle Reads Reuse Immutable Snapshot And Transitions Invalidate It.</para>
    /// </summary>
    [TestMethod]
    public void AlarmIdleReadsReuseImmutableSnapshotAndTransitionsInvalidateIt()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var empty = service.Read();
        for (int i = 0; i < 10000; i++) Assert.AreSame(empty, service.Read());
        service.SetActive("W", true, 1); var raised = service.Read(); Assert.AreNotSame(empty, raised); Assert.AreEqual(0, empty.Entries.Count);
        service.SetActive("W", true, 2); Assert.AreSame(raised, service.Read());
        service.Acknowledge(raised.Entries[0].Id, "operator"); var acknowledged = service.Read(); Assert.AreNotSame(raised, acknowledged); Assert.IsFalse(raised.Entries[0].IsAcknowledged);
        service.SetActive("W", false, 3); Assert.AreNotSame(acknowledged, service.Read());
    }
    /// <summary>
    /// 检查 AlarmBanner 场景结束时 <c>before.Entries[0].IsAcknowledged</c> 为假。
    /// <para>Checks that Banner Background Transitions Are Read As Consistent Snapshots. The final condition <c>before.Entries[0].IsAcknowledged</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BannerBackgroundTransitionsAreReadAsConsistentSnapshots()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        await Task.Run(() => { for (int i = 0; i < 1000; i++) service.SetActive("W", true, i + 1); }).ConfigureAwait(false);
        selection.Update(service.Read()); Assert.AreEqual(1, selection.Count); var before = service.Read();
        await Task.Run(() => service.Acknowledge(selection.Current!.Id, "network-operator")).ConfigureAwait(false);
        selection.Update(service.Read()); Assert.AreEqual(0, selection.UnacknowledgedCount); Assert.IsTrue(selection.Current!.IsActive); Assert.IsFalse(before.Entries[0].IsAcknowledged);
    }
}
