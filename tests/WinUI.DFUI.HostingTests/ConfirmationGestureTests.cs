// ============================================================================
// 文件名称 / File Name   : ConfirmationGestureTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ConfirmationGesture 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ConfirmationGesture.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对操作确认。
//                          Checks operator confirmation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ConfirmationGesture 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ConfirmationGesture.</para>
/// </summary>
[TestClass]
public sealed class ConfirmationGestureTests
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(1);
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.None, 0)</c> 为假。
    /// <para>Checks that Confirmation Starts Idle And Rejects Completion. The final condition <c>g.Complete(ConfirmationInput.None, 0)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationStartsIdleAndRejectsCompletion()
    { var g = new ConfirmationGesture(); Assert.AreEqual(ConfirmationInput.None, g.Input); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.None, 0)); }
    /// <summary>
    /// 在 ConfirmationGesture 场景下核对 <c>g.Input</c>，期望结果为 <c>ConfirmationInput.None</c>。
    /// <para>Checks that Confirmation Duration Has Finite Nonzero Bounds by comparing <c>g.Input</c> with <c>ConfirmationInput.None</c>.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationDurationHasFiniteNonzeroBounds()
    {
        Assert.IsTrue(ConfirmationGesture.ValidDuration(TimeSpan.FromMilliseconds(250))); Assert.IsTrue(ConfirmationGesture.ValidDuration(TimeSpan.FromSeconds(30)));
        foreach (var invalid in new[] { TimeSpan.Zero, TimeSpan.FromTicks(-1), TimeSpan.FromMilliseconds(249), TimeSpan.FromSeconds(30) + TimeSpan.FromTicks(1), TimeSpan.MaxValue })
        { var g = new ConfirmationGesture(); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 1, invalid)); Assert.AreEqual(ConfirmationInput.None, g.Input); }
    }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Begin(ConfirmationInput.PointerHold, -1, Duration)</c> 为假。
    /// <para>Checks that Confirmation Rejects Unknown Input And Invalid Identity. The final condition <c>g.Begin(ConfirmationInput.PointerHold, -1, Duration)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationRejectsUnknownInputAndInvalidIdentity()
    { var g = new ConfirmationGesture(); Assert.IsFalse(g.Begin(ConfirmationInput.None, 1, Duration)); Assert.IsFalse(g.Begin((ConfirmationInput)99, 1, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 0, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.PointerHold, -1, Duration)); }
    /// <summary>
    /// 在 ConfirmationGesture 场景下核对 <c>g.Token</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Confirmation Concurrent Input Cannot Replace The Active Gesture by comparing <c>g.Token</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationConcurrentInputCannotReplaceTheActiveGesture()
    { var g = new ConfirmationGesture(); Assert.IsTrue(g.Begin(ConfirmationInput.PointerHold, 1, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 2, Duration)); Assert.AreEqual(ConfirmationInput.PointerHold, g.Input); Assert.AreEqual(1L, g.Token); }
    /// <summary>
    /// 验证 ConfirmationGestureTests 的场景 ConfirmationHoldCannotFinishOneTickBeforeTheDeadline，核对触发条件和可观察结果。
    /// <para>Checks that confirmation Hold Cannot Finish One Tick Before The Deadline.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationHoldCannotFinishOneTickBeforeTheDeadline()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, Duration - TimeSpan.FromTicks(1)); Assert.IsFalse(g.IsReady); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 1)); Assert.IsTrue(g.Progress < 1); }
    /// <summary>
    /// 在 ConfirmationGesture 场景下核对 <c>g.Progress</c>，期望结果为 <c>0d</c>。
    /// <para>Checks that Confirmation Hold Finishes Exactly At The Deadline by comparing <c>g.Progress</c> with <c>0d</c>.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationHoldFinishesExactlyAtTheDeadline()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, Duration); Assert.IsTrue(g.IsReady); Assert.IsTrue(g.Complete(ConfirmationInput.KeyboardHold, 1)); Assert.AreEqual(0d, g.Progress); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerHold, 1)</c> 为假。
    /// <para>Checks that Confirmation Delayed Timer Clamps And Completes Only Once. The final condition <c>g.Complete(ConfirmationInput.PointerHold, 1)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationDelayedTimerClampsAndCompletesOnlyOnce()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.AdvanceHold(1, TimeSpan.FromSeconds(20)); Assert.AreEqual(1d, g.Progress); Assert.IsTrue(g.Complete(ConfirmationInput.PointerHold, 1)); Assert.IsFalse(g.Complete(ConfirmationInput.PointerHold, 1)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerHold, 1)</c> 为假。
    /// <para>Checks that Confirmation Early Release Cancellation Rejects Late Ticks. The final condition <c>g.Complete(ConfirmationInput.PointerHold, 1)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationEarlyReleaseCancellationRejectsLateTicks()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.AdvanceHold(1, Duration / 2); g.Cancel(); g.AdvanceHold(1, Duration); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.PointerHold, 1)); }
    /// <summary>
    /// 在 ConfirmationGesture 场景下核对 <c>g.Progress</c>，期望结果为 <c>.5</c>。
    /// <para>Checks that Confirmation Hold Time Never Runs Backwards by comparing <c>g.Progress</c> with <c>.5</c>.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationHoldTimeNeverRunsBackwards()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, TimeSpan.FromMilliseconds(-1)); Assert.AreEqual(0d, g.Progress); g.AdvanceHold(1, Duration / 2); g.AdvanceHold(1, Duration / 4); Assert.AreEqual(.5, g.Progress); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.IsReady</c> 为真。
    /// <para>Checks that Confirmation Wrong Token Cannot Advance Or Complete Hold. The final condition <c>g.IsReady</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationWrongTokenCannotAdvanceOrCompleteHold()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 3, Duration); g.AdvanceHold(2, Duration); Assert.AreEqual(0d, g.Progress); g.AdvanceHold(3, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 2)); Assert.IsTrue(g.IsReady); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerHold, 3)</c> 为真。
    /// <para>Checks that Confirmation Wrong Input Cannot Complete Another Sources Gesture. The final condition <c>g.Complete(ConfirmationInput.PointerHold, 3)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationWrongInputCannotCompleteAnotherSourcesGesture()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 3, Duration); g.AdvanceHold(3, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 3)); Assert.IsTrue(g.Complete(ConfirmationInput.PointerHold, 3)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.IsReady</c> 为假。
    /// <para>Checks that Confirmation Slide Never Completes From Elapsed Time. The final condition <c>g.IsReady</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationSlideNeverCompletesFromElapsedTime()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.AdvanceHold(1, Duration * 100); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.IsReady); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.IsReady</c> 为假。
    /// <para>Checks that Confirmation Hold Cannot Advance Through Slide Progress. The final condition <c>g.IsReady</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationHoldCannotAdvanceThroughSlideProgress()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.MoveSlide(1, 1); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.IsReady); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.IsReady</c> 为真。
    /// <para>Checks that Confirmation Slide Clamps Negative And Overshoot Positions. The final condition <c>g.IsReady</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationSlideClampsNegativeAndOvershootPositions()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, -1); Assert.AreEqual(0d, g.Progress); g.MoveSlide(1, .999); Assert.IsFalse(g.IsReady); g.MoveSlide(1, 2); Assert.AreEqual(1d, g.Progress); Assert.IsTrue(g.IsReady); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> 为真。
    /// <para>Checks that Confirmation Retreat Below Slide Threshold Disarms Release. The final condition <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationRetreatBelowSlideThresholdDisarmsRelease()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.MoveSlide(1, .8); Assert.IsFalse(g.IsReady); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); g.MoveSlide(1, 1); Assert.IsTrue(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> 为假。
    /// <para>Checks that Confirmation Non Finite Slide Input Cancels Instead Of Arming. The final condition <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationNonFiniteSlideInputCancelsInsteadOfArming()
    {
        foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.MoveSlide(1, value); Assert.AreEqual(ConfirmationInput.None, g.Input); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> 为假。
    /// <para>Checks that Confirmation Stale Slide Release Cannot Affect The Next Gesture. The final condition <c>g.Complete(ConfirmationInput.PointerSlide, 1)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationStaleSlideReleaseCannotAffectTheNextGesture()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.Cancel(); g.Begin(ConfirmationInput.PointerSlide, 2, Duration); g.MoveSlide(1, 1); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.KeyboardSlide, 1)</c> 为真。
    /// <para>Checks that Confirmation Keyboard Slide Requires Ready And Matching Completion. The final condition <c>g.Complete(ConfirmationInput.KeyboardSlide, 1)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationKeyboardSlideRequiresReadyAndMatchingCompletion()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardSlide, 1, Duration); for (int i = 1; i <= 9; i++) { g.MoveSlide(1, i / 10d); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardSlide, 1)); } g.MoveSlide(1, 1); Assert.IsTrue(g.Complete(ConfirmationInput.KeyboardSlide, 1)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>g.Complete(ConfirmationInput.Assisted, 1)</c> 为真。
    /// <para>Checks that Confirmation Assistive Activation Arms Without Automatically Completing. The final condition <c>g.Complete(ConfirmationInput.Assisted, 1)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationAssistiveActivationArmsWithoutAutomaticallyCompleting()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.Assisted, 1, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.Assisted, 1)); g.AdvanceHold(1, Duration); Assert.IsTrue(g.IsReady); Assert.AreEqual(ConfirmationInput.Assisted, g.Input); Assert.IsTrue(g.Complete(ConfirmationInput.Assisted, 1)); }
    /// <summary>
    /// 检查 ConfirmationGesture 场景结束时 <c>b.Complete(ConfirmationInput.KeyboardSlide, 1)</c> 为真。
    /// <para>Checks that Confirmation Instances And Cancellation Remain Independent. The final condition <c>b.Complete(ConfirmationInput.KeyboardSlide, 1)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ConfirmationInstancesAndCancellationRemainIndependent()
    { var a = new ConfirmationGesture(); var b = new ConfirmationGesture(); a.Begin(ConfirmationInput.KeyboardHold, 1, Duration); b.Begin(ConfirmationInput.KeyboardSlide, 1, Duration); a.AdvanceHold(1, Duration); b.MoveSlide(1, 1); a.Cancel(); a.Cancel(); Assert.IsFalse(a.IsReady); Assert.IsTrue(b.Complete(ConfirmationInput.KeyboardSlide, 1)); }
}
