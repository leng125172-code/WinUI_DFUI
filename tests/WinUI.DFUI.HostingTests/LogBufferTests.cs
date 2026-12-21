// ============================================================================
// 文件名称 / File Name   : LogBufferTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 LogBuffer 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for LogBuffer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对日志记录与显示。
//                          Checks log capture and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Gallery.Samples.Legacy.Logging;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 LogBuffer 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for LogBuffer.</para>
/// </summary>
[TestClass]
public sealed class LogBufferTests
{
    private static ServiceProvider Build(int capacity = 10, int limit = 64, LogLevel minimum = LogLevel.Trace)
    { var services = new ServiceCollection(); services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace)); services.AddDfuiLogBuffer(o => { o.Capacity = capacity; o.MaximumTextLength = limit; o.MinimumLevel = minimum; }); return services.BuildServiceProvider(); }
    private static void Write(IDfuiLogBuffer b, string text, LogLevel level = LogLevel.Information, string category = "device", string? error = null) => b.Write(level, category, text, error, 42);
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogRegistrationIsIdempotentAndHostsRemainIsolated，核对触发条件和可观察结果。
    /// <para>Checks that log Registration Is Idempotent And Hosts Remain Isolated.</para>
    /// </summary>
    [TestMethod]
    public void LogRegistrationIsIdempotentAndHostsRemainIsolated()
    {
        var services = new ServiceCollection(); services.AddDfuiLogBuffer(o => o.Capacity = 7); services.AddDfuiLogBuffer(o => o.MaximumTextLength = 128);
        using var first = services.BuildServiceProvider(); using var second = services.BuildServiceProvider();
        Assert.AreEqual(1, first.GetServices<ILoggerProvider>().Count());
        var buffer = first.GetRequiredService<IDfuiLogBuffer>(); first.GetRequiredService<ILoggerFactory>().CreateLogger("source").LogWarning(new EventId(9), "message {Value}", 12);
        var row = buffer.Read().Entries.Single(); Assert.AreEqual("message 12", row.Message); Assert.AreEqual("[Warning] message 12", row.ToString()); Assert.AreEqual("source", row.Category); Assert.AreEqual(9, row.EventId); Assert.AreEqual(7, buffer.Capacity); Assert.AreEqual(0, second.GetRequiredService<IDfuiLogBuffer>().Read().Entries.Count);
    }
    /// <summary>
    /// 在 LogBuffer 场景下核对 <c>final.Revision</c>，期望结果为 <c>10000L</c>。
    /// <para>Checks that Log Concurrent Producers And Snapshots Stay Bounded And Ordered by comparing <c>final.Revision</c> with <c>10000L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LogConcurrentProducersAndSnapshotsStayBoundedAndOrdered()
    {
        using var provider = Build(37); var buffer = provider.GetRequiredService<IDfuiLogBuffer>();
        var writes = Task.Run(() => Parallel.For(0, 10000, i => Write(buffer, "row " + i)));
        do { var snapshot = buffer.Read(); Assert.IsTrue(snapshot.Entries.Count <= 37); Assert.IsTrue(snapshot.Entries.Zip(snapshot.Entries.Skip(1)).All(pair => pair.First.Sequence < pair.Second.Sequence)); Assert.AreEqual(snapshot.Revision - snapshot.Entries.Count, snapshot.EvictedCount); } while (!writes.IsCompleted);
        await writes; var final = buffer.Read(); Assert.AreEqual(37, final.Entries.Count); Assert.AreEqual(9963L, final.EvictedCount); Assert.AreEqual(10000L, final.Revision);
    }
    /// <summary>
    /// 检查 LogBuffer 场景结束时 <c>buffer.Read().Entries.Single().Sequence &gt; old.Entries[^1].Sequence</c> 为真。
    /// <para>Checks that Log Clear Preserves Old Snapshots And Never Reuses Identity. The final condition <c>buffer.Read().Entries.Single().Sequence &gt; old.Entries[^1].Sequence</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void LogClearPreservesOldSnapshotsAndNeverReusesIdentity()
    {
        using var provider = Build(2); var buffer = provider.GetRequiredService<IDfuiLogBuffer>(); Write(buffer, "first"); Write(buffer, "second"); var old = buffer.Read(); var empty = buffer.Clear();
        Assert.AreEqual(0, empty.Entries.Count); Assert.IsTrue(empty.Revision > old.Revision); Assert.AreEqual(2, old.Entries.Count); Assert.ThrowsExactly<NotSupportedException>(() => ((IList<DfuiLogEntry>)old.Entries).Clear());
        Write(buffer, "third"); Assert.IsTrue(buffer.Read().Entries.Single().Sequence > old.Entries[^1].Sequence);
    }
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogTruncationBoundsTextWithoutSplittingSurrogatePairs，核对触发条件和可观察结果。
    /// <para>Checks that log Truncation Bounds Text Without Splitting Surrogate Pairs.</para>
    /// </summary>
    [TestMethod]
    public void LogTruncationBoundsTextWithoutSplittingSurrogatePairs()
    {
        using var provider = Build(); var buffer = provider.GetRequiredService<IDfuiLogBuffer>(); Write(buffer, new string('x', 62) + "😀tail", category: new string('c', 1000), error: new string('e', 1000));
        var row = buffer.Read().Entries.Single(); Assert.IsTrue(row.IsTruncated); Assert.IsTrue(row.Message.Length <= 64 && row.Category.Length <= 64 && row.Exception!.Length <= 64); Assert.IsFalse(char.IsHighSurrogate(row.Message[^2])); Assert.AreEqual(1L, buffer.Read().TruncatedCount); Assert.IsTrue(row.Detail.Contains("(42)\n"));
    }
    /// <summary>
    /// 验证 LogBufferTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Log Levels And Invalid Options Fail Before Changing Stored Rows by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void LogLevelsAndInvalidOptionsFailBeforeChangingStoredRows()
    {
        using var p = Build(minimum: LogLevel.Warning); var b = p.GetRequiredService<IDfuiLogBuffer>(); Assert.IsFalse(b.Write(LogLevel.Information, "source", "ignored")); Assert.IsFalse(b.Write(LogLevel.None, "source", "ignored"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => b.Write((LogLevel)999, "source", "invalid")); Assert.AreEqual(0L, b.Read().Revision);
        foreach (var capacity in new[] { 0, 10001 }) { using var bad = Build(capacity); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => bad.GetRequiredService<IDfuiLogBuffer>()); }
        using var badText = Build(limit: 63); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => badText.GetRequiredService<IDfuiLogBuffer>());
    }
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogDisposedProviderStopsCaptureButPreservesReadableBuffer，核对触发条件和可观察结果。
    /// <para>Checks that log Disposed Provider Stops Capture But Preserves Readable Buffer.</para>
    /// </summary>
    [TestMethod]
    public void LogDisposedProviderStopsCaptureButPreservesReadableBuffer()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); var logger = p.GetRequiredService<ILoggerFactory>().CreateLogger("test"); logger.LogInformation("before"); p.GetServices<ILoggerProvider>().Single().Dispose(); logger.LogError("after"); Assert.AreEqual("before", b.Read().Entries.Single().Message);
    }
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogPauseFreezesDisplayWhileProducerRetentionContinues，核对触发条件和可观察结果。
    /// <para>Checks that log Pause Freezes Display While Producer Retention Continues.</para>
    /// </summary>
    [TestMethod]
    public void LogPauseFreezesDisplayWhileProducerRetentionContinues()
    {
        using var p = Build(2); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); vm.Selected = vm.Rows[0]; var selected = vm.Selected; vm.IsPaused = true;
        Write(b, "two"); Write(b, "three"); vm.Refresh(); Assert.AreEqual("one", vm.Rows.Single().Message); Assert.AreSame(selected, vm.Selected); Assert.AreEqual(1L, b.Read().EvictedCount);
        vm.IsPaused = false; Assert.AreEqual(2, vm.Rows.Count); Assert.IsNull(vm.Selected); Assert.IsTrue(vm.Status.Contains("已淘汰 1"));
    }
    /// <summary>
    /// 在 LogBuffer 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Log Filters Match Category Message And Exception At Requested Minimum by comparing <c>vm.Rows.Count</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void LogFiltersMatchCategoryMessageAndExceptionAtRequestedMinimum()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "Motor ready", category: "line"); Write(b, "bad", LogLevel.Warning, error: "Timeout detail"); Write(b, "shutdown", LogLevel.Critical, category: "MOTOR"); var vm = new LogGalleryViewModel(b);
        vm.Filter = "motor"; Assert.AreEqual(2, vm.Rows.Count); vm.MinimumSelection = 1; Assert.AreEqual("shutdown", vm.Rows.Single().Message); vm.Filter = "timeout"; Assert.AreEqual("bad", vm.Rows.Single().Message); vm.MinimumSelection = 2; Assert.AreEqual(0, vm.Rows.Count);
    }
    /// <summary>
    /// 在 LogBuffer 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Log Retained Selection Survives Refresh But Filtered Selection Clears by comparing <c>vm.Rows.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod]
    public void LogRetainedSelectionSurvivesRefreshButFilteredSelectionClears()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "selected"); var vm = new LogGalleryViewModel(b); vm.Selected = vm.Rows[0]; var selected = vm.Selected; Write(b, "next"); vm.Refresh(); Assert.AreSame(selected, vm.Selected); vm.Selected = null; Assert.AreSame(selected, vm.Selected); vm.Filter = "next"; Assert.IsNull(vm.Selected); vm.Filter = ""; vm.Selected = vm.Rows[0]; vm.ClearSelectionCommand.Execute(null); Assert.IsNull(vm.Selected); Assert.AreEqual(2, vm.Rows.Count);
    }
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogUnchangedRevisionDoesNotReplaceTheNativeItemsSource，核对触发条件和可观察结果。
    /// <para>Checks that log Unchanged Revision Does Not Replace The Native Items Source.</para>
    /// </summary>
    [TestMethod]
    public void LogUnchangedRevisionDoesNotReplaceTheNativeItemsSource()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); var rows = vm.Rows; for(int i=0;i<100;i++) vm.Refresh(); Assert.AreSame(rows, vm.Rows);
    }
    /// <summary>
    /// 在 LogBuffer 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Log Inactive Page Ignores Timer Delivery And Reconciles On Return by comparing <c>vm.Rows.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod]
    public void LogInactivePageIgnoresTimerDeliveryAndReconcilesOnReturn()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(b); vm.Deactivate(null!); Write(b, "two"); vm.Refresh(); Assert.AreEqual(1, vm.Rows.Count); vm.Activate(null!); Assert.AreEqual(2, vm.Rows.Count);
    }
    private sealed class WriteImmediatelyAfterClear(IDfuiLogBuffer inner) : IDfuiLogBuffer
    {
        /// <summary>
        /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
        /// <para>Upper bound used by the capacity policy.</para>
        /// </summary>
        public int Capacity => inner.Capacity;
        /// <summary>
        /// 在 WriteImmediatelyAfterClear 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in WriteImmediatelyAfterClear within the supplied test conditions.</para>
        /// </summary>
        /// <param name="level">传给 Write 的 LogLevel 输入。 / LogLevel input to Write.</param>
        /// <param name="category">传给 Write 的 string 输入。 / string input to Write.</param>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        /// <param name="exception">传给 Write 的 string? 输入。省略时为 <c>null</c>。 / string? input to Write. Defaults to <c>null</c>.</param>
        /// <param name="eventId">传给 Write 的 int 输入。省略时为 <c>0</c>。 / int input to Write. Defaults to <c>0</c>.</param>
        /// <returns>满足 Write 判定条件时为真。 / True when the write condition holds.</returns>
        public bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0) => inner.Write(level, category, message, exception, eventId);
        /// <summary>
        /// 在 WriteImmediatelyAfterClear 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in WriteImmediatelyAfterClear within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of read.</returns>
        public DfuiLogSnapshot Read() => inner.Read();
        /// <summary>
        /// 在 WriteImmediatelyAfterClear 中核对 Clear 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the clear scenario in WriteImmediatelyAfterClear within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of clear.</returns>
        public DfuiLogSnapshot Clear() { var cleared = inner.Clear(); Write(LogLevel.Information, "producer", "after-clear"); return cleared; }
    }
    /// <summary>
    /// 验证 LogBufferTests 的场景 LogClearWhilePausedRemovesFrozenRowsAndKeepsPauseChoice，核对触发条件和可观察结果。
    /// <para>Checks that log Clear While Paused Removes Frozen Rows And Keeps Pause Choice.</para>
    /// </summary>
    [TestMethod]
    public void LogClearWhilePausedRemovesFrozenRowsAndKeepsPauseChoice()
    {
        using var p = Build(); var b = p.GetRequiredService<IDfuiLogBuffer>(); Write(b, "one"); var vm = new LogGalleryViewModel(new WriteImmediatelyAfterClear(b)); vm.Selected = vm.Rows[0]; vm.IsPaused = true; vm.ClearCommand.Execute(null); Assert.AreEqual(0, vm.Rows.Count); Assert.IsNull(vm.Selected); Assert.IsTrue(vm.IsPaused); Assert.AreEqual("after-clear", b.Read().Entries.Single().Message); vm.Refresh(); Assert.AreEqual(0, vm.Rows.Count); vm.IsPaused = false; Assert.AreEqual("after-clear", vm.Rows.Single().Message);
    }
}
