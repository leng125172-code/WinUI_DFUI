// ============================================================================
// 文件名称 / File Name   : IoPointTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 IoPoint 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for IoPoint.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对输入输出点状态。
//                          Checks I/O point status using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 IoPoint 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for IoPoint.</para>
/// </summary>
[TestClass]
public sealed class IoPointTests
{
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Offline</c>。
    /// <para>Checks that Io Defaults To Offline With Stable Identity by comparing <c>point.State</c> with <c>IndustrialIoState.Offline</c>.</para>
    /// </summary>
    [TestMethod]
    public void IoDefaultsToOfflineWithStableIdentity()
    { var point = new IndustrialIoPoint("DI-001"); Assert.AreEqual("DI-001", point.Id); Assert.AreEqual("", point.Label); Assert.AreEqual(IndustrialIoState.Offline, point.State); }
    /// <summary>
    /// 验证 IoPointTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Io Rejects Missing Or Oversized Identity by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void IoRejectsMissingOrOversizedIdentity()
    { foreach (string id in new[] { "", " ", "\t", new string('x', 129) }) Assert.Throws<ArgumentException>(() => new IndustrialIoPoint(id)); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoPreservesIdentityRatherThanTrimmingOrRenaming，核对触发条件和可观察结果。
    /// <para>Checks that io Preserves Identity Rather Than Trimming Or Renaming.</para>
    /// </summary>
    [TestMethod]
    public void IoPreservesIdentityRatherThanTrimmingOrRenaming()
    { var point = new IndustrialIoPoint(" DI-001 ", "Door"); point.Label = "Valve"; point.State = IndustrialIoState.Normal; Assert.AreEqual(" DI-001 ", point.Id); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoDuplicateLabelsDoNotConflatePointIdentities，核对触发条件和可观察结果。
    /// <para>Checks that io Duplicate Labels Do Not Conflate Point Identities.</para>
    /// </summary>
    [TestMethod]
    public void IoDuplicateLabelsDoNotConflatePointIdentities()
    { var a = new IndustrialIoPoint("A", "Door"); var b = new IndustrialIoPoint("B", "Door"); Assert.AreNotEqual(a, b); Assert.AreNotEqual(a.Id, b.Id); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoCyclesAllFiveStatesOnTheSameInstance，核对触发条件和可观察结果。
    /// <para>Checks that io Cycles All Five States On The Same Instance.</para>
    /// </summary>
    [TestMethod]
    public void IoCyclesAllFiveStatesOnTheSameInstance()
    { var point = new IndustrialIoPoint("A"); foreach (var state in Enum.GetValues<IndustrialIoState>()) { point.State = state; Assert.AreEqual(state, point.State); Assert.AreEqual("A", point.Id); } }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Offline</c>。
    /// <para>Checks that Io Rejects Unknown States Before Mutating by comparing <c>point.State</c> with <c>IndustrialIoState.Offline</c>.</para>
    /// </summary>
    [TestMethod]
    public void IoRejectsUnknownStatesBeforeMutating()
    { var point = new IndustrialIoPoint("A"); foreach (var state in new[] { (IndustrialIoState)(-1), (IndustrialIoState)5, (IndustrialIoState)int.MaxValue }) { Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.State = state); Assert.AreEqual(IndustrialIoState.Offline, point.State); } }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoLabelsHaveABoundedLength，核对触发条件和可观察结果。
    /// <para>Checks that io Labels Have ABounded Length.</para>
    /// </summary>
    [TestMethod]
    public void IoLabelsHaveABoundedLength()
    { var point = new IndustrialIoPoint("A", new string('a', 512)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.Label = new string('b', 513)); Assert.AreEqual(new string('a', 512), point.Label); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Io Duplicate Update Raises No Events by comparing <c>count</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void IoDuplicateUpdateRaisesNoEvents()
    { var point = new IndustrialIoPoint("A", "Door"); int count = 0; point.PropertyChanged += (_, _) => count++; point.State = IndustrialIoState.Offline; point.Label = "Door"; point.UpdateAsync(IndustrialIoState.Offline, "Door").GetAwaiter().GetResult(); Assert.AreEqual(0, count); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoLabelChangeNotifiesOnlyAffectedProperties，核对触发条件和可观察结果。
    /// <para>Checks that io Label Change Notifies Only Affected Properties.</para>
    /// </summary>
    [TestMethod]
    public void IoLabelChangeNotifiesOnlyAffectedProperties()
    { var point = new IndustrialIoPoint("A"); var names = new List<string?>(); point.PropertyChanged += (_, e) => names.Add(e.PropertyName); point.Label = "Valve"; CollectionAssert.AreEqual(new[] { "Label", "AccessibleText" }, names); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoStateChangeNotifiesTextSymbolAndAccessibleName，核对触发条件和可观察结果。
    /// <para>Checks that io State Change Notifies Text Symbol And Accessible Name.</para>
    /// </summary>
    [TestMethod]
    public void IoStateChangeNotifiesTextSymbolAndAccessibleName()
    { var point = new IndustrialIoPoint("A"); var names = new List<string?>(); point.PropertyChanged += (_, e) => names.Add(e.PropertyName); point.State = IndustrialIoState.Pulse; CollectionAssert.AreEqual(new[] { "State", "StateText", "SymbolText", "AccessibleText" }, names); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Warning</c>。
    /// <para>Checks that Io Publishes An Atomic State And Label Snapshot by comparing <c>point.State</c> with <c>IndustrialIoState.Warning</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoPublishesAnAtomicStateAndLabelSnapshot()
    { var point = new IndustrialIoPoint("A"); point.PropertyChanged += (_, _) => { Assert.AreEqual("Door", point.Label); Assert.AreEqual(IndustrialIoState.Warning, point.State); }; await point.UpdateAsync(IndustrialIoState.Warning, "Door").ConfigureAwait(false); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoInvalidAsyncUpdateCannotPartiallyChangeState，核对触发条件和可观察结果。
    /// <para>Checks that io Invalid Async Update Cannot Partially Change State.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoInvalidAsyncUpdateCannotPartiallyChangeState()
    { var point = new IndustrialIoPoint("A", "old"); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => point.UpdateAsync(IndustrialIoState.Fault, new string('x', 513))); await point.UpdateAsync(IndustrialIoState.Normal).ConfigureAwait(false); Assert.AreEqual("old", point.Label); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Offline</c>。
    /// <para>Checks that Io Default Model Rejects Worker Thread Mutation by comparing <c>point.State</c> with <c>IndustrialIoState.Offline</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoDefaultModelRejectsWorkerThreadMutation()
    { using var ui = new ShortcutTests.TestUi(); var point = await ui.EnqueueAsync(() => new IndustrialIoPoint("A")).ConfigureAwait(false); await Task.Run(() => { Assert.ThrowsExactly<InvalidOperationException>(() => point.State = IndustrialIoState.Fault); Assert.ThrowsExactly<InvalidOperationException>(() => point.UpdateAsync(IndustrialIoState.Normal)); }).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Offline, point.State); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoAttachedDispatcherPublishesOnItsUiThread，核对触发条件和可观察结果。
    /// <para>Checks that io Attached Dispatcher Publishes On Its Ui Thread.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoAttachedDispatcherPublishesOnItsUiThread()
    { using var ui = new ShortcutTests.TestUi(); var point = new IndustrialIoPoint("A", dispatcher: ui); int events = 0; point.PropertyChanged += (_, _) => { Assert.IsTrue(ui.HasThreadAccess); events++; }; await point.UpdateAsync(IndustrialIoState.Normal, "Door").ConfigureAwait(false); Assert.AreEqual(5, events); Assert.AreEqual("Door", point.Label); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Warning</c>。
    /// <para>Checks that Io Dispatcher Rejects Direct Worker Setter by comparing <c>point.State</c> with <c>IndustrialIoState.Warning</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoDispatcherRejectsDirectWorkerSetter()
    { using var ui = new ShortcutTests.TestUi(); var point = new IndustrialIoPoint("A", dispatcher: ui); Assert.ThrowsExactly<InvalidOperationException>(() => point.State = IndustrialIoState.Fault); await ui.EnqueueAsync(() => point.State = IndustrialIoState.Warning).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Warning, point.State); }
    /// <summary>
    /// 验证 IoPointTests 的场景 IoUnattachedDispatcherRejectsEvenOwnerUpdates，核对触发条件和可观察结果。
    /// <para>Checks that io Unattached Dispatcher Rejects Even Owner Updates.</para>
    /// </summary>
    [TestMethod]
    public void IoUnattachedDispatcherRejectsEvenOwnerUpdates()
    { var dispatcher = new HeldDispatcher { IsAttached = false }; var point = new IndustrialIoPoint("A", dispatcher: dispatcher); Assert.ThrowsExactly<InvalidOperationException>(() => point.UpdateAsync(IndustrialIoState.Normal)); Assert.IsNull(dispatcher.Pending); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Normal</c>。
    /// <para>Checks that Io Queued Null Label Keeps Latest Label At Delivery by comparing <c>point.State</c> with <c>IndustrialIoState.Normal</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoQueuedNullLabelKeepsLatestLabelAtDelivery()
    { var dispatcher = new HeldDispatcher(); var point = new IndustrialIoPoint("A", "old", dispatcher: dispatcher); Task update = point.UpdateAsync(IndustrialIoState.Normal); dispatcher.HasThreadAccess = true; point.Label = "latest"; dispatcher.Deliver(); await update.ConfigureAwait(false); Assert.AreEqual("latest", point.Label); Assert.AreEqual(IndustrialIoState.Normal, point.State); }
    /// <summary>
    /// 在 IoPoint 场景下核对 <c>point.State</c>，期望结果为 <c>IndustrialIoState.Offline</c>。
    /// <para>Checks that Io Canceled Dispatch Is Visible Without Mutation by comparing <c>point.State</c> with <c>IndustrialIoState.Offline</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IoCanceledDispatchIsVisibleWithoutMutation()
    { var dispatcher = new HeldDispatcher(); var point = new IndustrialIoPoint("A", dispatcher: dispatcher); Task update = point.UpdateAsync(IndustrialIoState.Fault); dispatcher.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await update.ConfigureAwait(false)).ConfigureAwait(false); Assert.AreEqual(IndustrialIoState.Offline, point.State); }

    private sealed class HeldDispatcher : IDfuiDispatcher
    {
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached { get; set; } = true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess { get; set; }
        /// <summary>
        /// 记录 HeldDispatcher 场景中的 Pending，用于核对预期和实际行为。
        /// <para>Captures pending for comparing expected and observed behavior in HeldDispatcher.</para>
        /// </summary>
        public Action? Pending { get; private set; }
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="queue">传给 Attach 的 DispatcherQueue 输入。 / DispatcherQueue input to Attach.</param>
        /// <exception cref="NotSupportedException">当前状态无法完成 Attach 所要求的操作。 / The current state prevents completion of attach.</exception>
        public void Attach(DispatcherQueue queue) => throw new NotSupportedException();
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) { Pending = action; return _completion.Task; }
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
        /// <exception cref="NotSupportedException">当前状态无法完成 EnqueueAsync 所要求的操作。 / The current state prevents completion of enqueue async.</exception>
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => throw new NotSupportedException();
        /// <summary>
        /// 在 HeldDispatcher 中核对 Deliver 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the deliver scenario in HeldDispatcher within the supplied test conditions.</para>
        /// </summary>
        public void Deliver() { Pending!(); _completion.SetResult(); }
        /// <summary>
        /// 在 HeldDispatcher 中核对 Cancel 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the cancel scenario in HeldDispatcher within the supplied test conditions.</para>
        /// </summary>
        public void Cancel() => _completion.SetCanceled();
    }
}
