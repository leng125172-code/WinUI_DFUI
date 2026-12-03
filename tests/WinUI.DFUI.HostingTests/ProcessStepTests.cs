using System.Collections;
using System.Collections.ObjectModel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ProcessStepTests
{
    private static IndustrialProcessStep Step(string id, IndustrialStepState state = IndustrialStepState.Waiting) => new(id, "Station " + id, state, "Read only");
    [TestMethod]
    public void StepDefaultsToWaitingAndPreservesMetadata()
    { var s = new IndustrialProcessStep(" A ", " Valve "); Assert.AreEqual(" A ", s.Id); Assert.AreEqual(" Valve ", s.Label); Assert.AreEqual("", s.Description); Assert.AreEqual(IndustrialStepState.Waiting, s.State); }
    [TestMethod]
    public void StepRejectsMissingIdentity()
    { foreach (string id in new[] { "", " ", "\t" }) Assert.Throws<ArgumentException>(() => Step(id)); }
    [TestMethod]
    public void StepIdentityHasABoundedLength()
    { Assert.AreEqual(128, Step(new string('a', 128)).Id.Length); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step(new string('a', 129))); }
    [TestMethod]
    public void StepRequiresABoundedHumanLabel()
    { Assert.AreEqual(512, new IndustrialProcessStep("A", new string('x', 512)).Label.Length); foreach (string label in new[] { "", " ", new string('x', 513) }) Assert.Throws<ArgumentException>(() => new IndustrialProcessStep("A", label)); }
    [TestMethod]
    public void StepDescriptionIsOptionalAndBounded()
    { Assert.AreEqual("", new IndustrialProcessStep("A", "Valve", description: null!).Description); Assert.AreEqual(1024, new IndustrialProcessStep("A", "Valve", description: new string('d', 1024)).Description.Length); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndustrialProcessStep("A", "Valve", description: new string('d', 1025))); }
    [TestMethod]
    public void StepRejectsUnknownStatesAtEveryEntry()
    { foreach (var state in new[] { (IndustrialStepState)(-1), (IndustrialStepState)4, (IndustrialStepState)int.MaxValue }) { Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step("A", state)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step("A").WithState(state)); } }
    [TestMethod]
    public void StepStateReplacementDoesNotMutateTheOriginal()
    { var original = Step("A"); var next = original.WithState(IndustrialStepState.Running); Assert.AreNotSame(original, next); Assert.AreEqual(IndustrialStepState.Waiting, original.State); Assert.AreEqual(IndustrialStepState.Running, next.State); Assert.AreEqual(original.Id, next.Id); Assert.AreEqual(original.Label, next.Label); Assert.AreEqual(original.Description, next.Description); }
    [TestMethod]
    public void StepIdenticalStateReusesTheSnapshot()
    { var step = Step("A"); Assert.AreSame(step, step.WithState(IndustrialStepState.Waiting)); }
    [TestMethod]
    public void StepRetryAndResetAreExplicitApplicationDecisions()
    { var fault = Step("A", IndustrialStepState.Fault); var retry = fault.WithState(IndustrialStepState.Running); var reset = retry.WithState(IndustrialStepState.Waiting); Assert.AreEqual(IndustrialStepState.Fault, fault.State); Assert.AreEqual(IndustrialStepState.Running, retry.State); Assert.AreEqual(IndustrialStepState.Waiting, reset.State); }
    [TestMethod]
    public void StepMissingOrEmptySourcesProduceAnEmptySnapshot()
    { Assert.AreEqual(0, StepSequence.Capture(null).Length); Assert.AreEqual(0, StepSequence.Capture(Array.Empty<IndustrialProcessStep>()).Length); }
    [TestMethod]
    public void StepArraysListsAndObservableCollectionsKeepSourceOrder()
    { var values = new[] { Step("B"), Step("A") }; foreach (object source in new object[] { values, values.ToList(), new ObservableCollection<IndustrialProcessStep>(values) }) CollectionAssert.AreEqual(values, StepSequence.Capture(source)); }
    [TestMethod]
    public void StepCaptureDoesNotAliasTheMutableCollection()
    { var list = new List<IndustrialProcessStep> { Step("A") }; var snapshot = StepSequence.Capture(list); list[0] = Step("B"); Assert.AreEqual("A", snapshot[0].Id); Assert.AreEqual("B", list[0].Id); }
    [TestMethod]
    public void StepDuplicateIdentityIsRejectedWithoutConflatingLabels()
    { Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new[] { Step("A"), Step("A") })); Assert.AreEqual(2, StepSequence.Capture(new[] { new IndustrialProcessStep("A", "Valve"), new IndustrialProcessStep("B", "Valve") }).Length); }
    [TestMethod]
    public void StepNullEntriesAreRejected()
    { Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new IndustrialProcessStep[] { Step("A"), null! })); }
    [TestMethod]
    public void StepMaximumFiniteSequenceIsSupported()
    { var steps = Enumerable.Range(0, StepSequence.MaximumCount).Select(i => Step(i.ToString())).ToArray(); Assert.AreEqual(StepSequence.MaximumCount, StepSequence.Capture(steps).Length); }
    [TestMethod]
    public void StepInvalidCountsAreRejectedBeforeAnyIndexerCall()
    { foreach (int count in new[] { -1, StepSequence.MaximumCount + 1, int.MaxValue }) { var source = new CountedSource(count); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepSequence.Capture(source)); Assert.AreEqual(0, source.Reads); } }
    [TestMethod]
    public void StepStreamingSourcesAreRejectedWithoutEnumeration()
    { var source = new StreamingSource(); Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(source)); Assert.IsFalse(source.Enumerated); Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new[] { "A" })); }
    [TestMethod]
    public void StepSummaryPreservesParallelAndOutOfOrderBusinessStates()
    { var steps = new[] { Step("A", IndustrialStepState.Completed), Step("B", IndustrialStepState.Fault), Step("C", IndustrialStepState.Running), Step("D"), Step("E", IndustrialStepState.Running), Step("F", IndustrialStepState.Fault) }; Assert.AreEqual((1, 2, 1, 2), StepSequence.Count(steps)); Assert.AreEqual(IndustrialStepState.Fault, steps[1].State); Assert.AreEqual(IndustrialStepState.Running, steps[4].State); }
    [TestMethod]
    public void StepCollectionMoveInsertRemoveAndResetUseCurrentOrdering()
    { var list = new ObservableCollection<IndustrialProcessStep> { Step("A"), Step("B") }; list.Move(0, 1); list.Insert(1, Step("C")); list.RemoveAt(2); CollectionAssert.AreEqual(new[] { "B", "C" }, StepSequence.Capture(list).Select(s => s.Id).ToArray()); list.Clear(); Assert.AreEqual(0, StepSequence.Capture(list).Length); }
    [TestMethod]
    public async Task StepSnapshotsCanBePreparedAwayFromTheUi()
    { var values = await Task.Run(() => Enumerable.Range(0, 20).Select(i => Step(i.ToString(), IndustrialStepState.Running)).ToArray()).ConfigureAwait(false); Assert.AreEqual((0, 20, 0, 0), StepSequence.Count(StepSequence.Capture(values))); }
    [TestMethod]
    public void StepCompactLayoutHonorsTheMeasuredWidthBoundary()
    { Assert.IsTrue(StepSequence.UseVertical(false, Math.BitDecrement(640d), 640)); Assert.IsFalse(StepSequence.UseVertical(false, 640, 640)); Assert.IsFalse(StepSequence.UseVertical(false, 641, 640)); foreach (double width in new[] { 0d, double.NaN, double.PositiveInfinity }) Assert.IsFalse(StepSequence.UseVertical(false, width, 640)); Assert.IsTrue(StepSequence.UseVertical(true, 2000, 640)); }
    [TestMethod]
    public void StepAutomaticLayoutCanBeDisabledWithoutInvalidArithmetic()
    { foreach (double limit in new[] { 0d, -1d, double.NaN, double.PositiveInfinity }) Assert.IsFalse(StepSequence.UseVertical(false, 320, limit)); }
    private sealed class CountedSource(int count) : IReadOnlyList<IndustrialProcessStep>
    {
        public int Count => count; public int Reads { get; private set; }
        public IndustrialProcessStep this[int index] { get { Reads++; throw new InvalidOperationException(); } }
        public IEnumerator<IndustrialProcessStep> GetEnumerator() => throw new NotSupportedException(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
    private sealed class StreamingSource : IEnumerable<IndustrialProcessStep>
    { public bool Enumerated; public IEnumerator<IndustrialProcessStep> GetEnumerator() { Enumerated = true; throw new InvalidOperationException(); } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
}
