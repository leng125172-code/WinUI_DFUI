#pragma warning disable CA2007 // Regression fixtures preserve their test context.
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class InteractionTests
{
    private static ServiceProvider Build(int capacity = 32)
    {
        var services = new ServiceCollection();
        services.AddDfuiDialogs(options => options.QueueCapacity = capacity);
        return services.BuildServiceProvider();
    }
    private static DfuiDialogRequest Confirm() => new() { Title = "Confirm" };
    private static DfuiBusyRequest Busy() => new() { Title = "Busy" };
    private static async Task<Call> Next(Presenter presenter) => await presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

    [TestMethod]
    public async Task ConfirmPickerAndBusyShareOneFifoAndRunWorkOffDispatcher()
    {
        using var dispatcher = new UiDispatcher();
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var first = window.ShowAsync(Confirm());
        var call = await Next(presenter);
        var picker = window.PickAsync(new());
        bool ranOffUi = false;
        var busy = window.RunBusyAsync(Busy(), _ => { ranOffUi = !dispatcher.HasThreadAccess; return Task.CompletedTask; });
        Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
        call.Close(); await first;
        call = await Next(presenter); Assert.AreEqual("picker", call.Kind);
        call.Close(); Assert.AreEqual(DfuiDialogStatus.Dismissed, (await picker).Status);
        call = await Next(presenter); Assert.AreEqual("busy", call.Kind);
        await call.WorkEnded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(ranOffUi);
        Assert.IsFalse(busy.IsCompleted, "Work ended but the modal surface has not closed.");
        call.Close(); Assert.AreEqual(DfuiDialogStatus.Accepted, await busy);
        Assert.IsTrue(presenter.AllOnDispatcher);
    }

    [TestMethod]
    [DataRow(DfuiFilePickerKind.SaveFile)]
    [DataRow(DfuiFilePickerKind.SaveFilePath)]
    public async Task PickerRequestSnapshotsMutableExtensionsAndReturnsImmutablePaths(DfuiFilePickerKind kind)
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var first = window.ShowAsync(Confirm()); var firstCall = await Next(presenter);
        string[] extensions = [".json"];
        var pending = window.PickAsync(new() { Kind = kind, Extensions = extensions, SuggestedFileName = "report.json" });
        extensions[0] = "*"; firstCall.Close(); await first;
        var call = await Next(presenter);
        var captured = (DfuiFilePickerRequest)call.Request;
        CollectionAssert.AreEqual(new[] { ".json" }, captured.Extensions.ToArray());
        string[] paths = ["C:\\fixture\\report.json"];
        var result = new DfuiFilePickerResult(DfuiDialogStatus.Accepted, paths);
        paths[0] = "changed"; call.Close(result);
        Assert.AreEqual("C:\\fixture\\report.json", (await pending).Paths.Single());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)captured.Extensions)[0] = "*");
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)result.Paths)[0] = "changed");
    }

    [TestMethod]
    public async Task MixedQueueOverflowIsExplicitAndCanceledBusyNeverStarts()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(1); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var first = window.PickAsync(new()); var active = await Next(presenter);
        using var cancel = new CancellationTokenSource(); int calls = 0;
        var pending = window.RunBusyAsync(Busy(), _ => { Interlocked.Increment(ref calls); return Task.CompletedTask; }, cancel.Token);
        Assert.AreEqual(DfuiDialogStatus.QueueFull, (await window.ShowAsync(Confirm())).Status);
        cancel.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => pending);
        var next = window.ShowAsync(Confirm()); active.Close(); await first;
        (await Next(presenter)).Close(); await next;
        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public async Task BusyFailureWaitsForCloseThenAllowsTheNextPicker()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var busy = window.RunBusyAsync(Busy(), _ => throw new InvalidOperationException("work failed"));
        var call = await Next(presenter); await call.WorkEnded.Task;
        var next = window.PickAsync(new()); Assert.IsFalse(busy.IsCompleted); Assert.IsFalse(next.IsCompleted);
        call.Close(); await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => busy);
        (await Next(presenter)).Close(); Assert.AreEqual(DfuiDialogStatus.Dismissed, (await next).Status);
    }

    [TestMethod]
    public async Task ActiveBusyCancellationWaitsForWorkAndNativeClosure()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        using var cancel = new CancellationTokenSource();
        var acknowledged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var busy = window.RunBusyAsync(Busy(), async token =>
        {
            using var reg = token.Register(() => acknowledged.TrySetResult());
            started.TrySetResult();
            await finish.Task; token.ThrowIfCancellationRequested();
        }, cancel.Token);
        var call = await Next(presenter); await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancel.Cancel(); await acknowledged.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var next = window.ShowAsync(Confirm()); Assert.IsFalse(busy.IsCompleted);
        finish.TrySetResult(); await call.WorkEnded.Task;
        Assert.IsFalse(busy.IsCompleted); Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
        call.Close(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => busy);
        (await Next(presenter)).Close(); await next;
    }

    [TestMethod]
    public async Task UserBusyCancellationReturnsDismissedAfterWorkStops()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var busy = window.RunBusyAsync(Busy(), token => Task.Delay(Timeout.Infinite, token));
        var call = await Next(presenter); call.CancelUser(); await call.WorkEnded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(busy.IsCompleted); call.Close();
        Assert.AreEqual(DfuiDialogStatus.Dismissed, await busy);
    }

    [TestMethod]
    public async Task WindowCloseCancelsRunningWorkAndCompletesAllTypedRequests()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var busy = window.RunBusyAsync(Busy(), token => Task.Delay(Timeout.Infinite, token));
        var call = await Next(presenter); var picker = window.PickAsync(new());
        window.Dispose();
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, await busy);
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await picker).Status);
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await window.RunBusyAsync(Busy(), _ => throw new Exception("must not run"))));
        await call.WorkEnded.Task.WaitAsync(TimeSpan.FromSeconds(5)); call.Close();
        Assert.IsTrue(call.Cancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task BusyGuardDoesNotAcceptMissingWorkOrReleaseEarlyForCustomPresenter()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build();
        var service = host.GetRequiredService<IDfuiDialogService>();
        using var missing = service.AttachWindow("missing", dispatcher, new EarlyPresenter(false));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => missing.RunBusyAsync(Busy(), _ => Task.CompletedTask));
        using var early = service.AttachWindow("early", dispatcher, new EarlyPresenter(true));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = early.RunBusyAsync(Busy(), _ => { started.TrySetResult(); return finish.Task; });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5)); Assert.IsFalse(pending.IsCompleted);
        finish.TrySetResult(); Assert.AreEqual(DfuiDialogStatus.Accepted, await pending);
    }

    [TestMethod]
    public async Task LegacyPresentersRejectOptionalOperationsWithoutBreakingConfirmations()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("legacy", dispatcher, new LegacyPresenter());
        await Assert.ThrowsExactlyAsync<NotSupportedException>(() => window.PickAsync(new()));
        await Assert.ThrowsExactlyAsync<NotSupportedException>(() => window.RunBusyAsync(Busy(), _ => throw new Exception("must not run")));
        Assert.AreEqual(DfuiDialogStatus.Dismissed, (await window.ShowAsync(Confirm())).Status);
        await Task.Delay(30); // Exercise the pump after it has returned to an empty queue.
        Assert.AreEqual(DfuiDialogStatus.Dismissed, (await window.ShowAsync(Confirm())).Status);
    }

    [TestMethod]
    public void InvalidPickerRequestsAndResultsFailBeforePresentation()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, new Presenter());
        DfuiFilePickerRequest[] invalid = [new() { Kind = DfuiFilePickerKind.SaveFile }, new() { Extensions = ["json"] },
            new() { Extensions = [".json", ".JSON"] }, new() { Extensions = [] }, new() { Extensions = [".*"] },
            new() { SuggestedFileName = "../report.json" }, new() { Kind = DfuiFilePickerKind.Folder, AllowMultiple = true },
            new() { Kind = DfuiFilePickerKind.SaveFilePath }, new() { Kind = DfuiFilePickerKind.SaveFilePath, Extensions = [".zip"], AllowMultiple = true }];
        foreach (var request in invalid) Assert.ThrowsExactly<ArgumentException>(() => window.PickAsync(request));
        Assert.ThrowsExactly<ArgumentException>(() => new DfuiFilePickerResult(DfuiDialogStatus.Accepted));
        Assert.ThrowsExactly<ArgumentException>(() => new DfuiFilePickerResult(DfuiDialogStatus.Dismissed, ["unexpected"]));
        Assert.ThrowsExactly<ArgumentException>(() => window.RunBusyAsync(new(), _ => Task.CompletedTask));
    }

    [TestMethod]
    public async Task PresentationFailureCancelsAlreadyStartedWorkAndRestoresTheQueue()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("failed", dispatcher, new FailedPresenter(started.Task));
        bool stopped = false;
        var pending = window.RunBusyAsync(Busy(), async token =>
        {
            started.TrySetResult();
            try { await Task.Delay(Timeout.Infinite, token); } finally { stopped = true; }
        });
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => pending.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.IsTrue(stopped);
        Assert.AreEqual(DfuiDialogStatus.Dismissed, (await window.ShowAsync(Confirm())).Status);
    }

    [TestMethod]
    public async Task AThrowingCancellationCallbackCannotPreventOtherWindowsFromClosing()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        var service = host.GetRequiredService<IDfuiDialogService>();
        using var firstWindow = service.AttachWindow("first", dispatcher, presenter);
        using var secondWindow = service.AttachWindow("second", dispatcher, presenter);
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = firstWindow.RunBusyAsync(Busy(), async token =>
        {
            using var registration = token.Register(() => throw new InvalidOperationException("bad user cancellation callback"));
            firstStarted.TrySetResult(); await Task.Delay(Timeout.Infinite, token);
        });
        var firstCall = await Next(presenter); await firstStarted.Task;
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = secondWindow.RunBusyAsync(Busy(), token => { secondStarted.TrySetResult(); return Task.Delay(Timeout.Infinite, token); });
        var secondCall = await Next(presenter); await secondStarted.Task;
        try
        {
            host.Dispose();
            Assert.AreEqual(DfuiDialogStatus.WindowClosed, await first.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual(DfuiDialogStatus.WindowClosed, await second.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(secondCall.Cancellation.IsCancellationRequested);
        }
        finally { firstCall.Close(); secondCall.Close(); }
    }

    [TestMethod]
    public async Task CanceledQueuedBusyReleasesTheCapturedWorkOwner()
    {
        using var dispatcher = new UiDispatcher(); using var host = Build(); var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var first = window.ShowAsync(Confirm()); var call = await Next(presenter);
        using var cancel = new CancellationTokenSource();
        var (pending, owner) = QueueOwner(window, cancel.Token); cancel.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => pending);
        for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(owner.IsAlive, "A canceled queue item retained its captured view model.");
        call.Close(); await first;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Task<DfuiDialogStatus>, WeakReference) QueueOwner(IDfuiDialogWindow window, CancellationToken token)
    {
        object owner = new();
        var pending = window.RunBusyAsync(Busy(), _ => { GC.KeepAlive(owner); return Task.CompletedTask; }, token);
        return (pending, new(owner));
    }

    private sealed class Call(string kind, object request, CancellationToken cancellation, Action? cancelUser = null)
    {
        public string Kind { get; } = kind;
        public object Request { get; } = request;
        public CancellationToken Cancellation { get; } = cancellation;
        public TaskCompletionSource<object?> Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource WorkEnded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Close(object? result = null) => Closed.TrySetResult(result);
        public void CancelUser() => cancelUser!();
    }
    private sealed class Presenter : IDfuiInteractionPresenter
    {
        public Channel<Call> Calls { get; } = Channel.CreateUnbounded<Call>();
        public bool AllOnDispatcher { get; private set; } = true;
        private void Record(Call call) { AllOnDispatcher &= SynchronizationContext.Current is UiContext; Calls.Writer.TryWrite(call); }
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
        {
            var call = new Call("confirm", request, cancellationToken); Record(call);
            return await call.Closed.Task as DfuiDialogResult ?? new(DfuiDialogStatus.Dismissed);
        }
        public async Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken)
        {
            var call = new Call("picker", request, cancellationToken); Record(call);
            return await call.Closed.Task as DfuiFilePickerResult ?? new(DfuiDialogStatus.Dismissed);
        }
        public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            using var user = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var call = new Call("busy", request, cancellationToken, user.Cancel); Record(call);
            Exception? error = null;
            try { await operation(user.Token); } catch (Exception failure) { error = failure; }
            call.WorkEnded.TrySetResult(); await call.Closed.Task;
            if (error is OperationCanceledException && user.IsCancellationRequested && !cancellationToken.IsCancellationRequested) return DfuiDialogStatus.Dismissed;
            if (error is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            return DfuiDialogStatus.Accepted;
        }
    }
    private class LegacyPresenter : IDfuiDialogPresenter
    {
        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken) => Task.FromResult(new DfuiDialogResult(DfuiDialogStatus.Dismissed));
    }
    private sealed class EarlyPresenter(bool start) : LegacyPresenter, IDfuiInteractionPresenter
    {
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        { if (start) _ = operation(cancellationToken); return Task.FromResult(DfuiDialogStatus.Accepted); }
    }
    private sealed class FailedPresenter(Task started) : LegacyPresenter, IDfuiInteractionPresenter
    {
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        { _ = operation(cancellationToken); await started; throw new InvalidOperationException("presenter failed after opening"); }
    }
    private sealed class UiContext(BlockingCollection<Action> queue) : SynchronizationContext
    {
        public override void Post(SendOrPostCallback callback, object? state)
        {
            try { queue.TryAdd(() => callback(state)); }
            catch (ObjectDisposedException) { /* The fixture dispatcher has finished shutdown. */ }
            catch (InvalidOperationException) { /* Simulate an already closed UI dispatcher. */ }
        }
    }
    private sealed class UiDispatcher : IDfuiDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;
        public UiDispatcher()
        {
            _thread = new Thread(() => { SynchronizationContext.SetSynchronizationContext(new UiContext(_queue)); foreach (var action in _queue.GetConsumingEnumerable()) action(); }) { IsBackground = true };
            _thread.Start();
        }
        public bool IsAttached => true;
        public bool HasThreadAccess => Environment.CurrentManagedThreadId == _thread.ManagedThreadId;
        public void Attach(DispatcherQueue queue) { }
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        public async Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { T? result = default; await EnqueueAsync(() => { result = action(); }, priority); return result!; }
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(async () => { try { await action(); completion.TrySetResult(); } catch (Exception error) { completion.TrySetException(error); } });
            return completion.Task;
        }
        public void Dispose() { _queue.CompleteAdding(); _thread.Join(TimeSpan.FromSeconds(5)); _queue.Dispose(); }
    }
}
