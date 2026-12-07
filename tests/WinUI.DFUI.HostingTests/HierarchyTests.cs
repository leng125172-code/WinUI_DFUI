using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class HierarchyTests
{
    private sealed class Source : IHierarchySource
    {
        public sealed record ChildrenCall(string Id, CancellationToken Token, TaskCompletionSource<IReadOnlyList<HierarchyItem>> Result);
        public sealed record DetailCall(string Id, CancellationToken Token, TaskCompletionSource<HierarchyDetail> Result);
        public List<ChildrenCall> Children { get; } = [];
        public List<DetailCall> Details { get; } = [];
        public IReadOnlyList<HierarchyItem>? ImmediateChildren { get; set; }
        public HierarchyDetail? ImmediateDetail { get; set; }
        public Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token)
        {
            if (ImmediateChildren is { } result) return Task.FromResult(result);
            var task = new TaskCompletionSource<IReadOnlyList<HierarchyItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
            Children.Add(new(id, token, task)); return task.Task;
        }
        public Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token)
        {
            if (ImmediateDetail is { } result) return Task.FromResult(result);
            var task = new TaskCompletionSource<HierarchyDetail>(TaskCreationOptions.RunContinuationsAsynchronously);
            Details.Add(new(id, token, task)); return task.Task;
        }
    }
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
    [TestMethod]
    public async Task CollapsedOldLoadCannotAppendAfterReexpansion()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var old = vm.ExpandAsync(root); vm.Collapse(root); Assert.IsTrue(source.Children[0].Token.IsCancellationRequested);
        var latest = vm.ExpandAsync(root); source.Children[1].Result.SetResult([new("new", "New", false)]); await latest;
        source.Children[0].Result.SetResult([new("old", "Old", false)]); await old;
        Assert.AreEqual(1, root.Children.Count); Assert.AreEqual("new", root.Children[0].Id); Assert.IsFalse(root.IsLoading);
    }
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
    [TestMethod]
    public async Task EmptyBranchBecomesTerminalAndDoesNotReload()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var load = vm.ExpandAsync(root); source.Children[0].Result.SetResult([]); await load;
        Assert.IsTrue(root.HasLoaded); Assert.IsFalse(root.HasUnrealizedChildren); Assert.AreEqual("没有子项", root.Status);
        await vm.ExpandAsync(root); Assert.AreEqual(1, source.Children.Count);
    }
    [TestMethod]
    public async Task FailedChildrenRemainRetryableWithoutDuplicateRows()
    {
        var source = new Source(); var vm = new HierarchyViewModel(source); var root = vm.Roots[0];
        var failed = vm.ExpandAsync(root); source.Children[0].Result.SetException(new IOException("offline")); await failed;
        Assert.IsFalse(root.HasLoaded); Assert.IsTrue(root.HasUnrealizedChildren); StringAssert.Contains(root.Status, "加载失败");
        var retry = vm.ExpandAsync(root); source.Children[1].Result.SetResult([new("a", "A", false)]); await retry;
        Assert.IsTrue(root.HasLoaded); Assert.AreEqual(1, root.Children.Count);
    }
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
