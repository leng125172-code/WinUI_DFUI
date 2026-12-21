// ============================================================================
// 文件名称 / File Name   : DataListTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 DataList 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for DataList.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对列表数据与选择。
//                          Checks list data and selection using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;

namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 DataList 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for DataList.</para>
/// </summary>
[TestClass]
public sealed class DataListTests
{
    private sealed class Source : IDeviceListSource
    {
        /// <summary>
        /// 将 DataListTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related DataListTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Query">本次调用的 Query 输入，按 DeviceListQuery 约定处理。 / DeviceListQuery input for query in this operation.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;DeviceListPage&gt; 约定处理。 / TaskCompletionSource&lt;DeviceListPage&gt; input for result in this operation.</param>
        public sealed record Pending(DeviceListQuery Query, CancellationToken Token, TaskCompletionSource<DeviceListPage> Result);
        /// <summary>
        /// 记录 Source 场景中的 Requests，用于核对预期和实际行为。
        /// <para>Captures requests for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public List<Pending> Requests { get; } = [];
        /// <summary>
        /// 记录 Source 场景中的 Immediate，用于核对预期和实际行为。
        /// <para>Captures immediate for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public DeviceListPage? Immediate { get; set; }
        /// <summary>
        /// 在 Source 中核对 Query 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the query scenario in Source within the supplied test conditions.</para>
        /// </summary>
        /// <param name="query">传给 QueryAsync 的 DeviceListQuery 输入。 / DeviceListQuery input to QueryAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 QueryAsync 的处理结果。 / Await for the result of query.</returns>
        public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token)
        {
            if (Immediate is { } page) return Task.FromResult(page);
            var result = new TaskCompletionSource<DeviceListPage>(TaskCreationOptions.RunContinuationsAsynchronously);
            Requests.Add(new(query, token, result)); return result.Task;
        }
    }
    private static DeviceListPage Page(int index, params string[] ids) => new(index, 10000, ids.Select(id => new DeviceListRow(id, "Device", "Line A")).ToArray());
    /// <summary>
    /// 验证 DataListTests 的场景 CatalogFiltersBeforeSortingAndPaging，核对触发条件和可观察结果。
    /// <para>Checks that catalog Filters Before Sorting And Paging.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CatalogFiltersBeforeSortingAndPaging()
    {
        var source = new DemoDeviceListSource();
        var page = await source.QueryAsync(new("st-0001", true, 0, 25), CancellationToken.None);
        Assert.AreEqual(10, page.TotalCount); Assert.AreEqual("ST-00019", page.Rows[0].Id); Assert.AreEqual("ST-00010", page.Rows[^1].Id);
        var area = await source.QueryAsync(new("产线 1", false, 0, 25), CancellationToken.None);
        Assert.AreEqual(2500, area.TotalCount); Assert.IsTrue(area.Rows.All(row => row.Area == "产线 1"));
    }
    /// <summary>
    /// 在 DataList 场景下核对 <c>all.Rows.Count</c>，期望结果为 <c>10000</c>。
    /// <para>Checks that Catalog Clamps Last Page And Supports Empty And Large Results by comparing <c>all.Rows.Count</c> with <c>10000</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CatalogClampsLastPageAndSupportsEmptyAndLargeResults()
    {
        var source = new DemoDeviceListSource();
        var last = await source.QueryAsync(new("", false, 999, 25), CancellationToken.None);
        Assert.AreEqual(399, last.PageIndex); Assert.AreEqual("ST-09976", last.Rows[0].Id); Assert.AreEqual("ST-10000", last.Rows[^1].Id);
        var empty = await source.QueryAsync(new("NO MATCH", false, 4, 25), CancellationToken.None);
        Assert.AreEqual(0, empty.TotalCount); Assert.AreEqual(0, empty.PageIndex);
        var all = await source.QueryAsync(new("", false, 0, 10000), CancellationToken.None); Assert.AreEqual(10000, all.Rows.Count);
    }
    /// <summary>
    /// 验证 DataListTests 的场景 StableSelectionResolvesNewObjectsAfterRefresh，核对触发条件和可观察结果。
    /// <para>Checks that stable Selection Resolves New Objects After Refresh.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StableSelectionResolvesNewObjectsAfterRefresh()
    {
        var source = new Source { Immediate = Page(0, "A", "B") }; var vm = new DeviceListViewModel(source);
        await vm.LoadAsync(0); vm.SelectedRow = vm.Rows[1]; var original = vm.SelectedRow;
        source.Immediate = Page(0, "A", "B"); await vm.LoadAsync(0);
        Assert.AreEqual("B", vm.SelectedRow!.Id); Assert.AreNotSame(original, vm.SelectedRow); Assert.AreSame(vm.Rows[1], vm.SelectedRow);
        vm.SelectedRow = new("C", "foreign", "Line"); Assert.AreEqual("B", vm.SelectedRow.Id);
    }
    /// <summary>
    /// 验证 DataListTests 的场景 SelectionKeySurvivesHiddenPagesUntilExplicitlyCleared，核对触发条件和可观察结果。
    /// <para>Checks that selection Key Survives Hidden Pages Until Explicitly Cleared.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SelectionKeySurvivesHiddenPagesUntilExplicitlyCleared()
    {
        var source = new Source { Immediate = Page(0, "A", "B") }; var vm = new DeviceListViewModel(source);
        await vm.LoadAsync(0); vm.SelectedRow = vm.Rows[0];
        source.Immediate = Page(1, "C"); await vm.LoadAsync(1); Assert.IsNull(vm.SelectedRow); StringAssert.Contains(vm.SelectionLabel, "A");
        source.Immediate = Page(0, "A", "B"); await vm.LoadAsync(0); Assert.AreEqual("A", vm.SelectedRow!.Id);
        vm.ClearSelectionCommand.Execute(null); await vm.LoadAsync(0); Assert.IsNull(vm.SelectedRow); Assert.AreEqual("未选择设备", vm.SelectionLabel);
    }
    /// <summary>
    /// 验证 DataListTests 的场景 StaleQueryFailureCannotReplaceLatestRows，核对触发条件和可观察结果。
    /// <para>Checks that stale Query Failure Cannot Replace Latest Rows.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StaleQueryFailureCannotReplaceLatestRows()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var old = vm.LoadAsync(1); vm.Filter = "latest"; var latest = vm.LoadAsync(0);
        Assert.IsTrue(source.Requests[0].Token.IsCancellationRequested); Assert.AreEqual("latest", source.Requests[1].Query.Filter);
        source.Requests[1].Result.SetResult(Page(0, "latest")); await latest;
        source.Requests[0].Result.SetException(new IOException("stale")); await old;
        Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual("latest", vm.Rows[0].Id);
    }
    /// <summary>
    /// 在 DataList 场景下核对 <c>source.Requests.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Sort And Size Changes Reset The Requested Page by comparing <c>source.Requests.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SortAndSizeChangesResetTheRequestedPage()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var sort = vm.ChangeSortAsync(true); Assert.AreEqual(0, source.Requests[0].Query.PageIndex); Assert.IsTrue(source.Requests[0].Query.Descending);
        source.Requests[0].Result.SetResult(Page(0, "A")); await sort;
        var size = vm.ChangeSizeAsync(100); Assert.AreEqual(100, source.Requests[1].Query.PageSize); Assert.AreEqual(0, source.Requests[1].Query.PageIndex);
        source.Requests[1].Result.SetResult(Page(0, "A")); await size; Assert.AreEqual(100, vm.PageCount);
        vm.SizeSelection = -1; vm.SortSelection = -1; Assert.AreEqual(2, source.Requests.Count);
    }
    /// <summary>
    /// 在 DataList 场景下核对 <c>vm.State</c>，期望结果为 <c>DevicePageState.Content</c>。
    /// <para>Checks that Failed List Query Retries Its Requested Page by comparing <c>vm.State</c> with <c>DevicePageState.Content</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FailedListQueryRetriesItsRequestedPage()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var failed = vm.LoadAsync(4, true); source.Requests[0].Result.SetException(new IOException("offline")); await failed;
        Assert.AreEqual(DevicePageState.Error, vm.State); Assert.IsTrue(vm.RetryCommand.CanExecute(null));
        var retry = vm.RetryAsync(); Assert.AreEqual(4, source.Requests[1].Query.PageIndex); Assert.IsFalse(source.Requests[1].Query.Fail);
        source.Requests[1].Result.SetResult(Page(4, "recovered")); await retry; Assert.AreEqual(DevicePageState.Content, vm.State);
    }
    /// <summary>
    /// 验证 DataListTests 的场景 LeavingListCancelsAndRejectsStaleDelivery，核对触发条件和可观察结果。
    /// <para>Checks that leaving List Cancels And Rejects Stale Delivery.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LeavingListCancelsAndRejectsStaleDelivery()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var query = vm.LoadAsync(0); vm.Deactivate(null!); Assert.IsTrue(source.Requests[0].Token.IsCancellationRequested);
        source.Requests[0].Result.SetResult(Page(0, "stale")); await query; Assert.AreEqual(0, vm.Rows.Count); Assert.AreEqual(DevicePageState.Canceled, vm.State);
        source.Immediate = Page(0, "fresh"); vm.Activate(null!); Assert.AreEqual("fresh", vm.Rows[0].Id);
    }
}
