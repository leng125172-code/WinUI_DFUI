// ============================================================================
// 文件名称 / File Name   : ShortcutDialogTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ShortcutDialog 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ShortcutDialog.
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
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Shortcuts;
using Windows.System;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ShortcutDialog 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ShortcutDialog.</para>
/// </summary>
[TestClass]
public sealed class ShortcutDialogTests
{
    private static readonly DfuiShortcutGesture Key = new(VirtualKey.F9);

    /// <summary>
    /// 在 ShortcutDialog 场景下核对 <c>await shortcuts.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Modal Suppression Lasts Through Cancellation And Actual Presenter Closure by comparing <c>await shortcuts.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ModalSuppressionLastsThroughCancellationAndActualPresenterClosure()
    {
        using var ui = new ShortcutTests.TestUi();
        var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiDialogs();
        using var host = services.BuildServiceProvider();
        using var shortcuts = host.GetRequiredService<IDfuiShortcutService>().AttachWindow("main", ui);
        using var scope = shortcuts.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        var presenter = new Presenter();
        using var dialogs = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", ui, presenter);
        using var cancel = new CancellationTokenSource();
        var first = dialogs.ShowAsync(new() { Title = "First" }, cancel.Token);
        var active = await presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.IsTrue(active.OnUi);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
        cancel.Cancel(); await active.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
        active.Close.SetResult(new(DfuiDialogStatus.Dismissed));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => first).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
    }

    /// <summary>
    /// 在 ShortcutDialog 场景下核对 <c>await shortcuts.InvokeAsync(Key).ConfigureAwait(false)</c>，期望结果为 <c>DfuiShortcutStatus.Executed</c>。
    /// <para>Checks that Presenter Failure Always Releases Suppression by comparing <c>await shortcuts.InvokeAsync(Key).ConfigureAwait(false)</c> with <c>DfuiShortcutStatus.Executed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PresenterFailureAlwaysReleasesSuppression()
    {
        using var ui = new ShortcutTests.TestUi();
        var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiDialogs();
        using var host = services.BuildServiceProvider();
        using var shortcuts = host.GetRequiredService<IDfuiShortcutService>().AttachWindow("main", ui);
        using var scope = shortcuts.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        using var dialogs = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", ui, new Presenter { Fail = true });
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => dialogs.ShowAsync(new() { Title = "Failure" })).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
    }

    private sealed class Presenter : IDfuiDialogPresenter
    {
        /// <summary>
        /// 供 Presenter 在处理 Fail 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail in Presenter. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Fail;
        /// <summary>
        /// 记录 Presenter 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Presenter.</para>
        /// </summary>
        public Channel<Call> Calls { get; } = Channel.CreateUnbounded<Call>();
        /// <summary>
        /// 在 Presenter 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in Presenter within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Fail</c>。 / Rejected when a guard holds, including <c>Fail</c>.</exception>
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken token)
        {
            if (Fail) throw new InvalidOperationException("Fixture presenter failure.");
            var call = new Call { OnUi = SynchronizationContext.Current is ShortcutTests.TestUi };
            using var cancelled = token.Register(() => call.Cancelled.TrySetResult());
            Calls.Writer.TryWrite(call);
            return await call.Close.Task.ConfigureAwait(true);
        }
    }
    private sealed class Call
    {
        /// <summary>
        /// 供 Call 在处理 On Ui 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for on ui in Call. Re-evaluate after a state change.</para>
        /// </summary>
        public bool OnUi;
        /// <summary>
        /// 供等待方观察 Call 的 Cancelled 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Cancelled milestone in Call without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Call 的 Close 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Close milestone in Call without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource<DfuiDialogResult> Close { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
