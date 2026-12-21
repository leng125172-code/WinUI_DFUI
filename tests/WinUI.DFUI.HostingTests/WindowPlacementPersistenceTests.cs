// ============================================================================
// 文件名称 / File Name   : WindowPlacementPersistenceTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WindowPlacementPersistence 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WindowPlacementPersistence.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口位置恢复。
//                          Checks window placement restoration using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 WindowPlacementPersistence 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for WindowPlacementPersistence.</para>
/// </summary>
[TestClass]
public sealed class WindowPlacementPersistenceTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static DfuiWindowPlacement Placement(int x) => new(new(x, 90, 900, 650), false);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// 在 WindowPlacementPersistence 场景下核对 <c>f.Config.Loads</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Loads Actual Stored Layout Instead Of Uninitialized Current Snapshot by comparing <c>f.Config.Loads</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LoadsActualStoredLayoutInsteadOfUninitializedCurrentSnapshot()
    {
        await using var f = new Fixture(); f.Config.Seed("main", Placement(400));
        Assert.IsNull(f.Store.Get("main"));
        await f.Store.LoadAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(400), f.Store.Get("main")); Assert.AreEqual(1, f.Config.Loads);
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 CustomStoreLoadAndWritesDoNotRunInTheCallingUiContext，核对触发条件和可观察结果。
    /// <para>Checks that custom Store Load And Writes Do Not Run In The Calling Ui Context.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CustomStoreLoadAndWritesDoNotRunInTheCallingUiContext()
    {
        await using var f = new Fixture(); var context = new SynchronizationContext();
        var original = SynchronizationContext.Current; Task load;
        SynchronizationContext.SetSynchronizationContext(context);
        try { load = f.Store.LoadAsync(); f.Store.Queue("main", Placement(1)); }
        finally { SynchronizationContext.SetSynchronizationContext(original); }
        await load.ConfigureAwait(false); await f.Store.FlushAsync().ConfigureAwait(false);
        Assert.AreNotSame(context, f.Config.LoadContext); Assert.AreNotSame(context, f.Config.WriteContext);
    }

    /// <summary>
    /// 在 WindowPlacementPersistence 场景下核对 <c>f.Config.Loads</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Cancelled Load Waiter Does Not Cancel Other Waiters Or Owned Load by comparing <c>f.Config.Loads</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelledLoadWaiterDoesNotCancelOtherWaitersOrOwnedLoad()
    {
        await using var f = new Fixture(); f.Config.LoadGate = Signal();
        using var cancelled = new CancellationTokenSource();
        var first = f.Store.LoadAsync(cancelled.Token); var second = f.Store.LoadAsync(); cancelled.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => first).ConfigureAwait(false);
        Assert.IsFalse(second.IsCompleted); f.Config.LoadGate.SetResult();
        await second.ConfigureAwait(false); Assert.AreEqual(1, f.Config.Loads);
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 BurstCoalescesAndFlushSkipsTheThirtySecondDelay，核对触发条件和可观察结果。
    /// <para>Checks that burst Coalesces And Flush Skips The Thirty Second Delay.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BurstCoalescesAndFlushSkipsTheThirtySecondDelay()
    {
        await using var f = new Fixture();
        for (int i = 0; i < 1000; i++) f.Store.Queue("main", Placement(i));
        await f.Store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(Placement(999), f.Config.Saved("main"));
        Assert.IsTrue(f.Config.Commits < 10, "Every native move event must not write a file.");
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 MergePreservesOtherWindowKeysAndUnrelatedPreferences，核对触发条件和可观察结果。
    /// <para>Checks that merge Preserves Other Window Keys And Unrelated Preferences.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MergePreservesOtherWindowKeysAndUnrelatedPreferences()
    {
        await using var f = new Fixture(); f.Config.Seed("main", Placement(3));
        await f.Store.LoadAsync().ConfigureAwait(false); f.Store.Queue("main", Placement(5));
        await f.Config.UpdateAsync(settings =>
        {
            settings.CustomSections[DfuiWindowPlacementStore.SectionName] = Layout(("main", Placement(3)), ("other", Placement(6)));
            settings.CustomSections["PlcGateway"] = JsonSerializer.SerializeToElement(new { port = 502 });
        }).ConfigureAwait(false);
        await f.Store.FlushAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(5), f.Config.Saved("main")); Assert.AreEqual(Placement(6), f.Config.Saved("other"));
        Assert.AreEqual(502, f.Config.Current.CustomSections["PlcGateway"].GetProperty("port").GetInt32());
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 UpdateDuringAnInFlightCommitKeepsTheNewestValueAndSecondWindow，核对触发条件和可观察结果。
    /// <para>Checks that update During An In Flight Commit Keeps The Newest Value And Second Window.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UpdateDuringAnInFlightCommitKeepsTheNewestValueAndSecondWindow()
    {
        await using var f = new Fixture(); f.Config.WriteGate = Signal();
        f.Store.Queue("main", Placement(1)); var flush = f.Store.FlushAsync();
        await f.Config.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        f.Store.Queue("main", Placement(2)); f.Store.Queue("telemetry", Placement(3)); f.Config.WriteGate.SetResult();
        await flush.ConfigureAwait(false);
        Assert.AreEqual(Placement(2), f.Config.Saved("main")); Assert.AreEqual(Placement(3), f.Config.Saved("telemetry"));
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 FailedCommitIsReportedAndPendingDataCanBeRetried，核对触发条件和可观察结果。
    /// <para>Checks that failed Commit Is Reported And Pending Data Can Be Retried.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FailedCommitIsReportedAndPendingDataCanBeRetried()
    {
        await using var f = new Fixture(); f.Config.FailWrites = 1; f.Store.Queue("main", Placement(7));
        await Assert.ThrowsExactlyAsync<IOException>(() => f.Store.FlushAsync()).ConfigureAwait(false);
        Assert.AreEqual(Placement(7), f.Store.Get("main")); Assert.IsNull(f.Config.Saved("main"));
        await f.Store.FlushAsync().ConfigureAwait(false); Assert.AreEqual(Placement(7), f.Config.Saved("main"));
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 CancellingAFlushWaitDoesNotDiscardTheAcceptedWrite，核对触发条件和可观察结果。
    /// <para>Checks that cancelling AFlush Wait Does Not Discard The Accepted Write.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellingAFlushWaitDoesNotDiscardTheAcceptedWrite()
    {
        await using var f = new Fixture(); f.Config.WriteGate = Signal(); f.Store.Queue("main", Placement(8));
        using var cancelled = new CancellationTokenSource(); var flush = f.Store.FlushAsync(cancelled.Token);
        await f.Config.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); cancelled.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => flush).ConfigureAwait(false);
        f.Config.WriteGate.SetResult(); await f.Store.FlushAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(8), f.Config.Saved("main"));
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 DisabledPersistenceDoesNotLoadOrWrite，核对触发条件和可观察结果。
    /// <para>Checks that disabled Persistence Does Not Load Or Write.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisabledPersistenceDoesNotLoadOrWrite()
    {
        foreach (bool preference in new[] { false, true })
        {
            await using var f = new Fixture(); f.Storage.AutoPersistPreferences = preference; f.Options.Enabled = !preference;
            await f.Store.LoadAsync().ConfigureAwait(false); f.Store.Queue("main", Placement(1));
            await f.Store.FlushAsync().ConfigureAwait(false);
            Assert.AreEqual(0, f.Config.Loads); Assert.AreEqual(0, f.Config.Commits); Assert.IsNull(f.Store.Get("main"));
        }
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 InvalidIndividualRecordsAreIgnoredAndValidRecordsRemain，核对触发条件和可观察结果。
    /// <para>Checks that invalid Individual Records Are Ignored And Valid Records Remain.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidIndividualRecordsAreIgnoredAndValidRecordsRemain()
    {
        await using var f = new Fixture();
        f.Config.Raw(JsonSerializer.SerializeToElement(new { version = 1, windows = new Dictionary<string, object?>
        {
            ["valid"] = Placement(-1500), ["empty"] = null, ["bad"] = new { normalBounds = new { width = -1, height = 600 } }, [" "] = Placement(2)
        } }, JsonOptions));
        await f.Store.LoadAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(-1500), f.Store.Get("valid")); Assert.IsNull(f.Store.Get("bad")); Assert.IsNull(f.Store.Get("empty"));
    }

    /// <summary>
    /// 在 WindowPlacementPersistence 场景下核对 <c>f.Config.Commits</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Unknown Schema Is Never Overwritten by comparing <c>f.Config.Commits</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnknownSchemaIsNeverOverwritten()
    {
        foreach (var version in new object[] { 99, "future" })
        {
            await using var f = new Fixture();
            var raw = JsonSerializer.SerializeToElement(new { version, windows = new { main = Placement(1) } }, JsonOptions);
            f.Config.Raw(raw);
            await f.Store.LoadAsync().ConfigureAwait(false);
            Assert.IsFalse(f.Store.Enabled); Assert.IsNull(f.Store.Get("main"));
            f.Store.Queue("main", Placement(2));
            await f.Store.FlushAsync().ConfigureAwait(false);
            Assert.AreEqual(raw.GetRawText(), f.Config.Current.CustomSections[DfuiWindowPlacementStore.SectionName].GetRawText());
            Assert.AreEqual(0, f.Config.Commits);
        }
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 DifferentKeysIncludingCaseRemainIndependent，核对触发条件和可观察结果。
    /// <para>Checks that different Keys Including Case Remain Independent.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DifferentKeysIncludingCaseRemainIndependent()
    {
        await using var f = new Fixture(); f.Store.Queue("Main", Placement(1)); f.Store.Queue("main", Placement(2));
        await f.Store.FlushAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(1), f.Config.Saved("Main")); Assert.AreEqual(Placement(2), f.Config.Saved("main"));
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 PendingNewerCaptureSurvivesTheInitialLoad，核对触发条件和可观察结果。
    /// <para>Checks that pending Newer Capture Survives The Initial Load.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PendingNewerCaptureSurvivesTheInitialLoad()
    {
        await using var f = new Fixture(); f.Config.Seed("main", Placement(1)); f.Config.LoadGate = Signal();
        var loading = f.Store.LoadAsync(); f.Store.Queue("main", Placement(2)); f.Config.LoadGate.SetResult();
        await loading.ConfigureAwait(false); Assert.AreEqual(Placement(2), f.Store.Get("main"));
        await f.Store.FlushAsync().ConfigureAwait(false); Assert.AreEqual(Placement(2), f.Config.Saved("main"));
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Disposal Flushes The Last Accepted Capture And Rejects New Ones by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisposalFlushesTheLastAcceptedCaptureAndRejectsNewOnes()
    {
        await using var f = new Fixture(); f.Store.Queue("main", Placement(11));
        await f.Store.DisposeAsync().ConfigureAwait(false); Assert.AreEqual(Placement(11), f.Config.Saved("main"));
        Assert.ThrowsExactly<ObjectDisposedException>(() => f.Store.Queue("main", Placement(12)));
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => f.Store.LoadAsync()).ConfigureAwait(false);
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Keys And Delay Reject Ambiguous Or Invalid Values by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void KeysAndDelayRejectAmbiguousOrInvalidValues()
    {
        var options = new DfuiWindowPlacementOptions();
        foreach (string key in new[] { "", " ", " main", "main ", "main\nsecondary", new string('a', 129) })
            Assert.ThrowsExactly<ArgumentException>(() => options.PrimaryWindowKey = key);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => options.SaveDelay = TimeSpan.FromMilliseconds(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => options.SaveDelay = TimeSpan.FromSeconds(31));
    }

    /// <summary>
    /// 在 WindowPlacementPersistence 场景下核对 <c>f.Config.Loads</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Transient Load Failure Can Be Retried Without Restarting The Host by comparing <c>f.Config.Loads</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TransientLoadFailureCanBeRetriedWithoutRestartingTheHost()
    {
        await using var f = new Fixture(); f.Config.FailLoads = 1; f.Config.Seed("main", Placement(8));
        await Assert.ThrowsExactlyAsync<IOException>(() => f.Store.LoadAsync()).ConfigureAwait(false);
        await f.Store.LoadAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(8), f.Store.Get("main")); Assert.AreEqual(2, f.Config.Loads);
    }

    /// <summary>
    /// 在 WindowPlacementPersistence 场景下核对 <c>f.Config.Commits</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Shutdown Deadline Cancels Cooperative Configuration Io by comparing <c>f.Config.Commits</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ShutdownDeadlineCancelsCooperativeConfigurationIo()
    {
        await using var f = new Fixture(); f.Config.WriteGate = Signal(); f.Store.Queue("main", Placement(1));
        var flushing = f.Store.FlushAsync();
        await f.Config.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await Assert.ThrowsExactlyAsync<TimeoutException>(() => f.Store.StopAsync(TimeSpan.FromMilliseconds(50))).ConfigureAwait(false);
        await Assert.ThrowsExactlyAsync<IOException>(() => flushing).ConfigureAwait(false);
        Assert.AreEqual(0, f.Config.Commits);
    }

    /// <summary>
    /// 验证 WindowPlacementPersistenceTests 的场景 NonCooperativeStoreCannotApplyALateMutationAfterBoundedShutdown，核对触发条件和可观察结果。
    /// <para>Checks that non Cooperative Store Cannot Apply ALate Mutation After Bounded Shutdown.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task NonCooperativeStoreCannotApplyALateMutationAfterBoundedShutdown()
    {
        await using var f = new Fixture(); f.Config.IgnoreWriteCancellation = true; f.Config.WriteGate = Signal();
        f.Store.Queue("main", Placement(1)); var flushing = f.Store.FlushAsync();
        await f.Config.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await Assert.ThrowsExactlyAsync<TimeoutException>(() => f.Store.StopAsync(TimeSpan.FromMilliseconds(50))).ConfigureAwait(false);
        await f.Store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        f.Config.WriteGate.SetResult();
        await Assert.ThrowsExactlyAsync<IOException>(() => flushing).ConfigureAwait(false);
        Assert.AreEqual(0, f.Config.Commits); Assert.IsNull(f.Config.Saved("main"));
    }

    private static JsonElement Layout(params (string Key, DfuiWindowPlacement Value)[] windows)
        => JsonSerializer.SerializeToElement(new { version = 1, windows = windows.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal) }, JsonOptions);

    private sealed class Fixture : IAsyncDisposable
    {
        /// <summary>
        /// 记录 Fixture 场景中的 Config，用于核对预期和实际行为。
        /// <para>Captures config for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public MemoryConfig Config { get; } = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Storage，用于核对预期和实际行为。
        /// <para>Captures storage for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public DfuiStorageOptions Storage { get; } = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Options，用于核对预期和实际行为。
        /// <para>Captures options for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public DfuiWindowPlacementOptions Options { get; } = new() { SaveDelay = TimeSpan.FromSeconds(30) };
        /// <summary>
        /// 记录 Fixture 场景中的 Store，用于核对预期和实际行为。
        /// <para>Captures store for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public DfuiWindowPlacementStore Store { get; }
        /// <summary>
        /// 建立 Fixture 的初始状态，供窗口位置恢复使用。
        /// <para>Prepares the initial Fixture state for window placement restoration.</para>
        /// </summary>
        public Fixture() => Store = new(Config, Microsoft.Extensions.Options.Options.Create(Storage), Microsoft.Extensions.Options.Options.Create(Options), Microsoft.Extensions.Options.Options.Create(new DfuiHostOptions()), NullLogger<DfuiWindowPlacementStore>.Instance);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Store.DisposeAsync();
    }

    private sealed class MemoryConfig : IDfuiConfigStore
    {
        private readonly SemaphoreSlim _gate = new(1, 1);
        private DfuiAppSettings _disk = new();
        private DfuiAppSettings _current = new();
        /// <summary>
        /// 记录 MemoryConfig 场景中的 Loads，用于核对预期和实际行为。
        /// <para>Captures loads for comparing expected and observed behavior in MemoryConfig.</para>
        /// </summary>
        public int Loads, Commits, FailWrites, FailLoads;
        /// <summary>
        /// 供 MemoryConfig 在处理 Ignore Write Cancellation 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for ignore write cancellation in MemoryConfig. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IgnoreWriteCancellation;
        /// <summary>
        /// 记录 MemoryConfig 场景中的 LoadContext，用于核对预期和实际行为。
        /// <para>Captures load context for comparing expected and observed behavior in MemoryConfig.</para>
        /// </summary>
        public SynchronizationContext? LoadContext, WriteContext;
        /// <summary>
        /// 供等待方观察 MemoryConfig 的 Load Gate 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Load Gate milestone in MemoryConfig without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource? LoadGate, WriteGate;
        /// <summary>
        /// 供等待方观察 MemoryConfig 的 Write Started 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Write Started milestone in MemoryConfig without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource WriteStarted { get; } = Signal();
        /// <summary>
        /// 记录 MemoryConfig 场景中的 FilePath，用于核对预期和实际行为。
        /// <para>Captures file path for comparing expected and observed behavior in MemoryConfig.</para>
        /// </summary>
        public string FilePath => "memory-only";
        /// <summary>
        /// 由当前实例的 <c>Clone(_current)</c> 计算，读取时以 MemoryConfig 的状态为准。
        /// <para>Derived from <c>Clone(_current)</c> in the current MemoryConfig context.</para>
        /// </summary>
        public DfuiAppSettings Current => Clone(_current);
        /// <summary>
        /// 在 MemoryConfig 的 Settings Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies MemoryConfig subscribers of Settings Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        /// <summary>
        /// 在 MemoryConfig 中核对 Seed 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the seed scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="key">传给 Seed 的 string 输入。 / string input to Seed.</param>
        /// <param name="placement">传给 Seed 的 DfuiWindowPlacement 输入。 / DfuiWindowPlacement input to Seed.</param>
        public void Seed(string key, DfuiWindowPlacement placement) => Raw(Layout((key, placement)));
        /// <summary>
        /// 在 MemoryConfig 中核对 Raw 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the raw scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="raw">传给 Raw 的 JsonElement 输入。 / JsonElement input to Raw.</param>
        public void Raw(JsonElement raw) => _disk.CustomSections[DfuiWindowPlacementStore.SectionName] = raw;
        /// <summary>
        /// 在 MemoryConfig 中核对 Saved 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the saved scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="key">传给 TryGetProperty 的 string 输入。 / string input to TryGetProperty.</param>
        /// <returns>可用时返回 DfuiWindowPlacement，否则为空。 / A DfuiWindowPlacement when available, otherwise null.</returns>
        public DfuiWindowPlacement? Saved(string key)
            => _disk.CustomSections.TryGetValue(DfuiWindowPlacementStore.SectionName, out var raw) && raw.GetProperty("windows").TryGetProperty(key, out var item)
                ? item.Deserialize<DfuiWindowPlacement>(JsonOptions) : null;
        /// <summary>
        /// 在 MemoryConfig 中核对 Load 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>FailLoads-- &gt; 0</c>。 / Rejected when a guard holds, including <c>FailLoads-- &gt; 0</c>.</exception>
        public async Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Loads); LoadContext = SynchronizationContext.Current;
            if (FailLoads-- > 0) throw new IOException("Fixture load failure.");
            if (LoadGate is not null) await LoadGate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            _current = Clone(_disk); return Current;
        }
        /// <summary>
        /// 在 MemoryConfig 中核对 Update 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the update scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="mutate">本次调用使用的 mutate 委托，由调用方提供。 / Caller-provided delegate for mutate.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>FailWrites-- &gt; 0</c>。 / Rejected when a guard holds, including <c>FailWrites-- &gt; 0</c>.</exception>
        public async Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default)
        {
            WriteContext = SynchronizationContext.Current;
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                WriteStarted.TrySetResult();
                if (WriteGate is not null)
                {
                    if (IgnoreWriteCancellation) await WriteGate.Task.ConfigureAwait(false);
                    else await WriteGate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                }
                if (FailWrites-- > 0) throw new IOException("Fixture write failure.");
                var edited = Clone(_disk); mutate(edited); _disk = edited; _current = Clone(edited); Commits++;
            }
            finally { _gate.Release(); }
        }
        /// <summary>
        /// 在 MemoryConfig 中核对 Save 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the save scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>
        /// 在 MemoryConfig 中核对 Get Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the get section scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 GetSection 所用的 T 类型。 / Type used for the T contract in GetSection.</typeparam>
        /// <param name="key">传给 TryGetValue 的 string 输入。 / string input to TryGetValue.</param>
        /// <param name="defaultValue">找不到有效配置项时由调用方指定的回退值。 / Caller-provided fallback when no usable setting is found.</param>
        /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get section.</returns>
        public T GetSection<T>(string key, T defaultValue) => _current.CustomSections.TryGetValue(key, out var item) ? item.Deserialize<T>(JsonOptions) ?? defaultValue : defaultValue;
        /// <summary>
        /// 在 MemoryConfig 中核对 Set Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the set section scenario in MemoryConfig within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 SetSectionAsync 所用的 T 类型。 / Type used for the T contract in SetSectionAsync.</typeparam>
        /// <param name="key">传给 UpdateAsync 的 string 输入。 / string input to UpdateAsync.</param>
        /// <param name="value">传给 SerializeToElement 的 T 输入。 / T input to SerializeToElement.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default)
            => UpdateAsync(settings => settings.CustomSections[key] = JsonSerializer.SerializeToElement(value, JsonOptions), cancellationToken);
        private static DfuiAppSettings Clone(DfuiAppSettings settings) => JsonSerializer.Deserialize<DfuiAppSettings>(JsonSerializer.Serialize(settings))!;
    }
}
