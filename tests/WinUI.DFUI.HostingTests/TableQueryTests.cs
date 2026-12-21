// ============================================================================
// 文件名称 / File Name   : TableQueryTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 TableQuery 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for TableQuery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对表格列与行数据。
//                          Checks table columns and rows using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 TableQuery 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for TableQuery.</para>
/// </summary>
[TestClass]
public sealed class TableQueryTests
{
    private sealed class Source : IDeviceListSource
    {
        /// <summary>
        /// 将 TableQueryTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related TableQueryTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Query">本次调用的 Query 输入，按 DeviceListQuery 约定处理。 / DeviceListQuery input for query in this operation.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;DeviceListPage&gt; 约定处理。 / TaskCompletionSource&lt;DeviceListPage&gt; input for result in this operation.</param>
        public sealed record Call(DeviceListQuery Query, CancellationToken Token, TaskCompletionSource<DeviceListPage> Result);
        /// <summary>
        /// 记录 Source 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in Source.</para>
        /// </summary>
        public List<Call> Calls { get; } = [];
        /// <summary>
        /// 在 Source 中核对 Query 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the query scenario in Source within the supplied test conditions.</para>
        /// </summary>
        /// <param name="query">传给 QueryAsync 的 DeviceListQuery 输入。 / DeviceListQuery input to QueryAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 QueryAsync 的处理结果。 / Await for the result of query.</returns>
        public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token)
        { var result = new TaskCompletionSource<DeviceListPage>(TaskCreationOptions.RunContinuationsAsynchronously); Calls.Add(new(query, token, result)); return result.Task; }
    }
    /// <summary>
    /// 验证 TableQueryTests 的场景 TableCatalogSortsFilteredColumnsWithStableIdTies，核对触发条件和可观察结果。
    /// <para>Checks that table Catalog Sorts Filtered Columns With Stable Id Ties.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TableCatalogSortsFilteredColumnsWithStableIdTies()
    {
        var source = new DemoDeviceListSource();
        var page = await source.QueryAsync(new("", false, 0, 25, SortKey: "Area"), default);
        Assert.IsTrue(page.Rows.All(row => row.Area == "产线 1")); Assert.AreEqual("ST-00004", page.Rows[0].Id); Assert.AreEqual("ST-00008", page.Rows[1].Id);
        page = await source.QueryAsync(new("产线 2", true, 0, 25, SortKey: "Name"), default);
        Assert.AreEqual(2500, page.TotalCount); Assert.AreEqual("ST-09997", page.Rows[0].Id); Assert.IsTrue(page.Rows.All(row => row.Area == "产线 2"));
    }
    /// <summary>
    /// 检查 TableQuery 场景结束时 <c>vm.SortDescending</c> 为真。
    /// <para>Checks that Table Column Sort Resets Page And Retry Retains Requested Key. The final condition <c>vm.SortDescending</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TableColumnSortResetsPageAndRetryRetainsRequestedKey()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var first = vm.LoadAsync(3); source.Calls[0].Result.SetResult(new(3, 100, [new("id", "name", "area")])); await first;
        var sorted = vm.ChangeColumnSortAsync("Area", true); Assert.AreEqual(0, source.Calls[1].Query.PageIndex); Assert.AreEqual("Area", source.Calls[1].Query.SortKey);
        source.Calls[1].Result.SetException(new IOException("offline")); await sorted; Assert.AreEqual(DevicePageState.Error, vm.State);
        var retry = vm.RetryAsync(); Assert.AreEqual("Area", source.Calls[2].Query.SortKey); Assert.IsTrue(source.Calls[2].Query.Descending);
        source.Calls[2].Result.SetResult(new(0, 100, [new("latest", "name", "area")])); await retry; Assert.AreEqual("Area", vm.SortKey); Assert.IsTrue(vm.SortDescending);
    }
    /// <summary>
    /// 验证 TableQueryTests 的场景 TableLateColumnSortFailureCannotReplaceNewerRows，核对触发条件和可观察结果。
    /// <para>Checks that table Late Column Sort Failure Cannot Replace Newer Rows.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TableLateColumnSortFailureCannotReplaceNewerRows()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source); var old = vm.ChangeColumnSortAsync("Name", true); var latest = vm.ChangeColumnSortAsync("Area", false);
        Assert.IsTrue(source.Calls[0].Token.IsCancellationRequested); source.Calls[1].Result.SetResult(new(0, 1, [new("new", "name", "area")])); await latest;
        source.Calls[0].Result.SetException(new IOException("late")); await old; Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual("new", vm.Rows[0].Id); Assert.AreEqual("Area", vm.SortKey);
    }
    /// <summary>
    /// 验证 TableQueryTests 的场景 TableUnsupportedSortKeysAreRejectedBeforeStartingQueries，核对触发条件和可观察结果。
    /// <para>Checks that table Unsupported Sort Keys Are Rejected Before Starting Queries.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TableUnsupportedSortKeysAreRejectedBeforeStartingQueries()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vm.ChangeColumnSortAsync("Unknown", false)); Assert.AreEqual(0, source.Calls.Count); Assert.AreEqual("Id", vm.SortKey);
        var sorted = vm.ChangeColumnSortAsync("Area", true); source.Calls[0].Result.SetResult(new(0, 0, [])); await sorted;
        var listSort = vm.ChangeSortAsync(false); Assert.AreEqual("Id", source.Calls[1].Query.SortKey); source.Calls[1].Result.SetResult(new(0, 0, [])); await listSort;
    }
}
