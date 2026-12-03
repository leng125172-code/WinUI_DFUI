using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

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

    [TestMethod]
    public void BannerEmptyAndSingleOccurrenceNavigationIsStable()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        Assert.IsTrue(selection.Update(service.Read())); selection.Move(true); selection.Move(false);
        Assert.IsNull(selection.Current); Assert.AreEqual(0, selection.Count); Assert.AreEqual(0, selection.UnacknowledgedCount);
        service.SetActive("W", true, 1); selection.Update(service.Read()); var row = selection.Current;
        selection.Move(true); selection.Move(false); Assert.AreSame(row, selection.Current); Assert.AreEqual(0, selection.Index);
    }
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
    [TestMethod]
    public void BannerRetainsCurrentIdentityWhenNewCriticalAlarmArrives()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var id = selection.Current!.Id;
        service.SetActive("C", true, 1); selection.Update(service.Read()); Assert.AreEqual(id, selection.Current!.Id); Assert.AreEqual(1, selection.Index);
        Assert.AreEqual(DfuiAlarmSeverity.Critical, selection.HighestUnacknowledgedSeverity);
        selection.Move(false); Assert.AreEqual("C", selection.Current!.Definition.Key);
    }
    [TestMethod]
    public void BannerRecoveredUnacknowledgedRemainsAndAcknowledgmentClosesIt()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var old = selection.Current!;
        service.SetActive("W", false, 2); selection.Update(service.Read()); Assert.AreEqual(old.Id, selection.Current!.Id); Assert.IsFalse(selection.Current.IsActive); Assert.AreEqual(1, selection.UnacknowledgedCount);
        service.Acknowledge(old.Id, "operator"); selection.Update(service.Read()); Assert.AreEqual(0, selection.Count); Assert.IsNull(selection.Current);
    }
    [TestMethod]
    public void BannerAcknowledgedActiveAlarmRemainsUntilDeviceRecovers()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var old = selection.Current!;
        service.Acknowledge(old.Id, "operator"); selection.Update(service.Read()); Assert.AreEqual(1, selection.Count); Assert.AreEqual(0, selection.UnacknowledgedCount);
        Assert.IsTrue(selection.Current!.IsActive && selection.Current.IsAcknowledged); Assert.AreNotSame(old, selection.Current);
        service.SetActive("W", false, 2); selection.Update(service.Read()); Assert.AreEqual(0, selection.Count);
    }
    [TestMethod]
    public void BannerLateAcknowledgmentCannotConfirmNewOccurrence()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        service.SetActive("W", true, 1); selection.Update(service.Read()); var displayed = selection.Current!;
        service.SetActive("W", false, 2); service.SetActive("W", true, 3); service.Acknowledge(displayed.Id, "operator"); selection.Update(service.Read());
        Assert.AreNotEqual(displayed.Id, selection.Current!.Id); Assert.IsFalse(selection.Current.IsAcknowledged); Assert.AreEqual(1, selection.UnacknowledgedCount);
    }
    [TestMethod]
    public void BannerClosedSelectionFallsBackToHighestSeverity()
    {
        using var provider = Build(); var service = provider.GetRequiredService<IDfuiAlarmService>(); var selection = new AlarmBannerSelection();
        foreach (string key in new[] { "W", "E", "C" }) service.SetActive(key, true, 1);
        selection.Update(service.Read()); selection.Move(true); var selected = selection.Current!;
        service.Acknowledge(selected.Id, "operator"); service.SetActive("E", false, 2); selection.Update(service.Read());
        Assert.AreEqual("C", selection.Current!.Definition.Key); Assert.AreEqual(2, selection.Count);
    }
    [TestMethod]
    public void BannerResetAcceptsSameRevisionFromAnotherHost()
    {
        using var first = Build(); using var second = Build(); var a = first.GetRequiredService<IDfuiAlarmService>(); var b = second.GetRequiredService<IDfuiAlarmService>();
        a.SetActive("W", true, 1); b.SetActive("E", true, 1); var selection = new AlarmBannerSelection(); selection.Update(a.Read());
        Assert.IsFalse(selection.Update(a.Read())); selection.Reset(); Assert.IsNull(selection.Current); Assert.AreEqual(0, selection.UnacknowledgedCount);
        Assert.IsTrue(selection.Update(b.Read())); Assert.AreEqual("E", selection.Current!.Definition.Key);
    }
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
