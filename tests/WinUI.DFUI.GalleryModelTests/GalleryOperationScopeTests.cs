// ============================================================================
// 文件名称 / File Name   : GalleryOperationScopeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryOperationScope 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryOperationScope.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 GalleryModelTests 的实际输出与场景预期比对。
//                          Compare the observed GalleryModelTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryOperationScope 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryOperationScope.</para>
/// </summary>
[TestClass]
public sealed class GalleryOperationScopeTests
{
    /// <summary>
    /// 检查 GalleryOperationScope 场景结束时 <c>next.CanPublish</c> 为真。
    /// <para>Checks that Repeated Run Is Rejected Until The Current Operation Completes. The final condition <c>next.CanPublish</c> must be true.</para>
    /// </summary>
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

    /// <summary>
    /// 检查 GalleryOperationScope 场景结束时 <c>scope.IsRunning</c> 为假。
    /// <para>Checks that User Cancellation Waits For Unwind Before Allowing Another Run. The final condition <c>scope.IsRunning</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 GalleryOperationScope 场景结束时 <c>current.CanPublish</c> 为真。
    /// <para>Checks that Old Completion Cannot Publish Or Release The Reentered Pages Operation. The final condition <c>current.CanPublish</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 GalleryOperationScope 场景结束时 <c>scope.IsRunning</c> 为假。
    /// <para>Checks that Both Page And Preview Cancellation Prevent Publishing. The final condition <c>scope.IsRunning</c> must be false.</para>
    /// </summary>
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

    /// <summary>
    /// 检查 GalleryOperationScope 场景结束时 <c>current.CanPublish</c> 为真。
    /// <para>Checks that An Already Cancelled Lifetime Does Not Block AFresh Visit. The final condition <c>current.CanPublish</c> must be true.</para>
    /// </summary>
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
