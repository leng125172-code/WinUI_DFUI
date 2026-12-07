using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;

namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class DataListTests
{
    private sealed class Source : IDeviceListSource
    {
        public sealed record Pending(DeviceListQuery Query, CancellationToken Token, TaskCompletionSource<DeviceListPage> Result);
        public List<Pending> Requests { get; } = [];
        public DeviceListPage? Immediate { get; set; }
        public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token)
        {
            if (Immediate is { } page) return Task.FromResult(page);
            var result = new TaskCompletionSource<DeviceListPage>(TaskCreationOptions.RunContinuationsAsynchronously);
            Requests.Add(new(query, token, result)); return result.Task;
        }
    }
    private static DeviceListPage Page(int index, params string[] ids) => new(index, 10000, ids.Select(id => new DeviceListRow(id, "Device", "Line A")).ToArray());
    [TestMethod]
    public async Task CatalogFiltersBeforeSortingAndPaging()
    {
        var source = new DemoDeviceListSource();
        var page = await source.QueryAsync(new("st-0001", true, 0, 25), CancellationToken.None);
        Assert.AreEqual(10, page.TotalCount); Assert.AreEqual("ST-00019", page.Rows[0].Id); Assert.AreEqual("ST-00010", page.Rows[^1].Id);
        var area = await source.QueryAsync(new("产线 1", false, 0, 25), CancellationToken.None);
        Assert.AreEqual(2500, area.TotalCount); Assert.IsTrue(area.Rows.All(row => row.Area == "产线 1"));
    }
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
    [TestMethod]
    public async Task StableSelectionResolvesNewObjectsAfterRefresh()
    {
        var source = new Source { Immediate = Page(0, "A", "B") }; var vm = new DeviceListViewModel(source);
        await vm.LoadAsync(0); vm.SelectedRow = vm.Rows[1]; var original = vm.SelectedRow;
        source.Immediate = Page(0, "A", "B"); await vm.LoadAsync(0);
        Assert.AreEqual("B", vm.SelectedRow!.Id); Assert.AreNotSame(original, vm.SelectedRow); Assert.AreSame(vm.Rows[1], vm.SelectedRow);
        vm.SelectedRow = new("C", "foreign", "Line"); Assert.AreEqual("B", vm.SelectedRow.Id);
    }
    [TestMethod]
    public async Task SelectionKeySurvivesHiddenPagesUntilExplicitlyCleared()
    {
        var source = new Source { Immediate = Page(0, "A", "B") }; var vm = new DeviceListViewModel(source);
        await vm.LoadAsync(0); vm.SelectedRow = vm.Rows[0];
        source.Immediate = Page(1, "C"); await vm.LoadAsync(1); Assert.IsNull(vm.SelectedRow); StringAssert.Contains(vm.SelectionLabel, "A");
        source.Immediate = Page(0, "A", "B"); await vm.LoadAsync(0); Assert.AreEqual("A", vm.SelectedRow!.Id);
        vm.ClearSelectionCommand.Execute(null); await vm.LoadAsync(0); Assert.IsNull(vm.SelectedRow); Assert.AreEqual("未选择设备", vm.SelectionLabel);
    }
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
    [TestMethod]
    public async Task FailedListQueryRetriesItsRequestedPage()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var failed = vm.LoadAsync(4, true); source.Requests[0].Result.SetException(new IOException("offline")); await failed;
        Assert.AreEqual(DevicePageState.Error, vm.State); Assert.IsTrue(vm.RetryCommand.CanExecute(null));
        var retry = vm.RetryAsync(); Assert.AreEqual(4, source.Requests[1].Query.PageIndex); Assert.IsFalse(source.Requests[1].Query.Fail);
        source.Requests[1].Result.SetResult(Page(4, "recovered")); await retry; Assert.AreEqual(DevicePageState.Content, vm.State);
    }
    [TestMethod]
    public async Task LeavingListCancelsAndRejectsStaleDelivery()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        var query = vm.LoadAsync(0); vm.Deactivate(null!); Assert.IsTrue(source.Requests[0].Token.IsCancellationRequested);
        source.Requests[0].Result.SetResult(Page(0, "stale")); await query; Assert.AreEqual(0, vm.Rows.Count); Assert.AreEqual(DevicePageState.Canceled, vm.State);
        source.Immediate = Page(0, "fresh"); vm.Activate(null!); Assert.AreEqual("fresh", vm.Rows[0].Id);
    }
}
