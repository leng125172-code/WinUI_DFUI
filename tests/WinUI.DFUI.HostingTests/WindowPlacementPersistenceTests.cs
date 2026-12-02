using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class WindowPlacementPersistenceTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static DfuiWindowPlacement Placement(int x) => new(new(x, 90, 900, 650), false);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [TestMethod]
    public async Task LoadsActualStoredLayoutInsteadOfUninitializedCurrentSnapshot()
    {
        await using var f = new Fixture(); f.Config.Seed("main", Placement(400));
        Assert.IsNull(f.Store.Get("main"));
        await f.Store.LoadAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(400), f.Store.Get("main")); Assert.AreEqual(1, f.Config.Loads);
    }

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

    [TestMethod]
    public async Task BurstCoalescesAndFlushSkipsTheThirtySecondDelay()
    {
        await using var f = new Fixture();
        for (int i = 0; i < 1000; i++) f.Store.Queue("main", Placement(i));
        await f.Store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(Placement(999), f.Config.Saved("main"));
        Assert.IsTrue(f.Config.Commits < 10, "Every native move event must not write a file.");
    }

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

    [TestMethod]
    public async Task FailedCommitIsReportedAndPendingDataCanBeRetried()
    {
        await using var f = new Fixture(); f.Config.FailWrites = 1; f.Store.Queue("main", Placement(7));
        await Assert.ThrowsExactlyAsync<IOException>(() => f.Store.FlushAsync()).ConfigureAwait(false);
        Assert.AreEqual(Placement(7), f.Store.Get("main")); Assert.IsNull(f.Config.Saved("main"));
        await f.Store.FlushAsync().ConfigureAwait(false); Assert.AreEqual(Placement(7), f.Config.Saved("main"));
    }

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

    [TestMethod]
    public async Task DifferentKeysIncludingCaseRemainIndependent()
    {
        await using var f = new Fixture(); f.Store.Queue("Main", Placement(1)); f.Store.Queue("main", Placement(2));
        await f.Store.FlushAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(1), f.Config.Saved("Main")); Assert.AreEqual(Placement(2), f.Config.Saved("main"));
    }

    [TestMethod]
    public async Task PendingNewerCaptureSurvivesTheInitialLoad()
    {
        await using var f = new Fixture(); f.Config.Seed("main", Placement(1)); f.Config.LoadGate = Signal();
        var loading = f.Store.LoadAsync(); f.Store.Queue("main", Placement(2)); f.Config.LoadGate.SetResult();
        await loading.ConfigureAwait(false); Assert.AreEqual(Placement(2), f.Store.Get("main"));
        await f.Store.FlushAsync().ConfigureAwait(false); Assert.AreEqual(Placement(2), f.Config.Saved("main"));
    }

    [TestMethod]
    public async Task DisposalFlushesTheLastAcceptedCaptureAndRejectsNewOnes()
    {
        await using var f = new Fixture(); f.Store.Queue("main", Placement(11));
        await f.Store.DisposeAsync().ConfigureAwait(false); Assert.AreEqual(Placement(11), f.Config.Saved("main"));
        Assert.ThrowsExactly<ObjectDisposedException>(() => f.Store.Queue("main", Placement(12)));
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => f.Store.LoadAsync()).ConfigureAwait(false);
    }

    [TestMethod]
    public void KeysAndDelayRejectAmbiguousOrInvalidValues()
    {
        var options = new DfuiWindowPlacementOptions();
        foreach (string key in new[] { "", " ", " main", "main ", "main\nsecondary", new string('a', 129) })
            Assert.ThrowsExactly<ArgumentException>(() => options.PrimaryWindowKey = key);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => options.SaveDelay = TimeSpan.FromMilliseconds(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => options.SaveDelay = TimeSpan.FromSeconds(31));
    }

    [TestMethod]
    public async Task TransientLoadFailureCanBeRetriedWithoutRestartingTheHost()
    {
        await using var f = new Fixture(); f.Config.FailLoads = 1; f.Config.Seed("main", Placement(8));
        await Assert.ThrowsExactlyAsync<IOException>(() => f.Store.LoadAsync()).ConfigureAwait(false);
        await f.Store.LoadAsync().ConfigureAwait(false);
        Assert.AreEqual(Placement(8), f.Store.Get("main")); Assert.AreEqual(2, f.Config.Loads);
    }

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
        public MemoryConfig Config { get; } = new();
        public DfuiStorageOptions Storage { get; } = new();
        public DfuiWindowPlacementOptions Options { get; } = new() { SaveDelay = TimeSpan.FromSeconds(30) };
        public DfuiWindowPlacementStore Store { get; }
        public Fixture() => Store = new(Config, Microsoft.Extensions.Options.Options.Create(Storage), Microsoft.Extensions.Options.Options.Create(Options), Microsoft.Extensions.Options.Options.Create(new DfuiHostOptions()), NullLogger<DfuiWindowPlacementStore>.Instance);
        public ValueTask DisposeAsync() => Store.DisposeAsync();
    }

    private sealed class MemoryConfig : IDfuiConfigStore
    {
        private readonly SemaphoreSlim _gate = new(1, 1);
        private DfuiAppSettings _disk = new();
        private DfuiAppSettings _current = new();
        public int Loads, Commits, FailWrites, FailLoads;
        public bool IgnoreWriteCancellation;
        public SynchronizationContext? LoadContext, WriteContext;
        public TaskCompletionSource? LoadGate, WriteGate;
        public TaskCompletionSource WriteStarted { get; } = Signal();
        public string FilePath => "memory-only";
        public DfuiAppSettings Current => Clone(_current);
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        public void Seed(string key, DfuiWindowPlacement placement) => Raw(Layout((key, placement)));
        public void Raw(JsonElement raw) => _disk.CustomSections[DfuiWindowPlacementStore.SectionName] = raw;
        public DfuiWindowPlacement? Saved(string key)
            => _disk.CustomSections.TryGetValue(DfuiWindowPlacementStore.SectionName, out var raw) && raw.GetProperty("windows").TryGetProperty(key, out var item)
                ? item.Deserialize<DfuiWindowPlacement>(JsonOptions) : null;
        public async Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Loads); LoadContext = SynchronizationContext.Current;
            if (FailLoads-- > 0) throw new IOException("Fixture load failure.");
            if (LoadGate is not null) await LoadGate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            _current = Clone(_disk); return Current;
        }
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
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public T GetSection<T>(string key, T defaultValue) => _current.CustomSections.TryGetValue(key, out var item) ? item.Deserialize<T>(JsonOptions) ?? defaultValue : defaultValue;
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default)
            => UpdateAsync(settings => settings.CustomSections[key] = JsonSerializer.SerializeToElement(value, JsonOptions), cancellationToken);
        private static DfuiAppSettings Clone(DfuiAppSettings settings) => JsonSerializer.Deserialize<DfuiAppSettings>(JsonSerializer.Serialize(settings))!;
    }
}
