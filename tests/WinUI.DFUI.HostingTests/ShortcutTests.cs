// ============================================================================
// 文件名称 / File Name   : ShortcutTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Shortcut 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Shortcut.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对快捷键路由。
//                          Checks shortcut dispatch using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 Shortcut 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Shortcut.</para>
/// </summary>
[TestClass]
public sealed class ShortcutTests
{
    private static readonly DfuiShortcutGesture Key = new(VirtualKey.F9, VirtualKeyModifiers.Control);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// 验证 ShortcutTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Registration Is Idempotent And Host Local by requiring InvalidOperationException.</para>
    /// </summary>
    [TestMethod]
    public void RegistrationIsIdempotentAndHostLocal()
    {
        using var f = new Fixture(); using var other = new Fixture();
        Assert.AreEqual(1, f.Services.GetServices<IDfuiShortcutService>().Count());
        Assert.AreNotSame(f.Service, other.Service);
        Assert.AreSame(f.Window, f.Service.FindWindow("main"));
        Assert.ThrowsExactly<InvalidOperationException>(() => f.Service.AttachWindow("main", f.Ui));
    }

    /// <summary>
    /// 检查 Shortcut 场景结束时 <c>callbackUi &amp;&amp; predicateUi</c> 为真。
    /// <para>Checks that Background Invocation And Can Execute Run On Owning Ui. The final condition <c>callbackUi &amp;&amp; predicateUi</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BackgroundInvocationAndCanExecuteRunOnOwningUi()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        bool callbackUi = false, predicateUi = false;
        scope.Register(Key, _ => { callbackUi = f.Ui.HasThreadAccess; return Task.CompletedTask; }, () => predicateUi = f.Ui.HasThreadAccess);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.IsTrue(callbackUi && predicateUi);
    }

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Window And Page Conflicts Release Immediately On Disposal by comparing <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>second</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Same Gesture In Different Windows Is Independent by comparing <c>second</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SameGestureInDifferentWindowsIsIndependent()
    {
        using var f = new Fixture(); using var other = f.Service.AttachWindow("other", f.Ui);
        using var firstScope = f.Window.CreateScope(); using var secondScope = other.CreateScope(); int first = 0, second = 0;
        firstScope.Register(Key, _ => { first++; return Task.CompletedTask; }); secondScope.Register(Key, _ => { second++; return Task.CompletedTask; });
        await other.InvokeAsync(Key).ConfigureAwait(false); Assert.AreEqual(0, first); Assert.AreEqual(1, second);
    }

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Disabled Command Does Not Execute And Can Be Enabled by comparing <c>calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisabledCommandDoesNotExecuteAndCanBeEnabled()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); bool enabled = false; int calls = 0;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; }, () => enabled);
        Assert.AreEqual(DfuiShortcutStatus.Disabled, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        enabled = true; Assert.AreEqual(DfuiShortcutStatus.Executed, await f.Window.InvokeAsync(Key).ConfigureAwait(false)); Assert.AreEqual(1, calls);
    }

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Callback And Predicate Failures Are Observed Without Breaking Next Command by comparing <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 CallbackAndPredicateFailuresAreObservedWithoutBreakingNextCommand 所要求的操作。 / The current state prevents completion of callback and predicate failures are observed without breaking next command.</exception>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await first.ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Running Command Cannot Reenter by comparing <c>await first.ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RunningCommandCannotReenter()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); var entered = Signal(); var release = Signal();
        scope.Register(Key, async _ => { entered.SetResult(); await release.Task.ConfigureAwait(true); });
        var first = f.Window.InvokeAsync(Key); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Busy, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        release.SetResult(); Assert.AreEqual(DfuiShortcutStatus.Executed, await first.ConfigureAwait(false));
    }

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Scope Disposal Cancels Running Work And Releases Gesture by comparing <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ShortcutTests 拒绝不符合约束的输入，预期抛出 TaskCanceledException。
    /// <para>Checks that Caller Cancellation Cancels The Command Token by requiring TaskCanceledException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Nested Suppression Is Window Local And Idempotent by comparing <c>await f.Window.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Queued Invocation Cannot Call An Unregistered Page by comparing <c>calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ShortcutTests 的场景 WindowCloseCompletesQueuedInvocationEvenBeforeDispatcherDrains，核对触发条件和可观察结果。
    /// <para>Checks that window Close Completes Queued Invocation Even Before Dispatcher Drains.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Predicate May Dispose Its Scope Without Invoking An Old Delegate by comparing <c>calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PredicateMayDisposeItsScopeWithoutInvokingAnOldDelegate()
    {
        using var f = new Fixture(); var scope = f.Window.CreateScope(); int calls = 0;
        scope.Register(Key, _ => { calls++; return Task.CompletedTask; }, () => { scope.Dispose(); return true; });
        Assert.AreEqual(DfuiShortcutStatus.NotFound, await f.Window.InvokeAsync(Key).ConfigureAwait(false)); Assert.AreEqual(0, calls);
    }

    /// <summary>
    /// 验证 ShortcutTests 的场景 NativeRoutingProtectsEditorsAndRequiresExplicitInputOptIn，核对触发条件和可观察结果。
    /// <para>Checks that native Routing Protects Editors And Requires Explicit Input Opt In.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ShortcutTests 的场景 AltGrTextInputIsPreserved，核对触发条件和可观察结果。
    /// <para>Checks that alt Gr Text Input Is Preserved.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AltGrTextInputIsPreserved()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        var gesture = new DfuiShortcutGesture(VirtualKey.K, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu);
        scope.Register(gesture, _ => Task.CompletedTask, options: new() { AllowInTextInput = true });
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await Route(f, gesture, true).ConfigureAwait(false));
        Assert.AreEqual(DfuiShortcutStatus.Executed, await Route(f, gesture, false).ConfigureAwait(false));
    }

    /// <summary>
    /// 验证 ShortcutTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Invalid Or Operating System Gestures Are Rejected by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void InvalidOrOperatingSystemGesturesAreRejected()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope();
        foreach (var gesture in new[] { default(DfuiShortcutGesture), new(VirtualKey.K), new(VirtualKey.K, VirtualKeyModifiers.Windows),
            new(VirtualKey.Control, VirtualKeyModifiers.Control), new(VirtualKey.F4, VirtualKeyModifiers.Menu), new(VirtualKey.Tab, VirtualKeyModifiers.Menu),
            new(VirtualKey.Delete, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu) })
            Assert.ThrowsExactly<ArgumentException>(() => scope.Register(gesture, _ => Task.CompletedTask));
    }

    /// <summary>
    /// 检查 Shortcut 场景结束时 <c>weak.IsAlive</c> 为假。
    /// <para>Checks that Disposed Registration Does Not Retain Its View Model. The final condition <c>weak.IsAlive</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void DisposedRegistrationDoesNotRetainItsViewModel()
    {
        using var f = new Fixture(); using var scope = f.Window.CreateScope(); var (weak, registration) = RegisterOwner(scope);
        registration.Dispose();
        for (int i = 0; i < 3 && weak.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Assert.IsFalse(weak.IsAlive); GC.KeepAlive(registration);
    }

    /// <summary>
    /// 验证 ShortcutTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Old Window Disposal Does Not Remove AReplacement Context by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OldWindowDisposalDoesNotRemoveAReplacementContext()
    {
        using var f = new Fixture(); f.Window.Dispose(); using var replacement = f.Service.AttachWindow("main", f.Ui);
        f.Window.Dispose(); Assert.AreSame(replacement, f.Service.FindWindow("main"));
        Assert.AreEqual(DfuiShortcutStatus.WindowClosed, await f.Window.InvokeAsync(Key).ConfigureAwait(false));
        Assert.ThrowsExactly<ObjectDisposedException>(() => f.Window.CreateScope());
    }

    /// <summary>
    /// 验证 ShortcutTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Stop Cancels Scopes And Suppresses New Page Registrations Before Host Disposal by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ShortcutTests 的场景 StopCompletesQueuedInvocationsWithoutWaitingForTheUiQueue，核对触发条件和可观察结果。
    /// <para>Checks that stop Completes Queued Invocations Without Waiting For The Ui Queue.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Can Execute Reentry Cannot Execute The Same Registration Twice by comparing <c>calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>nextCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Queued Invocation Does Not Retarget To ANew Page Registration by comparing <c>nextCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Shortcut 场景下核对 <c>await running.ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Cancelled</c>。
    /// <para>Checks that Scope Revokes All Gestures Before Running Cancellation Callbacks by comparing <c>await running.ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Cancelled</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Shortcut 场景结束时 <c>weak.IsAlive</c> 为假。
    /// <para>Checks that Stop Does Not Retain Delegates From Late Page Scopes. The final condition <c>weak.IsAlive</c> must be false.</para>
    /// </summary>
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
        /// <summary>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </summary>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task Execute(CancellationToken token) => Task.CompletedTask;
        /// <summary>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </summary>
        /// <returns>满足 CanExecute 判定条件时为真。 / True when the can execute condition holds.</returns>
        public bool CanExecute() => true;
    }
    private sealed class Fixture : IDisposable
    {
        /// <summary>
        /// 记录 Fixture 场景中的 Ui，用于核对预期和实际行为。
        /// <para>Captures ui for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public TestUi Ui { get; } = new();
        /// <summary>
        /// 记录 Fixture 场景中的 Services，用于核对预期和实际行为。
        /// <para>Captures services for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public ServiceProvider Services { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Service，用于核对预期和实际行为。
        /// <para>Captures service for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public IDfuiShortcutService Service { get; }
        /// <summary>
        /// 记录 Fixture 场景中的 Window，用于核对预期和实际行为。
        /// <para>Captures window for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public IDfuiShortcutWindow Window { get; }
        /// <summary>
        /// 建立 Fixture 的初始状态，供快捷键路由使用。
        /// <para>Prepares the initial Fixture state for shortcut dispatch.</para>
        /// </summary>
        public Fixture()
        {
            var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiShortcuts();
            Services = services.BuildServiceProvider(); Service = Services.GetRequiredService<IDfuiShortcutService>();
            Window = Service.AttachWindow("main", Ui);
        }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { Services.Dispose(); Ui.Dispose(); }
    }
    internal sealed class TestUi : SynchronizationContext, IDfuiDispatcher, IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;
        private int _threadId;
        private int _pending;
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached => true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess => Environment.CurrentManagedThreadId == _threadId;
        /// <summary>
        /// 建立 TestUi 的初始状态，供快捷键路由使用。
        /// <para>Prepares the initial TestUi state for shortcut dispatch.</para>
        /// </summary>
        public TestUi()
        {
            var ready = Signal(); _thread = new(() =>
            {
                _threadId = Environment.CurrentManagedThreadId; SetSynchronizationContext(this); ready.SetResult();
                foreach (var action in _queue.GetConsumingEnumerable()) action();
            }) { IsBackground = true };
            _thread.Start(); ready.Task.GetAwaiter().GetResult();
        }
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="dispatcherQueue">传给 Attach 的 DispatcherQueue 输入。 / DispatcherQueue input to Attach.</param>
        /// <exception cref="NotSupportedException">当前状态无法完成 Attach 所要求的操作。 / The current state prevents completion of attach.</exception>
        public void Attach(DispatcherQueue dispatcherQueue) => throw new NotSupportedException();
        /// <inheritdoc />
        /// <remarks>
        /// 在 TestUi 中核对 Post 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the post scenario in TestUi within the supplied test conditions.</para>
        /// </remarks>
        public override void Post(SendOrPostCallback callback, object? state) => _queue.Add(() => callback(state));
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
            => EnqueueAsync(() => { action(); return Task.CompletedTask; }, priority);
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="function">本次调用使用的 function 委托，由调用方提供。 / Caller-provided delegate for function.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            if (HasThreadAccess) return Task.FromResult(function());
            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(() => { try { completion.SetResult(function()); } catch (Exception error) { completion.SetException(error); } });
            return completion.Task;
        }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            SpinWait.SpinUntil(() => Volatile.Read(ref _pending) == 0, TimeSpan.FromSeconds(5));
            _queue.CompleteAdding();
            if (_thread.Join(TimeSpan.FromSeconds(5))) _queue.Dispose();
        }
    }
}
