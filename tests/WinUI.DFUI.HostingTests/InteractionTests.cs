// ============================================================================
// 文件名称 / File Name   : InteractionTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Interaction 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Interaction.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将 HostingTests 的实际输出与场景预期比对。
//                          Compare the observed HostingTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 Interaction 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Interaction.</para>
/// </summary>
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

    /// <summary>
    /// 检查 Interaction 场景结束时 <c>presenter.AllOnDispatcher</c> 为真。
    /// <para>Checks that Confirm Picker And Busy Share One Fifo And Run Work Off Dispatcher. The final condition <c>presenter.AllOnDispatcher</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 InteractionTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Picker Request Snapshots Mutable Extensions And Returns Immutable Paths by requiring NotSupportedException.</para>
    /// </summary>
    /// <param name="kind">用于初始化 Kind 的 DfuiFilePickerKind 值。 / DfuiFilePickerKind value used to initialize Kind.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Mixed Queue Overflow Is Explicit And Canceled Busy Never Starts by comparing <c>calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>(await next).Status</c>，期望结果为 <c>DfuiDialogStatus.Dismissed</c>。
    /// <para>Checks that Busy Failure Waits For Close Then Allows The Next Picker by comparing <c>(await next).Status</c> with <c>DfuiDialogStatus.Dismissed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 BusyFailureWaitsForCloseThenAllowsTheNextPicker 所要求的操作。 / The current state prevents completion of busy failure waits for close then allows the next picker.</exception>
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

    /// <summary>
    /// 验证 InteractionTests 拒绝不符合约束的输入，预期抛出 TaskCanceledException。
    /// <para>Checks that Active Busy Cancellation Waits For Work And Native Closure by requiring TaskCanceledException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>await busy</c>，期望结果为 <c>DfuiDialogStatus.Dismissed</c>。
    /// <para>Checks that User Busy Cancellation Returns Dismissed After Work Stops by comparing <c>await busy</c> with <c>DfuiDialogStatus.Dismissed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Interaction 场景结束时 <c>call.Cancellation.IsCancellationRequested</c> 为真。
    /// <para>Checks that Window Close Cancels Running Work And Completes All Typed Requests. The final condition <c>call.Cancellation.IsCancellationRequested</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 WindowCloseCancelsRunningWorkAndCompletesAllTypedRequests 所要求的操作。 / The current state prevents completion of window close cancels running work and completes all typed requests.</exception>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>await pending</c>，期望结果为 <c>DfuiDialogStatus.Accepted</c>。
    /// <para>Checks that Busy Guard Does Not Accept Missing Work Or Release Early For Custom Presenter by comparing <c>await pending</c> with <c>DfuiDialogStatus.Accepted</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>(await window.ShowAsync(Confirm())).Status</c>，期望结果为 <c>DfuiDialogStatus.Dismissed</c>。
    /// <para>Checks that Legacy Presenters Reject Optional Operations Without Breaking Confirmations by comparing <c>(await window.ShowAsync(Confirm())).Status</c> with <c>DfuiDialogStatus.Dismissed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 LegacyPresentersRejectOptionalOperationsWithoutBreakingConfirmations 所要求的操作。 / The current state prevents completion of legacy presenters reject optional operations without breaking confirmations.</exception>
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

    /// <summary>
    /// 验证 InteractionTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Invalid Picker Requests And Results Fail Before Presentation by requiring ArgumentException.</para>
    /// </summary>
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

    /// <summary>
    /// 在 Interaction 场景下核对 <c>(await window.ShowAsync(Confirm())).Status</c>，期望结果为 <c>DfuiDialogStatus.Dismissed</c>。
    /// <para>Checks that Presentation Failure Cancels Already Started Work And Restores The Queue by comparing <c>(await window.ShowAsync(Confirm())).Status</c> with <c>DfuiDialogStatus.Dismissed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Interaction 场景结束时 <c>secondCall.Cancellation.IsCancellationRequested</c> 为真。
    /// <para>Checks that AThrowing Cancellation Callback Cannot Prevent Other Windows From Closing. The final condition <c>secondCall.Cancellation.IsCancellationRequested</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 AThrowingCancellationCallbackCannotPreventOtherWindowsFromClosing 所要求的操作。 / The current state prevents completion of athrowing cancellation callback cannot prevent other windows from closing.</exception>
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

    /// <summary>
    /// 验证 InteractionTests 的场景 CanceledQueuedBusyReleasesTheCapturedWorkOwner，核对触发条件和可观察结果。
    /// <para>Checks that canceled Queued Busy Releases The Captured Work Owner.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <summary>
        /// 记录 Call 场景中的 Kind，用于核对预期和实际行为。
        /// <para>Captures kind for comparing expected and observed behavior in Call.</para>
        /// </summary>
        public string Kind { get; } = kind;
        /// <summary>
        /// 记录 Call 场景中的 Request，用于核对预期和实际行为。
        /// <para>Captures request for comparing expected and observed behavior in Call.</para>
        /// </summary>
        public object Request { get; } = request;
        /// <summary>
        /// 记录 Call 场景中的 Cancellation，用于核对预期和实际行为。
        /// <para>Captures cancellation for comparing expected and observed behavior in Call.</para>
        /// </summary>
        public CancellationToken Cancellation { get; } = cancellation;
        /// <summary>
        /// 供等待方观察 Call 的 Closed 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Closed milestone in Call without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource<object?> Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Call 的 Work Ended 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Work Ended milestone in Call without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource WorkEnded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 在 Call 中核对 Close 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the close scenario in Call within the supplied test conditions.</para>
        /// </summary>
        /// <param name="result">传给 TrySetResult 的 object? 输入。省略时为 <c>null</c>。 / object? input to TrySetResult. Defaults to <c>null</c>.</param>
        public void Close(object? result = null) => Closed.TrySetResult(result);
        /// <summary>
        /// 在 Call 中核对 Cancel User 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the cancel user scenario in Call within the supplied test conditions.</para>
        /// </summary>
        public void CancelUser() => cancelUser!();
    }
    private sealed class Presenter : IDfuiInteractionPresenter
    {
        /// <summary>
        /// 记录 Presenter 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Presenter.</para>
        /// </summary>
        public Channel<Call> Calls { get; } = Channel.CreateUnbounded<Call>();
        /// <summary>
        /// 供 Presenter 在处理 All On Dispatcher 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for all on dispatcher in Presenter. Re-evaluate after a state change.</para>
        /// </summary>
        public bool AllOnDispatcher { get; private set; } = true;
        private void Record(Call call) { AllOnDispatcher &= SynchronizationContext.Current is UiContext; Calls.Writer.TryWrite(call); }
        /// <summary>
        /// 在 Presenter 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
        {
            var call = new Call("confirm", request, cancellationToken); Record(call);
            return await call.Closed.Task as DfuiDialogResult ?? new(DfuiDialogStatus.Dismissed);
        }
        /// <summary>
        /// 在 Presenter 中核对 Pick 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the pick scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
        public async Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken)
        {
            var call = new Call("picker", request, cancellationToken); Record(call);
            return await call.Closed.Task as DfuiFilePickerResult ?? new(DfuiDialogStatus.Dismissed);
        }
        /// <summary>
        /// 在 Presenter 中核对 Run Busy 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the run busy scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
        public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
            // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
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
        /// <summary>
        /// 在 LegacyPresenter 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in LegacyPresenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken) => Task.FromResult(new DfuiDialogResult(DfuiDialogStatus.Dismissed));
    }
    private sealed class EarlyPresenter(bool start) : LegacyPresenter, IDfuiInteractionPresenter
    {
        /// <summary>
        /// 在 EarlyPresenter 中核对 Pick 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the pick scenario in EarlyPresenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 PickAsync 所要求的操作。 / The current state prevents completion of pick async.</exception>
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>
        /// 在 EarlyPresenter 中核对 Run Busy 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the run busy scenario in EarlyPresenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
        public Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        { if (start) _ = operation(cancellationToken); return Task.FromResult(DfuiDialogStatus.Accepted); }
    }
    private sealed class FailedPresenter(Task started) : LegacyPresenter, IDfuiInteractionPresenter
    {
        /// <summary>
        /// 在 FailedPresenter 中核对 Pick 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the pick scenario in FailedPresenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 PickAsync 所要求的操作。 / The current state prevents completion of pick async.</exception>
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>
        /// 在 FailedPresenter 中核对 Run Busy 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the run busy scenario in FailedPresenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 RunBusyAsync 所要求的操作。 / The current state prevents completion of run busy async.</exception>
        public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        { _ = operation(cancellationToken); await started; throw new InvalidOperationException("presenter failed after opening"); }
    }
    private sealed class UiContext(BlockingCollection<Action> queue) : SynchronizationContext
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 UiContext 中核对 Post 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the post scenario in UiContext within the supplied test conditions.</para>
        /// </remarks>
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
        /// <summary>
        /// 建立 UiDispatcher 的初始状态，供组件调用与数据传递使用。
        /// <para>Prepares the initial UiDispatcher state for component calls and data flow.</para>
        /// </summary>
        public UiDispatcher()
        {
            _thread = new Thread(() => { SynchronizationContext.SetSynchronizationContext(new UiContext(_queue)); foreach (var action in _queue.GetConsumingEnumerable()) action(); }) { IsBackground = true };
            _thread.Start();
        }
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached => true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess => Environment.CurrentManagedThreadId == _thread.ManagedThreadId;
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
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        public async Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        { T? result = default; await EnqueueAsync(() => { result = action(); }, priority); return result!; }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(async () => { try { await action(); completion.TrySetResult(); } catch (Exception error) { completion.TrySetException(error); } });
            return completion.Task;
        }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { _queue.CompleteAdding(); _thread.Join(TimeSpan.FromSeconds(5)); _queue.Dispose(); }
    }
}
