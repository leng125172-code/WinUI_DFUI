using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Gallery.Samples.Legacy.Logging;
namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class LogBufferTests
{
    private static ServiceProvider Build(int capacity = 10, int limit = 64, LogLevel minimum = LogLevel.Trace)
    { var services = new ServiceCollection(); services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace)); services.AddDfuiLogBuffer(o => { o.Capacity = capacity; o.MaximumTextLength = limit; o.MinimumLevel = minimum; }); return services.BuildServiceProvider(); }
    private static void Write(IDfuiLogBuffer b, string text, LogLevel level = LogLevel.Information, string category = "device", string? error = null) => b.Write(level, category, text, error, 42);
    [TestMethod]
    public void LogRegistrationIsIdempotentAndHostsRemainIsolated()
    {
        var services = new ServiceCollection(); services.AddDfuiLogBuffer(o => o.Capacity = 7); services.AddDfuiLogBuffer(o => o.MaximumTextLength = 128);
        using var first = services.BuildServiceProvider(); using var second = services.BuildServiceProvider();
        Assert.AreEqual(1, first.GetServices<ILoggerProvider>().Count());
        var buffer = first.GetRequiredService<IDfuiLogBuffer>(); first.GetRequiredService<ILoggerFactory>().CreateLogger("source").LogWarning(new EventId(9), "message {Value}", 12);
        var row = buffer.Read().Entries.Single(); Assert.AreEqual("message 12", row.Message); Assert.AreEqual("[Warning] message 12", row.ToString()); Assert.AreEqual("source", row.Category); Assert.AreEqual(9, row.EventId); Assert.AreEqual(7, buffer.Capacity); Assert.AreEqual(0, second.GetRequiredService<IDfuiLogBuffer>().Read().Entries.Count);
    }
    [TestMethod]
    public async Task LogConcurrentProducersAndSnapshotsStayBoundedAndOrdered()
    {
        using var provider = Build(37); var buffer = provider.GetRequiredService<IDfuiLogBuffer>();
        var writes = Task.Run(() => Parallel.For(0, 10000, i => Write(buffer, "row " + i)));
        do { var snapshot = buffer.Read(); Assert.IsTrue(snapshot.Entries.Count <= 37); Assert.IsTrue(snapshot.Entries.Zip(snapshot.Entries.Skip(1)).All(pair => pair.First.Sequence < pair.Second.Sequence)); Assert.AreEqual(snapshot.Revision - snapshot.Entries.Count, snapshot.EvictedCount); } while (!writes.IsCompleted);
        await writes; var final = buffer.Read(); Assert.AreEqual(37, final.Entries.Count); Assert.AreEqual(9963L, final.EvictedCount); Assert.AreEqual(10000L, final.Revision);
    }
    [TestMethod]
    public void LogClearPreservesOldSnapshotsAndNeverReusesIdentity()
    {
        using var provider = Build(2); var buffer = provider.GetRequiredService<IDfuiLogBuffer>(); Write(buffer, "first"); Write(buffer, "second"); var old = buffer.Read(); var empty = buffer.Clear();
        Assert.AreEqual(0, empty.Entries.Count); Assert.IsTrue(empty.Revision > old.Revision); Assert.AreEqual(2, old.Entries.Count); Assert.ThrowsExactly<NotSupportedException>(() => ((IList<DfuiLogEntry>)old.Entries).Clear());
        Write(buffer, "third"); Assert.IsTrue(buffer.Read().Entries.Single().Sequence > old.Entries[^1].Sequence);
    }
    [TestMethod]
    public void LogTruncationBoundsTextWithoutSplittingSurrogatePairs()
    {
        using var provider = Build(); var buffer = provider.GetRequiredService<IDfuiLogBuffer>(); Write(buffer, new string('x', 62) + "😀tail", category: new string('c', 1000), error: new string('e', 1000));
        var row = buffer.Read().Entries.Single(); Assert.IsTrue(row.IsTruncated); Assert.IsTrue(row.Message.Length <= 64 && row.Category.Length <= 64 && row.Exception!.Length <= 64); Assert.IsFalse(char.IsHighSurrogate(row.Message[^2])); Assert.AreEqual(1L, buffer.Read().TruncatedCount); Assert.IsTrue(row.Detail.Contains("(42)\n"));
    }
    [TestMethod]
    public void LogLevelsAndInvalidOptionsFailBeforeChangingStoredRows()
    {
        using var p = Build(minimum: LogLevel.Warning); var b = p.GetRequiredService<IDfuiLogBuffer>(); Assert.IsFalse(b.Write(LogLevel.Information, "source", "ignored")); Assert.IsFalse(b.Write(LogLevel.None, "source", "ignored"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => b.Write((LogLevel)999, "source", "invalid")); Assert.AreEqual(0L, b.Read().Revision);
        foreach (var capacity in new[] { 0, 10001 }) { using var bad = Build(capacity); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => bad.GetRequiredService<IDfuiLogBuffer>()); }
        using var badText = Build(limit: 63); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => badText.GetRequiredService<IDfuiLogBuffer>());
    }
    [TestMethod]
    public void LogDisposedProviderStopsCaptureButPreservesReadableBuffer()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); var logger = p.GetRequiredService<ILoggerFactory>().CreateLogger("test"); logger.LogInformation("before"); p.GetServices<ILoggerProvider>().Single().Dispose(); logger.LogError("after"); Assert.AreEqual("before", b.Read().Entries.Single().Message);
    }
    [TestMethod]
    public void LogPauseFreezesDisplayWhileProducerRetentionContinues()
    {
        using var p = Build(2); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); vm.Selected = vm.Rows[0]; var selected = vm.Selected; vm.IsPaused = true;
        Write(b, "two"); Write(b, "three"); vm.Refresh(); Assert.AreEqual("one", vm.Rows.Single().Message); Assert.AreSame(selected, vm.Selected); Assert.AreEqual(1L, b.Read().EvictedCount);
        vm.IsPaused = false; Assert.AreEqual(2, vm.Rows.Count); Assert.IsNull(vm.Selected); Assert.IsTrue(vm.Status.Contains("已淘汰 1"));
    }
    [TestMethod]
    public void LogFiltersMatchCategoryMessageAndExceptionAtRequestedMinimum()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "Motor ready", category: "line"); Write(b, "bad", LogLevel.Warning, error: "Timeout detail"); Write(b, "shutdown", LogLevel.Critical, category: "MOTOR"); var vm = new LogGalleryViewModel(b);
        vm.Filter = "motor"; Assert.AreEqual(2, vm.Rows.Count); vm.MinimumSelection = 1; Assert.AreEqual("shutdown", vm.Rows.Single().Message); vm.Filter = "timeout"; Assert.AreEqual("bad", vm.Rows.Single().Message); vm.MinimumSelection = 2; Assert.AreEqual(0, vm.Rows.Count);
    }
    [TestMethod]
    public void LogRetainedSelectionSurvivesRefreshButFilteredSelectionClears()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "selected"); var vm = new LogGalleryViewModel(b); vm.Selected = vm.Rows[0]; var selected = vm.Selected; Write(b, "next"); vm.Refresh(); Assert.AreSame(selected, vm.Selected); vm.Selected = null; Assert.AreSame(selected, vm.Selected); vm.Filter = "next"; Assert.IsNull(vm.Selected); vm.Filter = ""; vm.Selected = vm.Rows[0]; vm.ClearSelectionCommand.Execute(null); Assert.IsNull(vm.Selected); Assert.AreEqual(2, vm.Rows.Count);
    }
    [TestMethod]
    public void LogUnchangedRevisionDoesNotReplaceTheNativeItemsSource()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); var rows = vm.Rows; for(int i=0;i<100;i++) vm.Refresh(); Assert.AreSame(rows, vm.Rows);
    }
    [TestMethod]
    public void LogInactivePageIgnoresTimerDeliveryAndReconcilesOnReturn()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); vm.Deactivate(null!); Write(b, "two"); vm.Refresh(); Assert.AreEqual(1, vm.Rows.Count); vm.Activate(null!); Assert.AreEqual(2, vm.Rows.Count);
    }
    private sealed class WriteImmediatelyAfterClear(IDfuiLogBuffer inner) : IDfuiLogBuffer
    {
        public int Capacity => inner.Capacity;
        public bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0) => inner.Write(level, category, message, exception, eventId);
        public DfuiLogSnapshot Read() => inner.Read();
        public DfuiLogSnapshot Clear() { var cleared = inner.Clear(); Write(LogLevel.Information, "producer", "after-clear"); return cleared; }
    }
    [TestMethod]
    public void LogClearWhilePausedRemovesFrozenRowsAndKeepsPauseChoice()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(new WriteImmediatelyAfterClear(b)); vm.Selected = vm.Rows[0]; vm.IsPaused = true; vm.ClearCommand.Execute(null); Assert.AreEqual(0, vm.Rows.Count); Assert.IsNull(vm.Selected); Assert.IsTrue(vm.IsPaused); Assert.AreEqual("after-clear", b.Read().Entries.Single().Message); vm.Refresh(); Assert.AreEqual(0, vm.Rows.Count); vm.IsPaused = false; Assert.AreEqual("after-clear", vm.Rows.Single().Message);
    }
}
