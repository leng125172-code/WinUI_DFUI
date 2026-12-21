// ============================================================================
// 文件名称 / File Name   : DialogTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Dialog 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Dialog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口对话框队列。
//                          Checks window dialog queues using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 Dialog 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Dialog.</para>
/// </summary>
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

    /// <summary>
    /// 验证 DialogTests 的场景 DialogRegistrationIsIdempotentAndIsolated，核对触发条件和可观察结果。
    /// <para>Checks that dialog Registration Is Idempotent And Isolated.</para>
    /// </summary>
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

    /// <summary>
    /// 在 Dialog 场景下核对 <c>presenter.MaximumConcurrent</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Dialog Queue Is Fifo And Waits For Native Dismissal by comparing <c>presenter.MaximumConcurrent</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Dialog 场景结束时 <c>leftTask.IsCompleted</c> 为假。
    /// <para>Checks that Different Dialog Windows Are Independent. The final condition <c>leftTask.IsCompleted</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 DialogTests 的场景 DialogQueueReportsOverflowAndFreesCanceledWaitingSlot，核对触发条件和可观察结果。
    /// <para>Checks that dialog Queue Reports Overflow And Frees Canceled Waiting Slot.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Dialog 场景下核对 <c>presenter.MaximumConcurrent</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Active Dialog Cancellation Does Not Release Queue Before Presenter Closes by comparing <c>presenter.MaximumConcurrent</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 DialogTests 的场景 ClosingWindowCompletesActiveAndWaitingRequestsAndRejectsNewOnes，核对触发条件和可观察结果。
    /// <para>Checks that closing Window Completes Active And Waiting Requests And Rejects New Ones.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 DialogTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Host Disposal Cancels All Dialog Windows by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Dialog 场景下核对 <c>(await second).Status</c>，期望结果为 <c>DfuiDialogStatus.Accepted</c>。
    /// <para>Checks that Failed Presenter Does Not Poison Following Dialogs by comparing <c>(await second).Status</c> with <c>DfuiDialogStatus.Accepted</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Dialog 场景下核对 <c>dispatcher.Calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Dialog Presentation Always Uses Owning Dispatcher by comparing <c>dispatcher.Calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Dialog 场景结束时 <c>presenter.Calls.Reader.TryRead(out _)</c> 为假。
    /// <para>Checks that Rejected Dispatcher Fails Request Without Showing Dialog. The final condition <c>presenter.Calls.Reader.TryRead(out _)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RejectedDispatcherFailsRequestWithoutShowingDialog()
    {
        using var host = Build();
        var presenter = new Presenter();
        using var window = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", new Dispatcher { Reject = true }, presenter);
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => window.ShowAsync(Request()));
        Assert.IsFalse(presenter.Calls.Reader.TryRead(out _));
    }

    /// <summary>
    /// 在 Dialog 场景下核对 <c>(await pending).Number</c>，期望结果为 <c>2d</c>。
    /// <para>Checks that Invalid Requests And Precanceled Calls Never Enter The Queue by comparing <c>(await pending).Number</c> with <c>2d</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 DialogTests 的场景 DisposedDialogContextReleasesItsWindowPresenterAndDispatcher，核对触发条件和可观察结果。
    /// <para>Checks that disposed Dialog Context Releases Its Window Presenter And Dispatcher.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 DialogTests 的场景 ConcurrentEnqueueCancellationAndCloseLeaveNoRegisteredWindow，核对触发条件和可观察结果。
    /// <para>Checks that concurrent Enqueue Cancellation And Close Leave No Registered Window.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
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
        /// <summary>
        /// 记录 Presenter 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Presenter.</para>
        /// </summary>
        public Channel<Invocation> Calls { get; } = Channel.CreateUnbounded<Invocation>();
        private int _active, _maximum;
        /// <summary>
        /// 用于 Presenter 的 Maximum Concurrent 边界判断，应在分配或执行前核对。
        /// <para>Bounds maximum concurrent in Presenter. Check it before allocating or starting work.</para>
        /// </summary>
        public int MaximumConcurrent => Volatile.Read(ref _maximum);
        /// <summary>
        /// 在 Presenter 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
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
        /// <summary>
        /// 记录 Invocation 场景中的 Request，用于核对预期和实际行为。
        /// <para>Captures request for comparing expected and observed behavior in Invocation.</para>
        /// </summary>
        public DfuiDialogRequest Request { get; } = request;
        /// <summary>
        /// 记录 Invocation 场景中的 Cancellation，用于核对预期和实际行为。
        /// <para>Captures cancellation for comparing expected and observed behavior in Invocation.</para>
        /// </summary>
        public CancellationToken Cancellation { get; } = cancellation;
        /// <summary>
        /// 供 Invocation 在处理 On Dispatcher 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for on dispatcher in Invocation. Re-evaluate after a state change.</para>
        /// </summary>
        public bool OnDispatcher { get; } = onDispatcher;
        /// <summary>
        /// 供等待方观察 Invocation 的 Result 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Result milestone in Invocation without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource<DfuiDialogResult> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 在 Invocation 中核对 Complete 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the complete scenario in Invocation within the supplied test conditions.</para>
        /// </summary>
        /// <param name="status">传给 Complete 的 DfuiDialogStatus 输入。省略时为 <c>DfuiDialogStatus.Accepted</c>。 / DfuiDialogStatus input to Complete. Defaults to <c>DfuiDialogStatus.Accepted</c>.</param>
        public void Complete(DfuiDialogStatus status = DfuiDialogStatus.Accepted) => Result.TrySetResult(new(status));
    }
    private sealed class Dispatcher : IDfuiDispatcher
    {
        /// <summary>
        /// 记录 Dispatcher 场景中的 InDispatch，用于核对预期和实际行为。
        /// <para>Captures in dispatch for comparing expected and observed behavior in Dispatcher.</para>
        /// </summary>
        public static AsyncLocal<bool> InDispatch { get; } = new();
        /// <summary>
        /// 记录 Dispatcher 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Dispatcher.</para>
        /// </summary>
        public int Calls { get; private set; }
        /// <summary>
        /// 供 Dispatcher 在处理 Reject 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for reject in Dispatcher. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Reject { get; init; }
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached => true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess => InDispatch.Value;
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="queue">传给 Attach 的 DispatcherQueue 输入。 / DispatcherQueue input to Attach.</param>
        public void Attach(DispatcherQueue queue) { }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 EnqueueAsync 所要求的操作。 / The current state prevents completion of enqueue async.</exception>
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 EnqueueAsync 所要求的操作。 / The current state prevents completion of enqueue async.</exception>
        public Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
