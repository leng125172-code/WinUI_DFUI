using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class TableQueryTests
{
    private sealed class Source : IDeviceListSource
    {
        public sealed record Call(DeviceListQuery Query, CancellationToken Token, TaskCompletionSource<DeviceListPage> Result);
        public List<Call> Calls { get; } = [];
        public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token)
        { var result = new TaskCompletionSource<DeviceListPage>(TaskCreationOptions.RunContinuationsAsynchronously); Calls.Add(new(query, token, result)); return result.Task; }
    }
    [TestMethod]
    public async Task TableCatalogSortsFilteredColumnsWithStableIdTies()
    {
        var source = new DemoDeviceListSource();
        var page = await source.QueryAsync(new("", false, 0, 25, SortKey: "Area"), default);
        Assert.IsTrue(page.Rows.All(row => row.Area == "产线 1")); Assert.AreEqual("ST-00004", page.Rows[0].Id); Assert.AreEqual("ST-00008", page.Rows[1].Id);
        page = await source.QueryAsync(new("产线 2", true, 0, 25, SortKey: "Name"), default);
        Assert.AreEqual(2500, page.TotalCount); Assert.AreEqual("ST-09997", page.Rows[0].Id); Assert.IsTrue(page.Rows.All(row => row.Area == "产线 2"));
    }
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
    [TestMethod]
    public async Task TableLateColumnSortFailureCannotReplaceNewerRows()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source); var old = vm.ChangeColumnSortAsync("Name", true); var latest = vm.ChangeColumnSortAsync("Area", false);
        Assert.IsTrue(source.Calls[0].Token.IsCancellationRequested); source.Calls[1].Result.SetResult(new(0, 1, [new("new", "name", "area")])); await latest;
        source.Calls[0].Result.SetException(new IOException("late")); await old; Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual("new", vm.Rows[0].Id); Assert.AreEqual("Area", vm.SortKey);
    }
    [TestMethod]
    public async Task TableUnsupportedSortKeysAreRejectedBeforeStartingQueries()
    {
        var source = new Source(); var vm = new DeviceListViewModel(source);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => vm.ChangeColumnSortAsync("Unknown", false)); Assert.AreEqual(0, source.Calls.Count); Assert.AreEqual("Id", vm.SortKey);
        var sorted = vm.ChangeColumnSortAsync("Area", true); source.Calls[0].Result.SetResult(new(0, 0, [])); await sorted;
        var listSort = vm.ChangeSortAsync(false); Assert.AreEqual("Id", source.Calls[1].Query.SortKey); source.Calls[1].Result.SetResult(new(0, 0, [])); await listSort;
    }
}
