using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Gallery.Samples.Legacy;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class WorkspaceTests
{
    private static IndustrialWorkspaceDocument Doc(string id, bool canClose = true) => new(id, "Document " + id, new object(), canClose);
    private static IndustrialWorkspaceModel Model()
    { var m = new IndustrialWorkspaceModel(); m.Open(Doc("A")); m.Open(Doc("B")); m.Open(Doc("C"), IndustrialWorkspacePane.Secondary); return m; }
    private static string[] Ids(IndustrialWorkspaceModel m, IndustrialWorkspacePane pane = IndustrialWorkspacePane.Primary) => m.Documents.Where(t => t.Pane == pane).Select(t => t.Document.Id).ToArray();
    private static IndustrialWorkspacePlacement Placement(string id, IndustrialWorkspacePane pane = IndustrialWorkspacePane.Primary, bool pinned = false) => new() { Id = id, Pane = pane, IsPinned = pinned };

    [TestMethod]
    public void WorkspaceDocumentValidatesStableIdAndBoundedTitle()
    {
        foreach (string id in new[] { "", " ", " A", "A ", "A\nB", new string('a', 129) }) Assert.Throws<ArgumentException>(() => Doc(id));
        Assert.AreEqual(128, Doc(new string('a', 128)).Id.Length);
        foreach (string title in new[] { "", " ", new string('x', 513) }) Assert.Throws<ArgumentException>(() => new IndustrialWorkspaceDocument("A", title));
        Assert.AreEqual(512, new IndustrialWorkspaceDocument("A", new string('x', 512)).Title.Length);
    }
    [TestMethod]
    public void WorkspaceStartsEmptyAndSinglePane()
    { var m = new IndustrialWorkspaceModel(); Assert.AreEqual(0, m.Documents.Count); Assert.IsFalse(m.IsSplit); Assert.IsNull(m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(0L, m.Revision); }
    [TestMethod]
    public void WorkspaceOpeningSelectsAndSecondaryOpeningSplits()
    { var m = Model(); CollectionAssert.AreEqual(new[] { "A", "B" }, Ids(m)); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); Assert.IsTrue(m.IsSplit); Assert.AreEqual(IndustrialWorkspacePane.Secondary, m.ActivePane); }
    [TestMethod]
    public void WorkspaceDuplicateOpenActivatesOriginalWithoutReplacingView()
    { var m = Model(); var original = m.Documents[0].Document; Assert.IsFalse(m.Open(Doc("A"), IndustrialWorkspacePane.Secondary)); Assert.AreEqual(3, m.Documents.Count); Assert.AreSame(original, m.Documents[0].Document); Assert.AreEqual("A", m.PrimarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); }
    [TestMethod]
    public void WorkspaceIdsAreOrdinalAndIndependentOfTitles()
    { var m = new IndustrialWorkspaceModel(); m.Open(new("A", "Same")); m.Open(new("a", "Same")); Assert.AreEqual(2, m.Documents.Count); Assert.IsTrue(m.Select("A")); Assert.AreEqual("A", m.PrimarySelectedId); }
    [TestMethod]
    public void WorkspaceHasAFiniteDocumentLimit()
    { var m = new IndustrialWorkspaceModel(); for (int i = 0; i < IndustrialWorkspaceModel.MaximumDocumentCount; i++) m.Open(Doc(i.ToString())); Assert.ThrowsExactly<InvalidOperationException>(() => m.Open(Doc("extra"))); Assert.IsFalse(m.Open(Doc("0"))); Assert.AreEqual(128, m.Documents.Count); }
    [TestMethod]
    public void WorkspacePinningDoesNotReorderAndAllClosePathsShareProtection()
    { var m = Model(); m.SetPinned("A", true); CollectionAssert.AreEqual(new[] { "A", "B" }, Ids(m)); Assert.IsFalse(m.Documents[0].CanClose); Assert.IsFalse(m.Close("A")); m.SetPinned("A", false); Assert.IsTrue(m.Documents[0].CanClose); Assert.IsTrue(m.Close("A")); }
    [TestMethod]
    public void WorkspacePermanentProtectionSurvivesUnpinAndMove()
    { var m = new IndustrialWorkspaceModel(); m.Open(Doc("A", false)); m.SetPinned("A", true); m.SetPinned("A", false); m.Move("A", IndustrialWorkspacePane.Secondary); Assert.IsFalse(m.Close("A")); Assert.IsFalse(m.Documents[0].CanClose); }
    [TestMethod]
    public void WorkspaceClosingSelectedDocumentChoosesNextThenPrevious()
    { var m = Model(); m.Open(Doc("D")); m.Select("B"); m.Close("B"); Assert.AreEqual("D", m.PrimarySelectedId); m.Close("D"); Assert.AreEqual("A", m.PrimarySelectedId); m.Close("A"); Assert.IsNull(m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); }
    [TestMethod]
    public void WorkspaceClosingUnselectedDocumentPreservesSelections()
    { var m = Model(); m.Close("A"); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Secondary, m.ActivePane); }
    [TestMethod]
    public void WorkspaceMissingDocumentOperationsAreNoOps()
    { var m = Model(); long revision = m.Revision; Assert.IsFalse(m.Close("missing")); Assert.IsFalse(m.SetPinned("missing", true)); Assert.IsFalse(m.Select("missing")); Assert.IsFalse(m.Move("missing", IndustrialWorkspacePane.Secondary)); Assert.AreEqual(revision, m.Revision); }
    [TestMethod]
    public void WorkspaceSelectedMoveIsOneTransactionAndKeepsRuntimeContent()
    { var m = Model(); object? view = m.Documents[1].Document.Content; int changes = 0; m.Changed += (_, _) => changes++; m.Move("B", IndustrialWorkspacePane.Secondary, 0); Assert.AreEqual(1, changes); Assert.AreEqual("A", m.PrimarySelectedId); Assert.AreEqual("B", m.SecondarySelectedId); CollectionAssert.AreEqual(new[] { "B", "C" }, Ids(m, IndustrialWorkspacePane.Secondary)); Assert.AreSame(view, m.Documents.Single(t => t.Document.Id == "B").Document.Content); }
    [TestMethod]
    public void WorkspaceUnselectedMovePreservesSourceSelection()
    { var m = Model(); m.Move("A", IndustrialWorkspacePane.Secondary); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("A", m.SecondarySelectedId); }
    [TestMethod]
    public void WorkspaceMovingTheLastDocumentLeavesAnExplicitEmptyPane()
    { var m = Model(); m.Move("C", IndustrialWorkspacePane.Primary); Assert.IsNull(m.SecondarySelectedId); Assert.IsTrue(m.IsSplit); CollectionAssert.AreEqual(new[] { "A", "B", "C" }, Ids(m)); }
    [TestMethod]
    public void WorkspaceReorderUsesFinalPaneIndexAndPreservesPin()
    { var m = Model(); m.SetPinned("A", true); m.Move("A", IndustrialWorkspacePane.Primary, 1); CollectionAssert.AreEqual(new[] { "B", "A" }, Ids(m)); Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); Assert.AreEqual("A", m.PrimarySelectedId); }
    [TestMethod]
    public void WorkspaceInvalidMoveIsAtomic()
    { var m = Model(); string before = JsonSerializer.Serialize(m.CaptureLayout()); foreach (int i in new[] { -2, 2, int.MaxValue }) Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Move("A", IndustrialWorkspacePane.Secondary, i)); Assert.AreEqual(before, JsonSerializer.Serialize(m.CaptureLayout())); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Move("A", (IndustrialWorkspacePane)9)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Open(Doc("D"), (IndustrialWorkspacePane)9)); }
    [TestMethod]
    public void WorkspaceRepeatedPinSelectionAndMoveDoNotRaiseDuplicateEvents()
    { var m = Model(); int changes = 0; m.Changed += (_, _) => changes++; m.Select("C"); m.SetPinned("A", false); m.Move("C", IndustrialWorkspacePane.Secondary, 0); m.SetSplit(true); Assert.AreEqual(0, changes); }
    [TestMethod]
    public void WorkspaceMergePreservesOrderPinAndActiveSecondaryDocument()
    { var m = Model(); m.SetPinned("C", true); m.SetSplit(false); CollectionAssert.AreEqual(new[] { "A", "B", "C" }, Ids(m)); Assert.AreEqual("C", m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); Assert.IsTrue(m.Documents[2].IsPinned); Assert.IsFalse(m.IsSplit); }
    [TestMethod]
    public void WorkspaceMergePreservesActivePrimarySelection()
    { var m = Model(); m.Select("A"); m.SetSplit(false); Assert.AreEqual("A", m.PrimarySelectedId); }
    [TestMethod]
    public void WorkspaceSnapshotAndDocumentViewsDoNotAliasSubsequentChanges()
    { var m = Model(); var tabs = m.Documents; var layout = m.CaptureLayout(); m.Move("A", IndustrialWorkspacePane.Secondary); m.Close("B"); Assert.AreEqual(3, tabs.Count); Assert.AreEqual(IndustrialWorkspacePane.Primary, tabs[0].Pane); Assert.AreEqual(3, layout.Documents.Count); Assert.AreEqual(IndustrialWorkspacePane.Primary, layout.Documents[0].Pane); Assert.ThrowsExactly<NotSupportedException>(() => ((IList<IndustrialWorkspaceTab>)tabs).Clear()); }
    [TestMethod]
    public void WorkspaceLayoutSerializesOnlyStablePresentationData()
    { var m = new IndustrialWorkspaceModel(); m.Open(new("A", "SECRET_TITLE", new { Password = "SECRET_CONTENT" })); string json = JsonSerializer.Serialize(m.CaptureLayout()); Assert.IsFalse(json.Contains("SECRET", StringComparison.Ordinal)); Assert.IsFalse(json.Contains("Content", StringComparison.Ordinal)); Assert.IsFalse(json.Contains("Title", StringComparison.Ordinal)); }
    [TestMethod]
    public void WorkspaceRestoresPaneOrderPinsSelectionsAndRuntimeDocuments()
    { var original = Model(); original.SetPinned("C", true); original.Move("A", IndustrialWorkspacePane.Secondary, 0); original.Select("C"); var m = new IndustrialWorkspaceModel(); var docs = original.Documents.Select(t => t.Document).ToArray(); Assert.IsTrue(m.TryRestoreLayout(JsonSerializer.Deserialize<IndustrialWorkspaceLayout>(JsonSerializer.Serialize(original.CaptureLayout()))!, docs)); Assert.AreEqual(JsonSerializer.Serialize(original.CaptureLayout()), JsonSerializer.Serialize(m.CaptureLayout())); Assert.AreSame(docs[0], m.Documents[0].Document); }
    [TestMethod]
    public void WorkspaceRestoreSkipsMissingDocumentsWithoutOpeningUnlistedOnes()
    { var m = new IndustrialWorkspaceModel(); Assert.IsTrue(m.TryRestoreLayout(new() { Documents = new[] { Placement("missing"), Placement("A") }, PrimarySelectedId = "missing" }, new[] { Doc("A"), Doc("B") })); CollectionAssert.AreEqual(new[] { "A" }, Ids(m)); Assert.AreEqual("A", m.PrimarySelectedId); }
    [TestMethod]
    public void WorkspaceRestoreSinglePaneNormalizesSecondaryDocuments()
    { var m = new IndustrialWorkspaceModel(); Assert.IsTrue(m.TryRestoreLayout(new() { Documents = new[] { Placement("A", IndustrialWorkspacePane.Secondary) }, ActivePane = IndustrialWorkspacePane.Secondary }, new[] { Doc("A") })); Assert.IsFalse(m.IsSplit); Assert.AreEqual("A", m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); }
    [TestMethod]
    public void WorkspaceUnknownOrMalformedLayoutsLeaveCurrentStateIntact()
    {
        var m = Model(); string before = JsonSerializer.Serialize(m.CaptureLayout());
        foreach (var layout in new IndustrialWorkspaceLayout[] { new() { Version = 2 }, new() { Documents = null! }, new() { ActivePane = (IndustrialWorkspacePane)8 }, new() { Documents = new[] { Placement("A"), Placement("A") } }, new() { Documents = new[] { Placement("A", (IndustrialWorkspacePane)8) } }, new() { Documents = new[] { Placement(" ") } }, new() { Documents = new IndustrialWorkspacePlacement[] { null! } }, new() { PrimarySelectedId = " " }, new() { Documents = Enumerable.Range(0, 129).Select(i => Placement(i.ToString())).ToArray() } })
        { Assert.IsFalse(m.TryRestoreLayout(layout, new[] { Doc("A") })); Assert.AreEqual(before, JsonSerializer.Serialize(m.CaptureLayout())); }
    }
    [TestMethod]
    public void WorkspaceRestoreRejectsDuplicateRuntimeIdentitiesWithoutMutation()
    { var m = Model(); long revision = m.Revision; Assert.ThrowsExactly<ArgumentException>(() => m.TryRestoreLayout(new(), new[] { Doc("A"), Doc("A") })); Assert.ThrowsExactly<ArgumentException>(() => m.TryRestoreLayout(new(), new IndustrialWorkspaceDocument[] { null! })); Assert.AreEqual(revision, m.Revision); }
    [TestMethod]
    public void WorkspaceEmptyRestoreClearsSelectionsAndNotifiesOnce()
    { var m = Model(); int events = 0; m.Changed += (_, _) => events++; Assert.IsTrue(m.TryRestoreLayout(new(), [])); Assert.AreEqual(1, events); Assert.AreEqual(0, m.Documents.Count); Assert.IsNull(m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); }
    [TestMethod]
    public void WorkspaceChangesAreCommittedBeforeReentrantObservers()
    { var m = Model(); int events = 0; m.Changed += (_, _) => { events++; if (events == 1) { Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); m.Move("A", IndustrialWorkspacePane.Secondary); } }; m.SetPinned("A", true); Assert.AreEqual(2, events); Assert.AreEqual("A", m.SecondarySelectedId); Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); }

    [TestMethod]
    public async Task WorkspaceStoreRequiresSuccessfulLoadBeforeQueueing()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); Assert.ThrowsExactly<InvalidOperationException>(() => store.QueueSave(Model().CaptureLayout())); Assert.IsNull(await store.LoadAsync()); store.QueueSave(Model().CaptureLayout()); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    [TestMethod]
    public async Task WorkspaceStoreCoalescesBurstAndOwnsDetachedSnapshots()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); var m = Model(); for (int i = 0; i < 100; i++) { m.SetPinned("A", i % 2 == 0); store.QueueSave(m.CaptureLayout()); } await store.FlushAsync(); Assert.IsTrue(config.Writes < 100); Assert.AreEqual(JsonSerializer.Serialize(m.CaptureLayout(), new JsonSerializerOptions(JsonSerializerDefaults.Web)), config.Settings.CustomSections["Dfui.Workspace.test"].GetRawText()); }
    [TestMethod]
    public async Task WorkspaceStoreKeepsIndependentKeysAndOtherConfigSections()
    { var config = new Config(); config.Settings.CustomSections["business"] = JsonSerializer.SerializeToElement("keep"); await using var a = new IndustrialWorkspaceLayoutStore(config, "A"); await using var b = new IndustrialWorkspaceLayoutStore(config, "B"); await Task.WhenAll(a.LoadAsync(), b.LoadAsync()); a.QueueSave(Model().CaptureLayout()); b.QueueSave(new()); await Task.WhenAll(a.FlushAsync(), b.FlushAsync()); Assert.AreEqual(3, config.Settings.CustomSections.Count); Assert.AreEqual("keep", config.Settings.CustomSections["business"].GetString()); }
    [TestMethod]
    public async Task WorkspaceStorePreservesUnsupportedOrMalformedStoredLayouts()
    {
        foreach (string json in new[] { "null", "[]", "{}", "{\"documents\":[]}", "{\"version\":9}", "{\"version\":99,\"version\":1}", "{\"version\":1,\"Version\":99}", "{\"version\":1,\"documents\":[{\"id\":\"A\"},{\"id\":\"A\"}]}" })
        { var config = new Config(); config.Settings.CustomSections["Dfui.Workspace.test"] = JsonDocument.Parse(json).RootElement.Clone(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.LoadAsync()); Assert.ThrowsExactly<InvalidOperationException>(() => store.QueueSave(new())); Assert.AreEqual(json, config.Settings.CustomSections["Dfui.Workspace.test"].GetRawText()); Assert.AreEqual(0, config.Writes); }
    }
    [TestMethod]
    public async Task WorkspaceStoreReadsDetachedLayoutAndRoundTripsRestart()
    { var config = new Config(); var expected = Model().CaptureLayout(); await using (var first = new IndustrialWorkspaceLayoutStore(config, "test")) { await first.LoadAsync(); first.QueueSave(expected); } await using var second = new IndustrialWorkspaceLayoutStore(config, "test"); var one = await second.LoadAsync(); var two = await second.LoadAsync(); Assert.AreNotSame(one, two); Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(two)); }
    [TestMethod]
    public async Task WorkspaceStoreFailedWritesRemainPendingForExplicitRetry()
    { var config = new Config { FailWrites = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync()); Assert.IsNotNull(store.LastSaveError); config.FailWrites = false; await store.FlushAsync(); Assert.IsNull(store.LastSaveError); Assert.AreEqual(1, config.Writes); await store.DisposeAsync(); }
    [TestMethod]
    public async Task WorkspaceStoreDoesNotOverwriteNewerSchemaIntroducedAfterLoad()
    { var config = new Config(); var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); config.Settings.CustomSections["Dfui.Workspace.test"] = JsonSerializer.SerializeToElement(new { version = 42 }); store.QueueSave(Model().CaptureLayout()); await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync()); Assert.AreEqual(42, config.Settings.CustomSections["Dfui.Workspace.test"].GetProperty("version").GetInt32()); await Assert.ThrowsExactlyAsync<IOException>(() => store.DisposeAsync().AsTask()); }
    [TestMethod]
    public async Task WorkspaceStoreCancelledWaitDoesNotDiscardAcceptedWrite()
    { var config = new Config { HoldWrites = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); await Assert.ThrowsAsync<OperationCanceledException>(() => store.FlushAsync(cancelled.Token)); config.ReleaseWrite.TrySetResult(); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    [TestMethod]
    public async Task WorkspaceStoreRetainsLatestUpdateArrivingDuringAnOlderWrite()
    { var config = new Config { HoldWrites = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); var m = Model(); store.QueueSave(m.CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); m.SetPinned("A", true); store.QueueSave(m.CaptureLayout()); config.ReleaseWrite.TrySetResult(); await store.FlushAsync(); Assert.AreEqual(2, config.Writes); Assert.AreEqual(JsonSerializer.Serialize(m.CaptureLayout()), JsonSerializer.Serialize(await store.LoadAsync())); Assert.IsTrue(config.Settings.CustomSections["Dfui.Workspace.test"].GetProperty("documents")[0].GetProperty("isPinned").GetBoolean()); }
    [TestMethod]
    public async Task WorkspaceStoreInvokesEvenSynchronousCustomIoAwayFromCaller()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); int caller = Environment.CurrentManagedThreadId; using var entered = new ManualResetEventSlim(); config.OnLoad = () => { Assert.AreNotEqual(caller, Environment.CurrentManagedThreadId); entered.Set(); }; Task load = store.LoadAsync(); Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5))); await load; store.QueueSave(new()); await store.FlushAsync(); }
    [TestMethod]
    public async Task WorkspaceStoreDisposeFlushesFinalAcceptedStateAndIsIdempotent()
    { var config = new Config(); var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await store.DisposeAsync(); await store.DisposeAsync(); Assert.AreEqual(1, config.Writes); Assert.ThrowsExactly<ObjectDisposedException>(() => store.QueueSave(new())); await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => store.LoadAsync()); }

    [TestMethod]
    public async Task WorkspaceStoreTransientLoadFailureCanBeRetried()
    { var config = new Config { FailLoads = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await Assert.ThrowsExactlyAsync<IOException>(() => store.LoadAsync()); config.FailLoads = false; Assert.IsNull(await store.LoadAsync()); store.QueueSave(Model().CaptureLayout()); await store.FlushAsync(); Assert.IsNotNull(await store.LoadAsync()); }
    [TestMethod]
    public async Task WorkspaceStoreCancelledLoadWaitDoesNotCancelSharedLoad()
    { var config = new Config { HoldLoads = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); using var cancelled = new CancellationTokenSource(); Task load = store.LoadAsync(cancelled.Token); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); cancelled.Cancel(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); config.ReleaseLoad.TrySetResult(); Assert.IsNull(await store.LoadAsync()); store.QueueSave(new()); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    [TestMethod]
    public async Task WorkspaceStoreDisposeWaitsForInFlightLoad()
    { var config = new Config { HoldLoads = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test"); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); Task disposal = store.DisposeAsync().AsTask(); await Task.Delay(30); Assert.IsFalse(disposal.IsCompleted); config.ReleaseLoad.TrySetResult(); await load; await disposal; Assert.AreEqual(0, config.Writes); }
    [TestMethod]
    public async Task WorkspaceStoreBoundsShutdownAndRejectsLateLoadPublication()
    { var config = new Config { HoldLoads = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseLoad.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); Assert.ThrowsExactly<ObjectDisposedException>(() => store.QueueSave(new())); }
    [TestMethod]
    public async Task WorkspaceStoreBoundsShutdownAndPreventsLateUncooperativeMutation()
    { var config = new Config { HoldWrites = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseWrite.TrySetResult(); await config.WriteExited.Task.WaitAsync(TimeSpan.FromSeconds(5)); Assert.AreEqual(0, config.Writes); Assert.AreEqual(0, config.Settings.CustomSections.Count); }
    [TestMethod]
    public void WorkspaceStoreRejectsUnboundedShutdownTimeouts()
    { foreach (var duration in new[] { TimeSpan.Zero, TimeSpan.FromMilliseconds(-1), TimeSpan.FromMinutes(2) }) Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndustrialWorkspaceLayoutStore(new Config(), "test", duration)); }
    [TestMethod]
    public async Task WorkspaceStoreThrowingCancellationCallbackDoesNotReplaceShutdownTimeout()
    { var config = new Config { HoldLoads = true, OnCancel = () => throw new InvalidOperationException("Fixture callback failure") }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseLoad.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); }
    [TestMethod]
    public async Task WorkspaceStoreBlockingCancellationCallbackDoesNotBlockWindowShutdown()
    {
        using var release = new ManualResetEventSlim(); using var entered = new ManualResetEventSlim();
        var config = new Config { HoldLoads = true, OnCancel = () => { entered.Set(); release.Wait(TimeSpan.FromSeconds(5)); } };
        var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        try { await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2))); Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(2))); }
        finally { release.Set(); config.ReleaseLoad.TrySetResult(); }
        await Assert.ThrowsAsync<OperationCanceledException>(() => load);
    }

    [TestMethod]
    public async Task WorkspaceGalleryShutdownWithoutOpeningPageDoesNotWriteDefaults()
    { var config = new Config(); await using var persistence = new WorkspaceGalleryPersistence(config); var lifetime = new WorkspaceGalleryLifetime(persistence); await lifetime.StartAsync(CancellationToken.None); await lifetime.StopAsync(CancellationToken.None); Assert.AreEqual(0, config.Writes); Assert.IsFalse(persistence.TryQueueSave(new())); }
    [TestMethod]
    public async Task WorkspaceGalleryHostStopFlushesFinalAcceptedSnapshotAndStopsAcceptance()
    { var config = new Config(); await using var persistence = new WorkspaceGalleryPersistence(config); await persistence.LoadAsync(); Assert.IsTrue(persistence.TryQueueSave(Model().CaptureLayout())); await new WorkspaceGalleryLifetime(persistence).StopAsync(CancellationToken.None); Assert.AreEqual(1, config.Writes); Assert.IsFalse(persistence.TryQueueSave(new())); Assert.AreEqual(3, config.Settings.CustomSections["Dfui.Workspace.Gallery"].GetProperty("documents").GetArrayLength()); }
    [TestMethod]
    public async Task WorkspaceGalleryDisposalStopsAcceptanceAndDrainsPendingChanges()
    { var config = new Config(); var persistence = new WorkspaceGalleryPersistence(config); await persistence.LoadAsync(); persistence.TryQueueSave(Model().CaptureLayout()); await persistence.DisposeAsync(); await persistence.DisposeAsync(); Assert.IsFalse(persistence.TryQueueSave(new())); Assert.AreEqual(1, config.Writes); }

    private sealed class Config : IDfuiConfigStore
    {
        public DfuiAppSettings Settings { get; } = new();
        private readonly SemaphoreSlim _gate = new(1, 1);
        public bool FailWrites, HoldWrites, FailLoads, HoldLoads;
        public int Writes;
        public Action? OnLoad;
        public Action? OnCancel;
        public TaskCompletionSource WriteEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseWrite { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource WriteExited { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource LoadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseLoad { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string FilePath => "unused";
        public DfuiAppSettings Current => Settings;
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        public async Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default) { using var registration = cancellationToken.Register(() => OnCancel?.Invoke()); OnLoad?.Invoke(); LoadEntered.TrySetResult(); if (HoldLoads) await ReleaseLoad.Task.ConfigureAwait(false); if (FailLoads) throw new IOException("Fixture load failure"); return Settings; }
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public async Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default)
        { await _gate.WaitAsync(cancellationToken).ConfigureAwait(false); try { WriteEntered.TrySetResult(); if (HoldWrites) await ReleaseWrite.Task.ConfigureAwait(false); if (FailWrites) throw new IOException("Fixture disk failure"); mutate(Settings); Writes++; } finally { _gate.Release(); WriteExited.TrySetResult(); } }
        public T GetSection<T>(string key, T defaultValue) => throw new NotSupportedException();
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
