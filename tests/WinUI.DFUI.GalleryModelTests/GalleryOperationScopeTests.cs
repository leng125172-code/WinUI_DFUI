using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryOperationScopeTests
{
    [TestMethod]
    public void RepeatedRunIsRejectedUntilTheCurrentOperationCompletes()
    {
        var scope = new GalleryOperationScope();
        using var first = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        Assert.IsNotNull(first); Assert.IsTrue(first.CanPublish);
        Assert.IsNull(scope.TryBegin(CancellationToken.None, CancellationToken.None));
        first.Dispose();
        using var next = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        Assert.IsNotNull(next); Assert.IsTrue(next.CanPublish);
    }

    [TestMethod]
    public async Task UserCancellationWaitsForUnwindBeforeAllowingAnotherRun()
    {
        var scope = new GalleryOperationScope();
        using var operation = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        var work = Task.Delay(Timeout.Infinite, operation.Token);
        scope.Cancel(); scope.Cancel();
        await Assert.ThrowsAsync<TaskCanceledException>(async () => await work);
        Assert.IsTrue(scope.IsRunning); Assert.IsFalse(operation.CanPublish);
        Assert.IsNull(scope.TryBegin(CancellationToken.None, CancellationToken.None));
        operation.Dispose(); Assert.IsFalse(scope.IsRunning);
    }

    [TestMethod]
    public async Task OldCompletionCannotPublishOrReleaseTheReenteredPagesOperation()
    {
        var scope = new GalleryOperationScope();
        using var old = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string outcome = "new page";
        async Task FinishOld()
        {
            await release.Task;
            if (old.CanPublish) outcome = "stale result";
            old.Dispose();
        }
        var previous = FinishOld(); scope.Invalidate();
        Assert.IsTrue(old.Token.IsCancellationRequested);
        using var current = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        release.SetResult(); await previous;
        Assert.AreEqual("new page", outcome);
        Assert.IsTrue(scope.IsRunning); Assert.IsTrue(current.CanPublish);
    }

    [TestMethod]
    public void BothPageAndPreviewCancellationPreventPublishing()
    {
        foreach (bool closePage in new[] { false, true })
        {
            var scope = new GalleryOperationScope();
            using var page = new CancellationTokenSource();
            using var preview = new CancellationTokenSource();
            using var operation = scope.TryBegin(page.Token, preview.Token)!;
            if (closePage) page.Cancel(); else preview.Cancel();
            Assert.IsTrue(operation.Token.IsCancellationRequested);
            Assert.IsFalse(operation.CanPublish);
            scope.Invalidate(); scope.Invalidate(); operation.Dispose(); operation.Dispose();
            Assert.IsFalse(scope.IsRunning);
        }
    }

    [TestMethod]
    public void AnAlreadyCancelledLifetimeDoesNotBlockAFreshVisit()
    {
        var scope = new GalleryOperationScope();
        using var ended = new CancellationTokenSource(); ended.Cancel();
        Assert.IsNull(scope.TryBegin(ended.Token, CancellationToken.None));
        Assert.IsNull(scope.TryBegin(CancellationToken.None, ended.Token));
        scope.Cancel(); scope.Invalidate();
        using var current = scope.TryBegin(CancellationToken.None, CancellationToken.None)!;
        Assert.IsNotNull(current); Assert.IsTrue(current.CanPublish);
    }
}
