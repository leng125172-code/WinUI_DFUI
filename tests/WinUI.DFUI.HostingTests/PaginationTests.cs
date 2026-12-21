// ============================================================================
// 文件名称 / File Name   : PaginationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Pagination 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Pagination.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对分页与页码边界。
//                          Checks pagination and page limits using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 Pagination 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Pagination.</para>
/// </summary>
[TestClass]
public sealed class PaginationTests
{
    private sealed class Source : IDevicePageSource
    {
        /// <summary>
        /// 将 PaginationTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related PaginationTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;DevicePage&gt; 约定处理。 / TaskCompletionSource&lt;DevicePage&gt; input for result in this operation.</param>
        public sealed record Pending(DevicePageRequest Request, CancellationToken Token, TaskCompletionSource<DevicePage> Result);
        /// <summary>
        /// 记录 Source 场景中的 Requests，用于核对预期和实际行为。
        /// <para>Captures requests for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public List<Pending> Requests { get; } = [];
        /// <summary>
        /// 记录 Source 场景中的 Immediate，用于核对预期和实际行为。
        /// <para>Captures immediate for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public DevicePage? Immediate { get; set; }
        /// <summary>
        /// 在 Source 中核对 Load 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load scenario in Source within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
        public Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken token)
        {
            if (Immediate is { } page) return Task.FromResult(page);
            var result = new TaskCompletionSource<DevicePage>(TaskCreationOptions.RunContinuationsAsynchronously);
            Requests.Add(new(request, token, result)); return result.Task;
        }
    }
    private static DevicePage Page(int index, int total = 23, string id = "ST-01", int rows = 1) => new(index, total, Enumerable.Range(0, rows).Select(i => new DeviceRow(id + i, "Device")).ToArray());
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.State</c>，期望结果为 <c>DevicePageState.Content</c>。
    /// <para>Checks that Latest Page Wins When Older Provider Ignores Cancellation by comparing <c>vm.State</c> with <c>DevicePageState.Content</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LatestPageWinsWhenOlderProviderIgnoresCancellation()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var old = vm.LoadPageAsync(1); var latest = vm.LoadPageAsync(2);
        Assert.IsTrue(source.Requests[0].Token.IsCancellationRequested);
        source.Requests[1].Result.SetResult(Page(2, id: "latest")); await latest;
        source.Requests[0].Result.SetResult(Page(1, id: "stale")); await old;
        Assert.AreEqual(2, vm.PageIndex); Assert.AreEqual("latest0", vm.Rows[0].Id); Assert.AreEqual(DevicePageState.Content, vm.State);
    }
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.PageIndex</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Late Page Failure Cannot Replace Newer Success by comparing <c>vm.PageIndex</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LatePageFailureCannotReplaceNewerSuccess()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var old = vm.LoadPageAsync(1); var latest = vm.LoadPageAsync(2);
        source.Requests[1].Result.SetResult(Page(2)); await latest;
        source.Requests[0].Result.SetException(new IOException("late error")); await old;
        Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual(2, vm.PageIndex);
    }
    /// <summary>
    /// 检查 Pagination 场景结束时 <c>vm.RetryCommand.CanExecute(null)</c> 为假。
    /// <para>Checks that Failed Page Retries The Requested Index And Recovers. The final condition <c>vm.RetryCommand.CanExecute(null)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FailedPageRetriesTheRequestedIndexAndRecovers()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var failed = vm.LoadPageAsync(2); source.Requests[0].Result.SetException(new IOException("offline")); await failed;
        Assert.AreEqual(DevicePageState.Error, vm.State); Assert.IsTrue(vm.RetryCommand.CanExecute(null));
        var retry = vm.RetryAsync(); Assert.AreEqual(2, source.Requests[1].Request.PageIndex);
        source.Requests[1].Result.SetResult(Page(2)); await retry;
        Assert.AreEqual(DevicePageState.Content, vm.State); Assert.IsFalse(vm.RetryCommand.CanExecute(null));
    }
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Leaving Page Cancels And Rejects Late Delivery Before Reactivation by comparing <c>vm.Rows.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LeavingPageCancelsAndRejectsLateDeliveryBeforeReactivation()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var pending = vm.LoadPageAsync(0); vm.Deactivate(null!);
        Assert.IsTrue(source.Requests[0].Token.IsCancellationRequested); Assert.AreEqual(DevicePageState.Canceled, vm.State);
        source.Requests[0].Result.SetResult(Page(0)); await pending;
        Assert.AreEqual(0, vm.Rows.Count); Assert.AreEqual(DevicePageState.Canceled, vm.State);
        await vm.LoadPageAsync(1); Assert.AreEqual(1, source.Requests.Count);
        source.Immediate = Page(0); vm.Activate(null!);
        Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual(1, vm.Rows.Count);
    }
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>10</c>。
    /// <para>Checks that Page Size Change Resets Page And Invalidates Older Response by comparing <c>vm.Rows.Count</c> with <c>10</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PageSizeChangeResetsPageAndInvalidatesOlderResponse()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var seed = vm.LoadPageAsync(2); source.Requests[0].Result.SetResult(Page(2)); await seed;
        var old = vm.LoadPageAsync(3); var resized = vm.ChangePageSizeAsync(10);
        Assert.AreEqual(0, vm.PageIndex); Assert.AreEqual(0, vm.Rows.Count); Assert.AreEqual(10, source.Requests[2].Request.PageSize);
        Assert.IsTrue(source.Requests[1].Token.IsCancellationRequested);
        source.Requests[2].Result.SetResult(Page(0, rows: 10)); await resized;
        source.Requests[1].Result.SetResult(Page(3)); await old;
        Assert.AreEqual(0, vm.PageIndex); Assert.AreEqual(3, vm.PageCount); Assert.AreEqual(10, vm.Rows.Count);
    }
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.State</c>，期望结果为 <c>DevicePageState.Content</c>。
    /// <para>Checks that Empty And Large Counts Have Truthful Boundaries by comparing <c>vm.State</c> with <c>DevicePageState.Content</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task EmptyAndLargeCountsHaveTruthfulBoundaries()
    {
        var source = new Source { Immediate = new(0, 0, Array.Empty<DeviceRow>()) }; var vm = new PagedDevicesViewModel(source);
        vm.PageSizeSelection = -1; Assert.AreEqual(5, vm.PageSize);
        await vm.LoadPageAsync(0); Assert.AreEqual(0, vm.PageCount); Assert.AreEqual(DevicePageState.Empty, vm.State);
        source.Immediate = Page(0, int.MaxValue); await vm.LoadPageAsync(0);
        Assert.AreEqual(429496730, vm.PageCount); Assert.AreEqual(DevicePageState.Content, vm.State);
    }
    /// <summary>
    /// 在 Pagination 场景下核对 <c>vm.Rows.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Provider Page Is Reported As Failure by comparing <c>vm.Rows.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidProviderPageIsReportedAsFailure()
    {
        var source = new Source { Immediate = Page(8) }; var vm = new PagedDevicesViewModel(source);
        await vm.LoadPageAsync(0); Assert.AreEqual(DevicePageState.Error, vm.State); Assert.AreEqual(0, vm.Rows.Count);
    }
    /// <summary>
    /// 验证 PaginationTests 的场景 DemoSourceClampsAfterDatasetShrinksAndFailureCanRecover，核对触发条件和可观察结果。
    /// <para>Checks that demo Source Clamps After Dataset Shrinks And Failure Can Recover.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DemoSourceClampsAfterDatasetShrinksAndFailureCanRecover()
    {
        var source = new DemoDevicePageSource();
        var page = await source.LoadAsync(new(99, 10, false, false), CancellationToken.None);
        Assert.AreEqual(2, page.PageIndex); Assert.AreEqual(3, page.Rows.Count); Assert.AreEqual("ST-21", page.Rows[0].Id);
        var empty = await source.LoadAsync(new(99, 10, true, false), CancellationToken.None);
        Assert.AreEqual(0, empty.TotalCount); Assert.AreEqual(0, empty.Rows.Count);
        await Assert.ThrowsAsync<IOException>(() => source.LoadAsync(new(0, 5, false, true), CancellationToken.None));
        Assert.AreEqual(5, (await source.LoadAsync(new(0, 5, false, false), CancellationToken.None)).Rows.Count);
    }
}
