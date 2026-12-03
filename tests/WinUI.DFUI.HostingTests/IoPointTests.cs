using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class IoPointTests
{
    [TestMethod]
    public void IoDefaultsToOfflineWithStableIdentity()
    { var point = new IndustrialIoPoint("DI-001"); Assert.AreEqual("DI-001", point.Id); Assert.AreEqual("", point.Label); Assert.AreEqual(IndustrialIoState.Offline, point.State); }
    [TestMethod]
    public void IoRejectsMissingOrOversizedIdentity()
    { foreach (string id in new[] { "", " ", "\t", new string('x', 129) }) Assert.Throws<ArgumentException>(() => new IndustrialIoPoint(id)); }
    [TestMethod]
    public void IoPreservesIdentityRatherThanTrimmingOrRenaming()
    { var point = new IndustrialIoPoint(" DI-001 ", "Door"); point.Label = "Valve"; point.State = IndustrialIoState.Normal; Assert.AreEqual(" DI-001 ", point.Id); }
    [TestMethod]
    public void IoDuplicateLabelsDoNotConflatePointIdentities()
    { var a = new IndustrialIoPoint("A", "Door"); var b = new IndustrialIoPoint("B", "Door"); Assert.AreNotEqual(a, b); Assert.AreNotEqual(a.Id, b.Id); }
    [TestMethod]
    public void IoCyclesAllFiveStatesOnTheSameInstance()
    { var point = new IndustrialIoPoint("A"); foreach (var state in Enum.GetValues<IndustrialIoState>()) { point.State = state; Assert.AreEqual(state, point.State); Assert.AreEqual("A", point.Id); } }
    [TestMethod]
    public void IoRejectsUnknownStatesBeforeMutating()
    { var point = new IndustrialIoPoint("A"); foreach (var state in new[] { (IndustrialIoState)(-1), (IndustrialIoState)5, (IndustrialIoState)int.MaxValue }) { Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.State = state); Assert.AreEqual(IndustrialIoState.Offline, point.State); } }
    [TestMethod]
    public void IoLabelsHaveABoundedLength()
    { var point = new IndustrialIoPoint("A", new string('a', 512)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.Label = new string('b', 513)); Assert.AreEqual(new string('a', 512), point.Label); }
    [TestMethod]
    public void IoDuplicateUpdateRaisesNoEvents()
    { var point = new IndustrialIoPoint("A", "Door"); int count = 0; point.PropertyChanged += (_, _) => count++; point.State = IndustrialIoState.Offline; point.Label = "Door"; point.UpdateAsync(IndustrialIoState.Offline, "Door").GetAwaiter().GetResult(); Assert.AreEqual(0, count); }
    [TestMethod]
    public void IoLabelChangeNotifiesOnlyAffectedProperties()
    { var point = new IndustrialIoPoint("A"); var names = new List<string?>(); point.PropertyChanged += (_, e) => names.Add(e.PropertyName); point.Label = "Valve"; CollectionAssert.AreEqual(new[] { "Label", "AccessibleText" }, names); }
    [TestMethod]
    public void IoStateChangeNotifiesTextSymbolAndAccessibleName()
    { var point = new IndustrialIoPoint("A"); var names = new List<string?>(); point.PropertyChanged += (_, e) => names.Add(e.PropertyName); point.State = IndustrialIoState.Pulse; CollectionAssert.AreEqual(new[] { "State", "StateText", "SymbolText", "AccessibleText" }, names); }
    [TestMethod]
    public async Task IoPublishesAnAtomicStateAndLabelSnapshot()
    { var point = new IndustrialIoPoint("A"); point.PropertyChanged += (_, _) => { Assert.AreEqual("Door", point.Label); Assert.AreEqual(IndustrialIoState.Warning, point.State); }; await point.UpdateAsync(IndustrialIoState.Warning, "Door").ConfigureAwait(false); }
    [TestMethod]
    public async Task IoInvalidAsyncUpdateCannotPartiallyChangeState()
    { var point = new IndustrialIoPoint("A", "old"); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.UpdateAsync(IndustrialIoState.Fault, new string('x', 513))); await point.UpdateAsync(IndustrialIoState.Normal).ConfigureAwait(false); Assert.AreEqual("old", point.Label); }
    [TestMethod]
    public async Task IoDefaultModelRejectsWorkerThreadMutation()
    { using var ui = new ShortcutTests.TestUi(); var point = await ui.EnqueueAsync(() => new IndustrialIoPoint("A")).ConfigureAwait(false); await Task.Run(() => { Assert.ThrowsExactly<InvalidOperationException>(() => point.State = IndustrialIoState.Fault); Assert.ThrowsExactly<InvalidOperationException>(() => point.UpdateAsync(IndustrialIoState.Normal)); }).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Offline, point.State); }
    [TestMethod]
    public async Task IoAttachedDispatcherPublishesOnItsUiThread()
    { using var ui = new ShortcutTests.TestUi(); var point = new IndustrialIoPoint("A", dispatcher: ui); int events = 0; point.PropertyChanged += (_, _) => { Assert.IsTrue(ui.HasThreadAccess); events++; }; await point.UpdateAsync(IndustrialIoState.Normal, "Door").ConfigureAwait(false); Assert.AreEqual(5, events); Assert.AreEqual("Door", point.Label); }
    [TestMethod]
    public async Task IoDispatcherRejectsDirectWorkerSetter()
    { using var ui = new ShortcutTests.TestUi(); var point = new IndustrialIoPoint("A", dispatcher: ui); Assert.ThrowsExactly<InvalidOperationException>(() => point.State = IndustrialIoState.Fault); await ui.EnqueueAsync(() => point.State = IndustrialIoState.Warning).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Warning, point.State); }
    [TestMethod]
    public void IoUnattachedDispatcherRejectsEvenOwnerUpdates()
    { var dispatcher = new HeldDispatcher { IsAttached = false }; var point = new IndustrialIoPoint("A", dispatcher: dispatcher); Assert.ThrowsExactly<InvalidOperationException>(() => point.UpdateAsync(IndustrialIoState.Normal)); Assert.IsNull(dispatcher.Pending); }
    [TestMethod]
    public async Task IoQueuedNullLabelKeepsLatestLabelAtDelivery()
    { var dispatcher = new HeldDispatcher(); var point = new IndustrialIoPoint("A", "old", dispatcher: dispatcher); Task update = point.UpdateAsync(IndustrialIoState.Normal); dispatcher.HasThreadAccess = true; point.Label = "latest"; dispatcher.Deliver(); await update.ConfigureAwait(false); Assert.AreEqual("latest", point.Label); Assert.AreEqual(IndustrialIoState.Normal, point.State); }
    [TestMethod]
    public async Task IoCanceledDispatchIsVisibleWithoutMutation()
    { var dispatcher = new HeldDispatcher(); var point = new IndustrialIoPoint("A", dispatcher: dispatcher); Task update = point.UpdateAsync(IndustrialIoState.Fault); dispatcher.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await update.ConfigureAwait(false)).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Offline, point.State); }

    private sealed class HeldDispatcher : IDfuiDispatcher
    {
        public bool IsAttached { get; set; } = true;
        public bool HasThreadAccess { get; set; }
        public Action? Pending { get; private set; }
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Attach(DispatcherQueue queue) => throw new NotSupportedException();
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) { Pending = action; return _completion.Task; }
        public Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        public void Deliver() { Pending!(); _completion.SetResult(); }
        public void Cancel() => _completion.SetCanceled();
    }
}
