// ============================================================================
// 文件名称 / File Name   : HierarchyTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Hierarchy 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Hierarchy.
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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 Hierarchy 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Hierarchy.</para>
/// </summary>
[TestClass]
public sealed class HierarchyTests
{
    private sealed class Source : IHierarchySource
    {
        /// <summary>
        /// 将 HierarchyTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related HierarchyTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次处理使用的 Result 集合，调用期间保持内容稳定。 / Input sequence for result. Keep it stable during the call.</param>
        public sealed record ChildrenCall(string Id, CancellationToken Token, TaskCompletionSource<IReadOnlyList<HierarchyItem>> Result);
        /// <summary>
        /// 将 HierarchyTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related HierarchyTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;HierarchyDetail&gt; 约定处理。 / TaskCompletionSource&lt;HierarchyDetail&gt; input for result in this operation.</param>
        public sealed record DetailCall(string Id, CancellationToken Token, TaskCompletionSource<HierarchyDetail> Result);
        /// <summary>
        /// 记录 Source 场景中的 Children，用于核对预期和实际行为。
        /// <para>Captures children for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public List<ChildrenCall> Children { get; } = [];
        /// <summary>
        /// 记录 Source 场景中的 Details，用于核对预期和实际行为。
        /// <para>Captures details for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public List<DetailCall> Details { get; } = [];
        /// <summary>
        /// 记录 Source 场景中的 ImmediateChildren，用于核对预期和实际行为。
        /// <para>Captures immediate children for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public IReadOnlyList<HierarchyItem>? ImmediateChildren { get; set; }
        /// <summary>
        /// 记录 Source 场景中的 ImmediateDetail，用于核对预期和实际行为。
        /// <para>Captures immediate detail for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public HierarchyDetail? ImmediateDetail { get; set; }
        /// <summary>
        /// 在 Source 中核对 Load Children 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load children scenario in Source within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 LoadChildrenAsync 的 string 输入。 / string input to LoadChildrenAsync.</param>
        /// <param name="fail">传给 LoadChildrenAsync 的 bool 输入。 / bool input to LoadChildrenAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 LoadChildrenAsync 的处理结果。 / Await for the result of load children.</returns>
        public Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token)
        {
            if (ImmediateChildren is { } result) return Task.FromResult(result);
            var task = new TaskCompletionSource<IReadOnlyList<HierarchyItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
            Children.Add(new(id, token, task)); return task.Task;
        }
        /// <summary>
        /// 在 Source 中核对 Load Detail 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load detail scenario in Source within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 LoadDetailAsync 的 string 输入。 / string input to LoadDetailAsync.</param>
        /// <param name="fail">传给 LoadDetailAsync 的 bool 输入。 / bool input to LoadDetailAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 LoadDetailAsync 的处理结果。 / Await for the result of load detail.</returns>
        public Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token)
        {
            if (ImmediateDetail is { } result) return Task.FromResult(result);
            var task = new TaskCompletionSource<HierarchyDetail>(TaskCreationOptions.RunContinuationsAsynchronously);
            Details.Add(new(id, token, task)); return task.Task;
        }
    }
    /// <summary>
    /// 在 Hierarchy 场景下核对 <c>source.Children.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Repeated Expansion Shares One Pending Load by comparing <c>source.Children.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RepeatedExpansionSharesOnePendingLoad()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var first = vm.ExpandAsync(root); var repeated = vm.ExpandAsync(root);
        Assert.AreSame(first, repeated); Assert.AreEqual(1, source.Children.Count);
        source.Children[0].Result.SetResult([new("line", "Line", true)]); await first;
        Assert.IsTrue(root.HasLoaded); Assert.IsFalse(root.HasUnrealizedChildren); Assert.AreEqual(1, root.Children.Count);
        await vm.ExpandAsync(root); Assert.AreEqual(1, source.Children.Count);
    }
    /// <summary>
    /// 检查 Hierarchy 场景结束时 <c>root.IsLoading</c> 为假。
    /// <para>Checks that Collapsed Old Load Cannot Append After Reexpansion. The final condition <c>root.IsLoading</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CollapsedOldLoadCannotAppendAfterReexpansion()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var old = vm.ExpandAsync(root); vm.Collapse(root); Assert.IsTrue(source.Children[0].Token.IsCancellationRequested);
        var latest = vm.ExpandAsync(root); source.Children[1].Result.SetResult([new("new", "New", false)]); await latest;
        source.Children[0].Result.SetResult([new("old", "Old", false)]); await old;
        Assert.AreEqual(1, root.Children.Count); Assert.AreEqual("new", root.Children[0].Id); Assert.IsFalse(root.IsLoading);
    }
    /// <summary>
    /// 检查 Hierarchy 场景结束时 <c>a.HasLoaded &amp;&amp; b.HasLoaded</c> 为真。
    /// <para>Checks that Independent Branches Load Without Canceling Each Other. The final condition <c>a.HasLoaded &amp;&amp; b.HasLoaded</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IndependentBranchesLoadWithoutCancelingEachOther()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source);
        var a = new HierarchyItem("a", "A", true); var b = new HierarchyItem("b", "B", true);
        vm.Roots[0].Children.Add(a); vm.Roots[0].Children.Add(b);
        var first = vm.ExpandAsync(a); var second = vm.ExpandAsync(b);
        Assert.IsFalse(source.Children[0].Token.IsCancellationRequested);
        source.Children[1].Result.SetResult([new("b1", "B1", false)]); await second;
        source.Children[0].Result.SetResult([new("a1", "A1", false)]); await first;
        Assert.IsTrue(a.HasLoaded && b.HasLoaded);
    }
    /// <summary>
    /// 在 Hierarchy 场景下核对 <c>source.Children.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Empty Branch Becomes Terminal And Does Not Reload by comparing <c>source.Children.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task EmptyBranchBecomesTerminalAndDoesNotReload()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var load = vm.ExpandAsync(root); source.Children[0].Result.SetResult([]); await load;
        Assert.IsTrue(root.HasLoaded); Assert.IsFalse(root.HasUnrealizedChildren); Assert.AreEqual("没有子项", root.Status);
        await vm.ExpandAsync(root); Assert.AreEqual(1, source.Children.Count);
    }
    /// <summary>
    /// 在 Hierarchy 场景下核对 <c>root.Children.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Failed Children Remain Retryable Without Duplicate Rows by comparing <c>root.Children.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FailedChildrenRemainRetryableWithoutDuplicateRows()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var failed = vm.ExpandAsync(root); source.Children[0].Result.SetException(new IOException("offline")); await failed;
        Assert.IsFalse(root.HasLoaded); Assert.IsTrue(root.HasUnrealizedChildren); StringAssert.Contains(root.Status, "加载失败");
        var retry = vm.ExpandAsync(root); source.Children[1].Result.SetResult([new("a", "A", false)]); await retry;
        Assert.IsTrue(root.HasLoaded); Assert.AreEqual(1, root.Children.Count);
    }
    /// <summary>
    /// 在 Hierarchy 场景下核对 <c>vm.DetailState</c>，期望结果为 <c>DevicePageState.Content</c>。
    /// <para>Checks that Late Detail Failure Cannot Replace Newer Selection by comparing <c>vm.DetailState</c> with <c>DevicePageState.Content</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LateDetailFailureCannotReplaceNewerSelection()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source);
        var a = new HierarchyItem("a", "A", false); var b = new HierarchyItem("b", "B", false); vm.Roots[0].Children.Add(a); vm.Roots[0].Children.Add(b);
        var old = vm.SelectAsync(a); var latest = vm.SelectAsync(b); Assert.IsTrue(source.Details[0].Token.IsCancellationRequested);
        source.Details[1].Result.SetResult(new("B detail", "new")); await latest;
        source.Details[0].Result.SetException(new IOException("stale")); await old;
        Assert.AreSame(b, vm.SelectedItem); Assert.AreEqual("B detail", vm.DetailTitle); Assert.AreEqual(DevicePageState.Content, vm.DetailState);
    }
    /// <summary>
    /// 验证 HierarchyTests 的场景 LeavingHierarchyCancelsChildrenAndDetailsAndRejectsLateResults，核对触发条件和可观察结果。
    /// <para>Checks that leaving Hierarchy Cancels Children And Details And Rejects Late Results.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LeavingHierarchyCancelsChildrenAndDetailsAndRejectsLateResults()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var children = vm.ExpandAsync(root); var detail = vm.SelectAsync(root); vm.Deactivate(null!);
        Assert.IsTrue(source.Children[0].Token.IsCancellationRequested && source.Details[0].Token.IsCancellationRequested);
        source.Children[0].Result.SetResult([new("stale", "Stale", false)]); source.Details[0].Result.SetResult(new("old", "old")); await Task.WhenAll(children, detail);
        Assert.AreEqual(0, root.Children.Count); Assert.AreEqual(DevicePageState.Canceled, vm.DetailState);
        await vm.RetryDetailAsync(); Assert.AreEqual(1, source.Details.Count);
        source.ImmediateChildren = [new("fresh", "Fresh", false)]; source.ImmediateDetail = new("fresh detail", "new"); vm.Activate(null!);
        Assert.AreEqual("fresh", root.Children[0].Id); Assert.AreEqual("fresh detail", vm.DetailTitle);
    }
    /// <summary>
    /// 验证 HierarchyTests 的场景 DuplicateOrAncestorChildIdsFailWithoutPartialCommit，核对触发条件和可观察结果。
    /// <para>Checks that duplicate Or Ancestor Child Ids Fail Without Partial Commit.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DuplicateOrAncestorChildIdsFailWithoutPartialCommit()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var first = vm.ExpandAsync(root); source.Children[0].Result.SetResult([new("dup", "A", false), new("dup", "B", false)]); await first;
        Assert.AreEqual(0, root.Children.Count); Assert.IsFalse(root.HasLoaded);
        var retry = vm.ExpandAsync(root); source.Children[1].Result.SetResult([new(root.Id, "cycle", true)]); await retry;
        Assert.AreEqual(0, root.Children.Count); StringAssert.Contains(root.Status, "加载失败");
    }
}
