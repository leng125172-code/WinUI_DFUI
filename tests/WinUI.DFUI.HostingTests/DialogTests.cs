#pragma warning disable CA2007 // Regression fixtures preserve their test context.
using System.Collections.Concurrent;
using System.Threading.Channels;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class DialogTests
{
    private static ServiceProvider Build(int capacity = 32)
    {
        var services = new ServiceCollection();
        services.AddDfuiDialogs(options => options.QueueCapacity = capacity);
        services.AddDfuiDialogs();
        return services.BuildServiceProvider();
    }
    private static DfuiDialogRequest Request(string title = "confirm") => new() { Title = title };
    private static async Task<Invocation> Next(Presenter presenter) => await presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

    [TestMethod]
    public void DialogRegistrationIsIdempotentAndIsolated()
    {
        using var host = Build();
        using var other = Build();
        var service = host.GetRequiredService<IDfuiDialogService>();
        Assert.AreEqual(1, host.GetServices<IDfuiDialogService>().Count());
        using var window = service.AttachWindow("main", new Dispatcher(), new Presenter());
        Assert.AreSame(window, service.FindWindow("main"));
        Assert.IsNull(other.GetRequiredService<IDfuiDialogService>().FindWindow("main"));
        Assert.ThrowsExactly<InvalidOperationException>(() => service.AttachWindow("main", new Dispatcher(), new Presenter()));
        window.Dispose();
        Assert.IsNull(service.FindWindow("main"));
        using var replacement = service.AttachWindow("main", new Dispatcher(), new Presenter());
        Assert.AreSame(replacement, service.FindWindow("main"));
        window.Dispose();
        Assert.AreSame(replacement, service.FindWindow("main"));
    }

    [TestMethod]
    public async Task DialogQueueIsFifoAndWaitsForNativeDismissal()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher(), presenter);
        var first = window.ShowAsync(Request("first"));
        var active = await Next(presenter);
        var second = window.ShowAsync(Request("second"));
        var third = window.ShowAsync(Request("third"));
        Assert.IsFalse(second.IsCompleted);
        Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
        active.Complete();
        Assert.AreEqual(DfuiDialogStatus.Accepted, (await first).Status);
        active = await Next(presenter);
        Assert.AreEqual("second", active.Request.Title);
        active.Complete(DfuiDialogStatus.Dismissed);
        Assert.AreEqual(DfuiDialogStatus.Dismissed, (await second).Status);
        active = await Next(presenter);
        Assert.AreEqual("third", active.Request.Title);
        active.Complete();
        await third;
        Assert.AreEqual(1, presenter.MaximumConcurrent);
    }

    [TestMethod]
    public async Task DifferentDialogWindowsAreIndependent()
    {
        using var host = Build();
        var service = host.GetRequiredService<IDfuiDialogService>();
        var leftPresenter = new Presenter();
        var rightPresenter = new Presenter();
        using var left = service.AttachWindow("left", new Dispatcher(), leftPresenter);
        using var right = service.AttachWindow("right", new Dispatcher(), rightPresenter);
        var leftTask = left.ShowAsync(Request());
        var leftCall = await Next(leftPresenter);
        var rightTask = right.ShowAsync(Request());
        var rightCall = await Next(rightPresenter);
        rightCall.Complete();
        await rightTask;
        Assert.IsFalse(leftTask.IsCompleted);
        leftCall.Complete();
        await leftTask;
    }

    [TestMethod]
    public async Task DialogQueueReportsOverflowAndFreesCanceledWaitingSlot()
    {
        using var host = Build(1);
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher(), presenter);
        var first = window.ShowAsync(Request());
        var active = await Next(presenter);
        using var cancel = new CancellationTokenSource();
        var waiting = window.ShowAsync(Request("canceled"), cancel.Token);
        Assert.AreEqual(DfuiDialogStatus.QueueFull, (await window.ShowAsync(Request("overflow"))).Status);
        cancel.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => waiting);
        var replacement = window.ShowAsync(Request("replacement"));
        Assert.IsFalse(replacement.IsCompleted);
        active.Complete();
        await first;
        active = await Next(presenter);
        Assert.AreEqual("replacement", active.Request.Title);
        active.Complete();
        await replacement;
    }

    [TestMethod]
    public async Task ActiveDialogCancellationDoesNotReleaseQueueBeforePresenterCloses()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher(), presenter);
        using var cancel = new CancellationTokenSource();
        var first = window.ShowAsync(Request(), cancel.Token);
        var active = await Next(presenter);
        var second = window.ShowAsync(Request());
        cancel.Cancel();
        Assert.IsTrue(active.Cancellation.IsCancellationRequested);
        Assert.IsFalse(first.IsCompleted);
        Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
        active.Complete();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => first);
        (await Next(presenter)).Complete();
        await second;
        Assert.AreEqual(1, presenter.MaximumConcurrent);
    }

    [TestMethod]
    public async Task ClosingWindowCompletesActiveAndWaitingRequestsAndRejectsNewOnes()
    {
        using var host = Build();
        var presenter = new Presenter();
        var service = host.GetRequiredService<IDfuiDialogService>();
        using var window = service.AttachWindow("main", new Dispatcher(), presenter);
        var first = window.ShowAsync(Request());
        var active = await Next(presenter);
        var second = window.ShowAsync(Request());
        window.Dispose();
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await first).Status);
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await second).Status);
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await window.ShowAsync(Request())).Status);
        Assert.IsTrue(active.Cancellation.IsCancellationRequested);
        Assert.IsNull(service.FindWindow("main"));
        active.Complete();
    }

    [TestMethod]
    public async Task HostDisposalCancelsAllDialogWindows()
    {
        var host = Build();
        var service = host.GetRequiredService<IDfuiDialogService>();
        var presenter = new Presenter();
        using var window = service.AttachWindow("main", new Dispatcher(), presenter);
        var first = window.ShowAsync(Request());
        var active = await Next(presenter);
        host.Dispose();
        Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await first).Status);
        Assert.IsTrue(active.Cancellation.IsCancellationRequested);
        Assert.ThrowsExactly<ObjectDisposedException>(() => service.AttachWindow("other", new Dispatcher(), new Presenter()));
        active.Complete();
    }

    [TestMethod]
    public async Task FailedPresenterDoesNotPoisonFollowingDialogs()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher(), presenter);
        var first = window.ShowAsync(Request());
        var active = await Next(presenter);
        var second = window.ShowAsync(Request());
        active.Result.TrySetException(new InvalidOperationException("native show failed"));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => first);
        (await Next(presenter)).Complete();
        Assert.AreEqual(DfuiDialogStatus.Accepted, (await second).Status);
    }

    [TestMethod]
    public async Task DialogPresentationAlwaysUsesOwningDispatcher()
    {
        using var host = Build();
        var presenter = new Presenter();
        var dispatcher = new Dispatcher();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", dispatcher, presenter);
        var pending = Task.Run(() => window.ShowAsync(Request()));
        var active = await Next(presenter);
        Assert.IsTrue(active.OnDispatcher);
        Assert.AreEqual(1, dispatcher.Calls);
        active.Complete();
        await pending;
    }

    [TestMethod]
    public async Task RejectedDispatcherFailsRequestWithoutShowingDialog()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher { Reject = true }, presenter);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => window.ShowAsync(Request()));
        Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
    }

    [TestMethod]
    public async Task InvalidRequestsAndPrecanceledCallsNeverEnterTheQueue()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher(), presenter);
        Assert.ThrowsExactly<ArgumentException>(() => window.ShowAsync(new()));
        Assert.ThrowsExactly<ArgumentException>(() => window.ShowAsync(new() { Title = "range", Minimum = 5, Maximum = 2 }));
        Assert.ThrowsExactly<ArgumentException>(() => window.ShowAsync(new() { Title = "NaN", InitialNumber = double.NaN }));
        Assert.ThrowsExactly<OperationCanceledException>(() => window.ShowAsync(Request(), new CancellationToken(true)));
        var pending = window.ShowAsync(new() { Kind = DfuiDialogKind.NumberInput, Title = "number", InitialNumber = 2, Minimum = 1, Maximum = 3 });
        var active = await Next(presenter);
        active.Result.TrySetResult(new(DfuiDialogStatus.Accepted, number: 2));
        Assert.AreEqual(2d, (await pending).Number);
    }

    [TestMethod]
    public void DisposedDialogContextReleasesItsWindowPresenterAndDispatcher()
    {
        using var host = Build();
        var (context, presenter, dispatcher) = DisposedContext(host.GetRequiredService<IDfuiDialogService>());
        for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(presenter.IsAlive, "A cached disposed context retained its native presenter/window.");
        Assert.IsFalse(dispatcher.IsAlive, "A cached disposed context retained its window dispatcher.");
        GC.KeepAlive(context);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (IDfuiDialogWindow Context, WeakReference Presenter, WeakReference Dispatcher) DisposedContext(IDfuiDialogService service)
    {
        var presenter = new Presenter();
        var dispatcher = new Dispatcher();
        var context = service.AttachWindow("disposed", dispatcher, presenter);
        context.Dispose();
        return (context, new(presenter), new(dispatcher));
    }

    [TestMethod]
    public async Task ConcurrentEnqueueCancellationAndCloseLeaveNoRegisteredWindow()
    {
        using var host = Build();
        var service = host.GetRequiredService<IDfuiDialogService>();
        for (int iteration = 0; iteration < 50; iteration++)
        {
            var presenter = new Presenter();
            using var window = service.AttachWindow("race", new Dispatcher(), presenter);
            var first = window.ShowAsync(Request());
            var active = await Next(presenter);
            var pending = new ConcurrentBag<Task<DfuiDialogResult>>();
            using var cancel = new CancellationTokenSource();
            await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(() => pending.Add(window.ShowAsync(Request(), cancel.Token)))));
            await Task.WhenAll(Task.Run(cancel.Cancel), Task.Run(window.Dispose));
            active.Complete();
            foreach (var task in pending.Append(first))
            {
                try { Assert.AreEqual(DfuiDialogStatus.WindowClosed, (await task).Status); }
                catch (TaskCanceledException) { Assert.IsTrue(cancel.IsCancellationRequested); }
            }
            Assert.IsNull(service.FindWindow("race"));
        }
    }

    private sealed class Presenter : IDfuiDialogPresenter
    {
        public Channel<Invocation> Calls { get; } = Channel.CreateUnbounded<Invocation>();
        private int _active, _maximum;
        public int MaximumConcurrent => Volatile.Read(ref _maximum);
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
        {
            var active = Interlocked.Increment(ref _active);
            Interlocked.Exchange(ref _maximum, Math.Max(active, MaximumConcurrent));
            var call = new Invocation(request, cancellationToken, Dispatcher.InDispatch.Value);
            try
            {
                await Calls.Writer.WriteAsync(call, CancellationToken.None);
                return await call.Result.Task;
            }
            finally { Interlocked.Decrement(ref _active); }
        }
    }
    private sealed class Invocation(DfuiDialogRequest request, CancellationToken cancellation, bool onDispatcher)
    {
        public DfuiDialogRequest Request { get; } = request;
        public CancellationToken Cancellation { get; } = cancellation;
        public bool OnDispatcher { get; } = onDispatcher;
        public TaskCompletionSource<DfuiDialogResult> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Complete(DfuiDialogStatus status = DfuiDialogStatus.Accepted) => Result.TrySetResult(new(status));
    }
    private sealed class Dispatcher : IDfuiDispatcher
    {
        public static AsyncLocal<bool> InDispatch { get; } = new();
        public int Calls { get; private set; }
        public bool Reject { get; init; }
        public bool IsAttached => true;
        public bool HasThreadAccess => InDispatch.Value;
        public void Attach(DispatcherQueue queue) { }
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        public Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        public async Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            Calls++;
            if (Reject) throw new TaskCanceledException("dispatcher unavailable");
            InDispatch.Value = true;
            try { await action(); }
            finally { InDispatch.Value = false; }
        }
    }
}
