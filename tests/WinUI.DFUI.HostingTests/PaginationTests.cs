using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class PaginationTests
{
    private sealed class Source : IDevicePageSource
    {
        public sealed record Pending(DevicePageRequest Request, CancellationToken Token, TaskCompletionSource<DevicePage> Result);
        public List<Pending> Requests { get; } = [];
        public DevicePage? Immediate { get; set; }
        public Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken token)
        {
            if (Immediate is { } page) return Task.FromResult(page);
            var result = new TaskCompletionSource<DevicePage>(TaskCreationOptions.RunContinuationsAsynchronously);
            Requests.Add(new(request, token, result)); return result.Task;
        }
    }
    private static DevicePage Page(int index, int total = 23, string id = "ST-01", int rows = 1) => new(index, total, Enumerable.Range(0, rows).Select(i => new DeviceRow(id + i, "Device")).ToArray());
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
    [TestMethod]
    public async Task LatePageFailureCannotReplaceNewerSuccess()
    {
        var source = new Source(); var vm = new PagedDevicesViewModel(source);
        var old = vm.LoadPageAsync(1); var latest = vm.LoadPageAsync(2);
        source.Requests[1].Result.SetResult(Page(2)); await latest;
        source.Requests[0].Result.SetException(new IOException("late error")); await old;
        Assert.AreEqual(DevicePageState.Content, vm.State); Assert.AreEqual(2, vm.PageIndex);
    }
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
    [TestMethod]
    public async Task EmptyAndLargeCountsHaveTruthfulBoundaries()
    {
        var source = new Source { Immediate = new(0, 0, Array.Empty<DeviceRow>()) }; var vm = new PagedDevicesViewModel(source);
        vm.PageSizeSelection = -1; Assert.AreEqual(5, vm.PageSize);
        await vm.LoadPageAsync(0); Assert.AreEqual(0, vm.PageCount); Assert.AreEqual(DevicePageState.Empty, vm.State);
        source.Immediate = Page(0, int.MaxValue); await vm.LoadPageAsync(0);
        Assert.AreEqual(429496730, vm.PageCount); Assert.AreEqual(DevicePageState.Content, vm.State);
    }
    [TestMethod]
    public async Task InvalidProviderPageIsReportedAsFailure()
    {
        var source = new Source { Immediate = Page(8) }; var vm = new PagedDevicesViewModel(source);
        await vm.LoadPageAsync(0); Assert.AreEqual(DevicePageState.Error, vm.State); Assert.AreEqual(0, vm.Rows.Count);
    }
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
