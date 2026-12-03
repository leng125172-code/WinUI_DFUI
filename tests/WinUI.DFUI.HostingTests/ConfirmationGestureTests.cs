using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ConfirmationGestureTests
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(1);
    [TestMethod]
    public void ConfirmationStartsIdleAndRejectsCompletion()
    { var g = new ConfirmationGesture(); Assert.AreEqual(ConfirmationInput.None, g.Input); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.None, 0)); }
    [TestMethod]
    public void ConfirmationDurationHasFiniteNonzeroBounds()
    {
        Assert.IsTrue(ConfirmationGesture.ValidDuration(TimeSpan.FromMilliseconds(250))); Assert.IsTrue(ConfirmationGesture.ValidDuration(TimeSpan.FromSeconds(30)));
        foreach (var invalid in new[] { TimeSpan.Zero, TimeSpan.FromTicks(-1), TimeSpan.FromMilliseconds(249), TimeSpan.FromSeconds(30) + TimeSpan.FromTicks(1), TimeSpan.MaxValue })
        { var g = new ConfirmationGesture(); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 1, invalid)); Assert.AreEqual(ConfirmationInput.None, g.Input); }
    }
    [TestMethod]
    public void ConfirmationRejectsUnknownInputAndInvalidIdentity()
    { var g = new ConfirmationGesture(); Assert.IsFalse(g.Begin(ConfirmationInput.None, 1, Duration)); Assert.IsFalse(g.Begin((ConfirmationInput)99, 1, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 0, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.PointerHold, -1, Duration)); }
    [TestMethod]
    public void ConfirmationConcurrentInputCannotReplaceTheActiveGesture()
    { var g = new ConfirmationGesture(); Assert.IsTrue(g.Begin(ConfirmationInput.PointerHold, 1, Duration)); Assert.IsFalse(g.Begin(ConfirmationInput.KeyboardHold, 2, Duration)); Assert.AreEqual(ConfirmationInput.PointerHold, g.Input); Assert.AreEqual(1L, g.Token); }
    [TestMethod]
    public void ConfirmationHoldCannotFinishOneTickBeforeTheDeadline()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, Duration - TimeSpan.FromTicks(1)); Assert.IsFalse(g.IsReady); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 1)); Assert.IsTrue(g.Progress < 1); }
    [TestMethod]
    public void ConfirmationHoldFinishesExactlyAtTheDeadline()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, Duration); Assert.IsTrue(g.IsReady); Assert.IsTrue(g.Complete(ConfirmationInput.KeyboardHold, 1)); Assert.AreEqual(0d, g.Progress); }
    [TestMethod]
    public void ConfirmationDelayedTimerClampsAndCompletesOnlyOnce()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.AdvanceHold(1, TimeSpan.FromSeconds(20)); Assert.AreEqual(1d, g.Progress); Assert.IsTrue(g.Complete(ConfirmationInput.PointerHold, 1)); Assert.IsFalse(g.Complete(ConfirmationInput.PointerHold, 1)); }
    [TestMethod]
    public void ConfirmationEarlyReleaseCancellationRejectsLateTicks()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.AdvanceHold(1, Duration / 2); g.Cancel(); g.AdvanceHold(1, Duration); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.PointerHold, 1)); }
    [TestMethod]
    public void ConfirmationHoldTimeNeverRunsBackwards()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 1, Duration); g.AdvanceHold(1, TimeSpan.FromMilliseconds(-1)); Assert.AreEqual(0d, g.Progress); g.AdvanceHold(1, Duration / 2); g.AdvanceHold(1, Duration / 4); Assert.AreEqual(.5, g.Progress); }
    [TestMethod]
    public void ConfirmationWrongTokenCannotAdvanceOrCompleteHold()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardHold, 3, Duration); g.AdvanceHold(2, Duration); Assert.AreEqual(0d, g.Progress); g.AdvanceHold(3, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 2)); Assert.IsTrue(g.IsReady); }
    [TestMethod]
    public void ConfirmationWrongInputCannotCompleteAnotherSourcesGesture()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 3, Duration); g.AdvanceHold(3, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardHold, 3)); Assert.IsTrue(g.Complete(ConfirmationInput.PointerHold, 3)); }
    [TestMethod]
    public void ConfirmationSlideNeverCompletesFromElapsedTime()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.AdvanceHold(1, Duration * 100); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.IsReady); }
    [TestMethod]
    public void ConfirmationHoldCannotAdvanceThroughSlideProgress()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerHold, 1, Duration); g.MoveSlide(1, 1); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.IsReady); }
    [TestMethod]
    public void ConfirmationSlideClampsNegativeAndOvershootPositions()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, -1); Assert.AreEqual(0d, g.Progress); g.MoveSlide(1, .999); Assert.IsFalse(g.IsReady); g.MoveSlide(1, 2); Assert.AreEqual(1d, g.Progress); Assert.IsTrue(g.IsReady); }
    [TestMethod]
    public void ConfirmationRetreatBelowSlideThresholdDisarmsRelease()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.MoveSlide(1, .8); Assert.IsFalse(g.IsReady); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); g.MoveSlide(1, 1); Assert.IsTrue(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    [TestMethod]
    public void ConfirmationNonFiniteSlideInputCancelsInsteadOfArming()
    {
        foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.MoveSlide(1, value); Assert.AreEqual(ConfirmationInput.None, g.Input); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    }
    [TestMethod]
    public void ConfirmationStaleSlideReleaseCannotAffectTheNextGesture()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.PointerSlide, 1, Duration); g.MoveSlide(1, 1); g.Cancel(); g.Begin(ConfirmationInput.PointerSlide, 2, Duration); g.MoveSlide(1, 1); Assert.AreEqual(0d, g.Progress); Assert.IsFalse(g.Complete(ConfirmationInput.PointerSlide, 1)); }
    [TestMethod]
    public void ConfirmationKeyboardSlideRequiresReadyAndMatchingCompletion()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.KeyboardSlide, 1, Duration); for (int i = 1; i <= 9; i++) { g.MoveSlide(1, i / 10d); Assert.IsFalse(g.Complete(ConfirmationInput.KeyboardSlide, 1)); } g.MoveSlide(1, 1); Assert.IsTrue(g.Complete(ConfirmationInput.KeyboardSlide, 1)); }
    [TestMethod]
    public void ConfirmationAssistiveActivationArmsWithoutAutomaticallyCompleting()
    { var g = new ConfirmationGesture(); g.Begin(ConfirmationInput.Assisted, 1, Duration); Assert.IsFalse(g.Complete(ConfirmationInput.Assisted, 1)); g.AdvanceHold(1, Duration); Assert.IsTrue(g.IsReady); Assert.AreEqual(ConfirmationInput.Assisted, g.Input); Assert.IsTrue(g.Complete(ConfirmationInput.Assisted, 1)); }
    [TestMethod]
    public void ConfirmationInstancesAndCancellationRemainIndependent()
    { var a = new ConfirmationGesture(); var b = new ConfirmationGesture(); a.Begin(ConfirmationInput.KeyboardHold, 1, Duration); b.Begin(ConfirmationInput.KeyboardSlide, 1, Duration); a.AdvanceHold(1, Duration); b.MoveSlide(1, 1); a.Cancel(); a.Cancel(); Assert.IsFalse(a.IsReady); Assert.IsTrue(b.Complete(ConfirmationInput.KeyboardSlide, 1)); }
}
