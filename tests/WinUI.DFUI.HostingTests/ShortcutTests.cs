using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ShortcutTests
{
    private static readonly DfuiShortcutGesture Key = new(VirtualKey.F9, VirtualKeyModifiers.Control);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [TestMethod]
    public void RegistrationIsIdempotentAndHostLocal()
    {
        using var f = new Fixture(); using var other = new Fixture();
        Assert.AreEqual(1, f.Services.GetServices<IDfuiShortcutService>().Count());
        Assert.AreNotSame(f.Service, other.Service);
        Assert.AreSame(f.Window, f.Service.FindWindow("main"));
        Assert.ThrowsExactly<InvalidOperationException>(() => f.Service.AttachWindow("main", f.Ui));
    }

    [TestMethod]
    public async Task BackgroundInvocationAndCanExecuteRunOnOwningUi()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        bool callbackUi = false, predicateUi = false;
        scope.Register(Key, _ => { callbackUi = f.Ui.HasThreadAccess; return Task.CompletedTask; }, () => predicateUi = f.Ui.HasThreadAccess);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.IsTrue(callbackUi && predicateUi);
    }

    [TestMethod]
    public async Task WindowAndPageConflictsReleaseImmediatelyOnDisposal()
    {
        using var f = new Fixture(); using var window = f.Window.CreateScope(); var page = f.Window.CreateScope();
        window.Register(Key, _ => Task.CompletedTask);
        Assert.ThrowsExactly<InvalidOperationException>(() => page.Register(Key, _ => Task.CompletedTask));
        window.Dispose(); page.Register(Key, _ => Task.CompletedTask); page.Dispose();
        Assert.AreEqual(DfuiShortcutStatus.NotFound, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        using var returned = f.Window.CreateScope(); returned.Register(Key, _ => Task.CompletedTask);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
    }

    [TestMethod]
    public async Task SameGestureInDifferentWindowsIsIndependent()
    {
        using var f = new Fixture(); using var other = f.Service.AttachWindow("other", f.Ui);
        using var firstScope = f.Window.CreateScope(); using var secondScope = other.CreateScope(); int first = 0, second = 0;
        firstScope.Register(Key, _ => { first++; return Task.CompletedTask; }); secondScope.Register(Key, _ => { second++; return Task.CompletedTask; });
        await other.InvokeAsync(Key).ConfigureAwait(false); Assert.AreEqual(0, first); Assert.AreEqual(1, second);
    }

    [TestMethod]
    public async Task DisabledCommandDoesNotExecuteAndCanBeEnabled()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); bool enabled = false; int calls = 0;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; }, () => enabled);
        Assert.AreEqual(DfuiShortcutStatus.Disabled, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        enabled = true; Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false)); Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public async Task CallbackAndPredicateFailuresAreObservedWithoutBreakingNextCommand()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        using (scope.Register(Key, _ => throw new InvalidOperationException("fixture command")))
            Assert.AreEqual(DfuiShortcutStatus.Failed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        using (scope.Register(Key, _ => Task.CompletedTask, () => throw new InvalidOperationException("fixture predicate")))
            Assert.AreEqual(DfuiShortcutStatus.Failed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        scope.Register(Key, _ => Task.CompletedTask);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
    }

    [TestMethod]
    public async Task RunningCommandCannotReenter()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); var entered = Signal(); var release = Signal();
        scope.Register(Key, async _ => { entered.SetResult(); await release.Task.ConfigureAwait(true); });
        var first = f.Window.InvokeAsync(Key); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Busy, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        release.SetResult(); Assert.AreEqual(DfuiShortcutStatus.Executed, await first.ConfigureAwait(false));
    }

    [TestMethod]
    public async Task ScopeDisposalCancelsRunningWorkAndReleasesGesture()
    {
        using var f = new Fixture(); var scope = f.Window.CreateScope(); var entered = Signal();
        scope.Register(Key, async token => { entered.SetResult(); await Task.Delay(Timeout.Infinite, token).ConfigureAwait(true); });
        var running = f.Window.InvokeAsync(Key); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); scope.Dispose();
        Assert.AreEqual(DfuiShortcutStatus.Cancelled, await running.ConfigureAwait(false));
        using var next = f.Window.CreateScope(); next.Register(Key, _ => Task.CompletedTask);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
    }

    [TestMethod]
    public async Task CallerCancellationCancelsTheCommandToken()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); using var cancel = new CancellationTokenSource();
        var entered = Signal(); var stopped = Signal();
        scope.Register(Key, async token =>
        {
            entered.SetResult(); try { await Task.Delay(Timeout.Infinite, token).ConfigureAwait(true); } finally { stopped.SetResult(); }
        });
        var running = f.Window.InvokeAsync(Key, cancel.Token); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); cancel.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => running).ConfigureAwait(false);
        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
    }

    [TestMethod]
    public async Task NestedSuppressionIsWindowLocalAndIdempotent()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        var first = f.Window.Suppress(); var second = f.Window.Suppress(); first.Dispose(); first.Dispose();
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        using var other = f.Service.AttachWindow("other", f.Ui); using var otherScope = other.CreateScope(); otherScope.Register(Key, _ => Task.CompletedTask);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await other.InvokeAsync(Key).ConfigureAwait(false));
        second.Dispose(); Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
    }

    [TestMethod]
    public async Task QueuedInvocationCannotCallAnUnregisteredPage()
    {
        using var f = new Fixture(); var scope = f.Window.CreateScope(); int calls = 0;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; });
        using var release = new ManualResetEventSlim(); var entered = Signal();
        var blocker = f.Ui.EnqueueAsync(() => { entered.SetResult(); release.Wait(); }); await entered.Task.ConfigureAwait(false);
        var queued = f.Window.InvokeAsync(Key); scope.Dispose(); release.Set(); await blocker.ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.NotFound, await queued.ConfigureAwait(false)); Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public async Task WindowCloseCompletesQueuedInvocationEvenBeforeDispatcherDrains()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        using var release = new ManualResetEventSlim(); var entered = Signal();
        var blocker = f.Ui.EnqueueAsync(() => { entered.SetResult(); release.Wait(); }); await entered.Task.ConfigureAwait(false);
        var queued = f.Window.InvokeAsync(Key); f.Window.Dispose();
        try { Assert.AreEqual(DfuiShortcutStatus.WindowClosed, await queued.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false)); }
        finally { release.Set(); await blocker.ConfigureAwait(false); await f.Ui.EnqueueAsync(() => { }).ConfigureAwait(false); }
        Assert.IsNull(f.Service.FindWindow("main"));
    }

    [TestMethod]
    public async Task PredicateMayDisposeItsScopeWithoutInvokingAnOldDelegate()
    {
        using var f = new Fixture(); var scope = f.Window.CreateScope(); int calls = 0;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; }, () => { scope.Dispose(); return true; });
        Assert.AreEqual(DfuiShortcutStatus.NotFound, await f.Window.InvokeAsync(Key).ConfigureAwait(false)); Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public async Task NativeRoutingProtectsEditorsAndRequiresExplicitInputOptIn()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        using (scope.Register(Key, _ => Task.CompletedTask))
            Assert.AreEqual(DfuiShortcutStatus.Suppressed, await Route(f, Key, true).ConfigureAwait(false));
        using (scope.Register(Key, _ => Task.CompletedTask, options: new() { AllowInTextInput = true }))
            Assert.AreEqual(DfuiShortcutStatus.Executed, await Route(f, Key, true).ConfigureAwait(false));
        foreach (var key in new[] { VirtualKey.C, VirtualKey.V, VirtualKey.X, VirtualKey.Z, VirtualKey.A, VirtualKey.Left })
        {
            var gesture = new DfuiShortcutGesture(key, VirtualKeyModifiers.Control);
            using var registration = scope.Register(gesture, _ => Task.CompletedTask, options: new() { AllowInTextInput = true });
            Assert.AreEqual(DfuiShortcutStatus.Suppressed, await Route(f, gesture, true).ConfigureAwait(false));
        }
    }

    [TestMethod]
    public async Task AltGrTextInputIsPreserved()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        var gesture = new DfuiShortcutGesture(VirtualKey.K, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu);
        scope.Register(gesture, _ => Task.CompletedTask, options: new() { AllowInTextInput = true });
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await Route(f, gesture, true).ConfigureAwait(false));
        Assert.AreEqual(DfuiShortcutStatus.Executed, await Route(f, gesture, false).ConfigureAwait(false));
    }

    [TestMethod]
    public void InvalidOrOperatingSystemGesturesAreRejected()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        foreach (var gesture in new[] { default(DfuiShortcutGesture), new(VirtualKey.K), new(VirtualKey.K, VirtualKeyModifiers.Windows),
            new(VirtualKey.Control, VirtualKeyModifiers.Control), new(VirtualKey.F4, VirtualKeyModifiers.Menu), new(VirtualKey.Tab, VirtualKeyModifiers.Menu),
            new(VirtualKey.Delete, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu) })
            Assert.ThrowsExactly<ArgumentException>(() => scope.Register(gesture, _ => Task.CompletedTask));
    }

    [TestMethod]
    public void DisposedRegistrationDoesNotRetainItsViewModel()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); var (weak, registration) = RegisterOwner(scope);
        registration.Dispose();
        for (int i = 0; i < 3 && weak.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(weak.IsAlive); GC.KeepAlive(registration);
    }

    [TestMethod]
    public async Task OldWindowDisposalDoesNotRemoveAReplacementContext()
    {
        using var f = new Fixture(); f.Window.Dispose(); using var replacement = f.Service.AttachWindow("main", f.Ui);
        f.Window.Dispose(); Assert.AreSame(replacement, f.Service.FindWindow("main"));
        Assert.AreEqual(DfuiShortcutStatus.WindowClosed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.ThrowsExactly<ObjectDisposedException>(() => f.Window.CreateScope());
    }

    [TestMethod]
    public async Task StopCancelsScopesAndSuppressesNewPageRegistrationsBeforeHostDisposal()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); var entered = Signal(); var stopped = Signal();
        scope.Register(Key, async token =>
        {
            entered.SetResult(); try { await Task.Delay(Timeout.Infinite, token).ConfigureAwait(true); } finally { stopped.SetResult(); }
        });
        var running = f.Window.InvokeAsync(Key); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        f.Service.Stop(); f.Service.Stop(); await stopped.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await running.ConfigureAwait(false));
        using var latePage = f.Window.CreateScope(); latePage.Register(Key, _ => Task.CompletedTask);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.ThrowsExactly<InvalidOperationException>(() => f.Service.AttachWindow("late", f.Ui));
        await f.Ui.EnqueueAsync(() => { }).ConfigureAwait(false);
    }

    [TestMethod]
    public async Task StopCompletesQueuedInvocationsWithoutWaitingForTheUiQueue()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        using var release = new ManualResetEventSlim(); var entered = Signal();
        var blocker = f.Ui.EnqueueAsync(() => { entered.SetResult(); release.Wait(); }); await entered.Task.ConfigureAwait(false);
        var queued = f.Window.InvokeAsync(Key);
        try
        {
            f.Service.Stop();
            Assert.AreEqual(DfuiShortcutStatus.Suppressed, await queued.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false));
        }
        finally { release.Set(); await blocker.ConfigureAwait(false); await f.Ui.EnqueueAsync(() => { }).ConfigureAwait(false); }
    }

    [TestMethod]
    public async Task CanExecuteReentryCannotExecuteTheSameRegistrationTwice()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); int calls = 0; bool nested = false;
        var nestedStatus = DfuiShortcutStatus.NotFound;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; }, () =>
        {
            if (!nested) { nested = true; nestedStatus = f.Window.InvokeAsync(Key).GetAwaiter().GetResult(); }
            return true;
        });
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.AreEqual(DfuiShortcutStatus.Busy, nestedStatus); Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public async Task QueuedInvocationDoesNotRetargetToANewPageRegistration()
    {
        using var f = new Fixture(); var oldPage = f.Window.CreateScope(); using var nextPage = f.Window.CreateScope(); int nextCalls = 0;
        oldPage.Register(Key, _ => Task.CompletedTask);
        using var release = new ManualResetEventSlim(); var entered = Signal();
        var blocker = f.Ui.EnqueueAsync(() => { entered.SetResult(); release.Wait(); }); await entered.Task.ConfigureAwait(false);
        var queued = f.Window.InvokeAsync(Key);
        try
        {
            oldPage.Dispose(); nextPage.Register(Key, _ => { nextCalls++; return Task.CompletedTask; });
        }
        finally { release.Set(); await blocker.ConfigureAwait(false); }
        Assert.AreEqual(DfuiShortcutStatus.NotFound, await queued.ConfigureAwait(false)); Assert.AreEqual(0, nextCalls);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false)); Assert.AreEqual(1, nextCalls);
    }

    [TestMethod]
    public async Task ScopeRevokesAllGesturesBeforeRunningCancellationCallbacks()
    {
        using var f = new Fixture(); var scope = f.Window.CreateScope(); var entered = Signal(); var cancelling = Signal(); var releaseWork = Signal();
        using var releaseCancel = new ManualResetEventSlim(); var second = new DfuiShortcutGesture(VirtualKey.F1); int calls = 0;
        scope.Register(Key, async token =>
        {
            using var callback = token.Register(() => { cancelling.SetResult(); releaseCancel.Wait(); });
            entered.SetResult(); await releaseWork.Task.ConfigureAwait(true);
        });
        scope.Register(second, _ => { calls++; return Task.CompletedTask; });
        var running = f.Window.InvokeAsync(Key); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        var disposal = Task.Run(scope.Dispose); await cancelling.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        try
        {
            Assert.AreEqual(DfuiShortcutStatus.NotFound, await f.Window.InvokeAsync(second).ConfigureAwait(false));
            using var next = f.Window.CreateScope(); next.Register(second, _ => Task.CompletedTask);
            Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(second).ConfigureAwait(false)); Assert.AreEqual(0, calls);
        }
        finally { releaseCancel.Set(); await disposal.ConfigureAwait(false); releaseWork.SetResult(); }
        Assert.AreEqual(DfuiShortcutStatus.Cancelled, await running.ConfigureAwait(false));
    }

    [TestMethod]
    public void StopDoesNotRetainDelegatesFromLatePageScopes()
    {
        using var f = new Fixture(); f.Service.Stop(); using var page = f.Window.CreateScope();
        var (weak, registration) = RegisterOwner(page);
        for (int i = 0; i < 3 && weak.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(weak.IsAlive); GC.KeepAlive(registration);
    }

    private static async Task<DfuiShortcutStatus> Route(Fixture f, DfuiShortcutGesture gesture, bool editor)
    {
        var result = DfuiShortcutStatus.NotFound;
        await f.Ui.EnqueueAsync(async () =>
        {
            ((IDfuiShortcutInputRouter)f.Window).TryInvokeOnUi(gesture, editor, out var execution);
            result = await execution.ConfigureAwait(true);
        }).ConfigureAwait(false);
        return result;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Weak, IDisposable Registration) RegisterOwner(IDfuiShortcutScope scope)
    {
        var owner = new CommandOwner();
        return (new(owner), scope.Register(Key, owner.Execute, owner.CanExecute));
    }
    private sealed class CommandOwner
    {
        public Task Execute(CancellationToken token) => Task.CompletedTask;
        public bool CanExecute() => true;
    }
    private sealed class Fixture : IDisposable
    {
        public TestUi Ui { get; } = new();
        public ServiceProvider Services { get; }
        public IDfuiShortcutService Service { get; }
        public IDfuiShortcutWindow Window { get; }
        public Fixture()
        {
            var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiShortcuts();
            Services = services.BuildServiceProvider(); Service = Services.GetRequiredService<IDfuiShortcutService>();
            Window = Service.AttachWindow("main", Ui);
        }
        public void Dispose() { Services.Dispose(); Ui.Dispose(); }
    }
    internal sealed class TestUi : SynchronizationContext, IDfuiDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;
        private int _threadId;
        private int _pending;
        public bool IsAttached => true;
        public bool HasThreadAccess => Environment.CurrentManagedThreadId == _threadId;
        public TestUi()
        {
            var ready = Signal(); _thread = new(() =>
            {
                _threadId = Environment.CurrentManagedThreadId; SetSynchronizationContext(this); ready.SetResult();
                foreach (var action in _queue.GetConsumingEnumerable()) action();
            }) { IsBackground = true };
            _thread.Start(); ready.Task.GetAwaiter().GetResult();
        }
        public void Attach(DispatcherQueue dispatcherQueue) => throw new NotSupportedException();
        public override void Post(SendOrPostCallback callback, object? state) => _queue.Add(() => callback(state));
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
            => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            if (HasThreadAccess) return Task.FromResult(function());
            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(() => { try { completion.SetResult(function()); } catch (Exception error) { completion.SetException(error); } });
            return completion.Task;
        }
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            if (HasThreadAccess) return action();
            var completion = Signal();
            Interlocked.Increment(ref _pending);
            _queue.Add(async () =>
            {
                try { await action().ConfigureAwait(true); completion.SetResult(); }
                catch (Exception error) { completion.SetException(error); }
                finally { Interlocked.Decrement(ref _pending); }
            });
            return completion.Task;
        }
        public void Dispose()
        {
            SpinWait.SpinUntil(() => Volatile.Read(ref _pending) == 0, TimeSpan.FromSeconds(5));
            _queue.CompleteAdding();
            if (_thread.Join(TimeSpan.FromSeconds(5))) _queue.Dispose();
        }
    }
}
