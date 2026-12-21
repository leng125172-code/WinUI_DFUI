// ============================================================================
// 文件名称 / File Name   : ProcessStepTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ProcessStep 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ProcessStep.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对工序步骤与进度。
//                          Checks process steps using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections;
using System.Collections.ObjectModel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ProcessStep 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ProcessStep.</para>
/// </summary>
[TestClass]
public sealed class ProcessStepTests
{
    private static IndustrialProcessStep Step(string id, IndustrialStepState state = IndustrialStepState.Waiting) => new(id, "Station " + id, state, "Read only");
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>s.State</c>，期望结果为 <c>IndustrialStepState.Waiting</c>。
    /// <para>Checks that Step Defaults To Waiting And Preserves Metadata by comparing <c>s.State</c> with <c>IndustrialStepState.Waiting</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepDefaultsToWaitingAndPreservesMetadata()
    { var s = new IndustrialProcessStep(" A ", " Valve "); Assert.AreEqual(" A ", s.Id); Assert.AreEqual(" Valve ", s.Label); Assert.AreEqual("", s.Description); Assert.AreEqual(IndustrialStepState.Waiting, s.State); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Step Rejects Missing Identity by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void StepRejectsMissingIdentity()
    { foreach (string id in new[] { "", " ", "\t" }) Assert.Throws<ArgumentException>(() => Step(id)); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Step Identity Has ABounded Length by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void StepIdentityHasABoundedLength()
    { Assert.AreEqual(128, Step(new string('a', 128)).Id.Length); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step(new string('a', 129))); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Step Requires ABounded Human Label by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void StepRequiresABoundedHumanLabel()
    { Assert.AreEqual(512, new IndustrialProcessStep("A", new string('x', 512)).Label.Length); foreach (string label in new[] { "", " ", new string('x', 513) }) Assert.Throws<ArgumentException>(() => new IndustrialProcessStep("A", label)); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Step Description Is Optional And Bounded by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void StepDescriptionIsOptionalAndBounded()
    { Assert.AreEqual("", new IndustrialProcessStep("A", "Valve", description: null!).Description); Assert.AreEqual(1024, new IndustrialProcessStep("A", "Valve", description: new string('d', 1024)).Description.Length); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndustrialProcessStep("A", "Valve", description: new string('d', 1025))); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Step Rejects Unknown States At Every Entry by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void StepRejectsUnknownStatesAtEveryEntry()
    { foreach (var state in new[] { (IndustrialStepState)(-1), (IndustrialStepState)4, (IndustrialStepState)int.MaxValue }) { Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step("A", state)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Step("A").WithState(state)); } }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>next.Description</c>，期望结果为 <c>original.Description</c>。
    /// <para>Checks that Step State Replacement Does Not Mutate The Original by comparing <c>next.Description</c> with <c>original.Description</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepStateReplacementDoesNotMutateTheOriginal()
    { var original = Step("A"); var next = original.WithState(IndustrialStepState.Running); Assert.AreNotSame(original, next); Assert.AreEqual(IndustrialStepState.Waiting, original.State); Assert.AreEqual(IndustrialStepState.Running, next.State); Assert.AreEqual(original.Id, next.Id); Assert.AreEqual(original.Label, next.Label); Assert.AreEqual(original.Description, next.Description); }
    /// <summary>
    /// 验证 ProcessStepTests 的场景 StepIdenticalStateReusesTheSnapshot，核对触发条件和可观察结果。
    /// <para>Checks that step Identical State Reuses The Snapshot.</para>
    /// </summary>
    [TestMethod]
    public void StepIdenticalStateReusesTheSnapshot()
    { var step = Step("A"); Assert.AreSame(step, step.WithState(IndustrialStepState.Waiting)); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>reset.State</c>，期望结果为 <c>IndustrialStepState.Waiting</c>。
    /// <para>Checks that Step Retry And Reset Are Explicit Application Decisions by comparing <c>reset.State</c> with <c>IndustrialStepState.Waiting</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepRetryAndResetAreExplicitApplicationDecisions()
    { var fault = Step("A", IndustrialStepState.Fault); var retry = fault.WithState(IndustrialStepState.Running); var reset = retry.WithState(IndustrialStepState.Waiting); Assert.AreEqual(IndustrialStepState.Fault, fault.State); Assert.AreEqual(IndustrialStepState.Running, retry.State); Assert.AreEqual(IndustrialStepState.Waiting, reset.State); }
    /// <summary>
    /// 验证 ProcessStepTests 的场景 StepMissingOrEmptySourcesProduceAnEmptySnapshot，核对触发条件和可观察结果。
    /// <para>Checks that step Missing Or Empty Sources Produce An Empty Snapshot.</para>
    /// </summary>
    [TestMethod]
    public void StepMissingOrEmptySourcesProduceAnEmptySnapshot()
    { Assert.AreEqual(0, StepSequence.Capture(null).Length); Assert.AreEqual(0, StepSequence.Capture(Array.Empty<IndustrialProcessStep>()).Length); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>StepSequence.Capture(source)</c>，期望结果为 <c>values</c>。
    /// <para>Checks that Step Arrays Lists And Observable Collections Keep Source Order by comparing <c>StepSequence.Capture(source)</c> with <c>values</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepArraysListsAndObservableCollectionsKeepSourceOrder()
    { var values = new[] { Step("B"), Step("A") }; foreach (object source in new object[] { values, values.ToList(), new ObservableCollection<IndustrialProcessStep>(values) }) CollectionAssert.AreEqual(values, StepSequence.Capture(source)); }
    /// <summary>
    /// 验证 ProcessStepTests 的场景 StepCaptureDoesNotAliasTheMutableCollection，核对触发条件和可观察结果。
    /// <para>Checks that step Capture Does Not Alias The Mutable Collection.</para>
    /// </summary>
    [TestMethod]
    public void StepCaptureDoesNotAliasTheMutableCollection()
    { var list = new List<IndustrialProcessStep> { Step("A") }; var snapshot = StepSequence.Capture(list); list[0] = Step("B"); Assert.AreEqual("A", snapshot[0].Id); Assert.AreEqual("B", list[0].Id); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Step Duplicate Identity Is Rejected Without Conflating Labels by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void StepDuplicateIdentityIsRejectedWithoutConflatingLabels()
    { Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new[] { Step("A"), Step("A") })); Assert.AreEqual(2, StepSequence.Capture(new[] { new IndustrialProcessStep("A", "Valve"), new IndustrialProcessStep("B", "Valve") }).Length); }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Step Null Entries Are Rejected by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void StepNullEntriesAreRejected()
    { Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new IndustrialProcessStep[] { Step("A"), null! })); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>StepSequence.Capture(steps).Length</c>，期望结果为 <c>StepSequence.MaximumCount</c>。
    /// <para>Checks that Step Maximum Finite Sequence Is Supported by comparing <c>StepSequence.Capture(steps).Length</c> with <c>StepSequence.MaximumCount</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepMaximumFiniteSequenceIsSupported()
    { var steps = Enumerable.Range(0, StepSequence.MaximumCount).Select(i => Step(i.ToString())).ToArray(); Assert.AreEqual(StepSequence.MaximumCount, StepSequence.Capture(steps).Length); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>source.Reads</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Step Invalid Counts Are Rejected Before Any Indexer Call by comparing <c>source.Reads</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepInvalidCountsAreRejectedBeforeAnyIndexerCall()
    { foreach (int count in new[] { -1, StepSequence.MaximumCount + 1, int.MaxValue }) { var source = new CountedSource(count); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepSequence.Capture(source)); Assert.AreEqual(0, source.Reads); } }
    /// <summary>
    /// 验证 ProcessStepTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Step Streaming Sources Are Rejected Without Enumeration by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void StepStreamingSourcesAreRejectedWithoutEnumeration()
    { var source = new StreamingSource(); Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(source)); Assert.IsFalse(source.Enumerated); Assert.ThrowsExactly<ArgumentException>(() => StepSequence.Capture(new[] { "A" })); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>steps[4].State</c>，期望结果为 <c>IndustrialStepState.Running</c>。
    /// <para>Checks that Step Summary Preserves Parallel And Out Of Order Business States by comparing <c>steps[4].State</c> with <c>IndustrialStepState.Running</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepSummaryPreservesParallelAndOutOfOrderBusinessStates()
    { var steps = new[] { Step("A", IndustrialStepState.Completed), Step("B", IndustrialStepState.Fault), Step("C", IndustrialStepState.Running), Step("D"), Step("E", IndustrialStepState.Running), Step("F", IndustrialStepState.Fault) }; Assert.AreEqual((1, 2, 1, 2), StepSequence.Count(steps)); Assert.AreEqual(IndustrialStepState.Fault, steps[1].State); Assert.AreEqual(IndustrialStepState.Running, steps[4].State); }
    /// <summary>
    /// 在 ProcessStep 场景下核对 <c>StepSequence.Capture(list).Length</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Step Collection Move Insert Remove And Reset Use Current Ordering by comparing <c>StepSequence.Capture(list).Length</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void StepCollectionMoveInsertRemoveAndResetUseCurrentOrdering()
    { var list = new ObservableCollection<IndustrialProcessStep> { Step("A"), Step("B") }; list.Move(0, 1); list.Insert(1, Step("C")); list.RemoveAt(2); CollectionAssert.AreEqual(new[] { "B", "C" }, StepSequence.Capture(list).Select(s => s.Id).ToArray()); list.Clear(); Assert.AreEqual(0, StepSequence.Capture(list).Length); }
    /// <summary>
    /// 验证 ProcessStepTests 的场景 StepSnapshotsCanBePreparedAwayFromTheUi，核对触发条件和可观察结果。
    /// <para>Checks that step Snapshots Can Be Prepared Away From The Ui.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StepSnapshotsCanBePreparedAwayFromTheUi()
    { var values = await Task.Run(() => Enumerable.Range(0, 20).Select(i => Step(i.ToString(), IndustrialStepState.Running)).ToArray()).ConfigureAwait(false); Assert.AreEqual((0, 20, 0, 0), StepSequence.Count(StepSequence.Capture(values))); }
    /// <summary>
    /// 检查 ProcessStep 场景结束时 <c>StepSequence.UseVertical(true, 2000, 640)</c> 为真。
    /// <para>Checks that Step Compact Layout Honors The Measured Width Boundary. The final condition <c>StepSequence.UseVertical(true, 2000, 640)</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void StepCompactLayoutHonorsTheMeasuredWidthBoundary()
    { Assert.IsTrue(StepSequence.UseVertical(false, Math.BitDecrement(640d), 640)); Assert.IsFalse(StepSequence.UseVertical(false, 640, 640)); Assert.IsFalse(StepSequence.UseVertical(false, 641, 640)); foreach (double width in new[] { 0d, double.NaN, double.PositiveInfinity }) Assert.IsFalse(StepSequence.UseVertical(false, width, 640)); Assert.IsTrue(StepSequence.UseVertical(true, 2000, 640)); }
    /// <summary>
    /// 检查 ProcessStep 场景结束时 <c>StepSequence.UseVertical(false, 320, limit)</c> 为假。
    /// <para>Checks that Step Automatic Layout Can Be Disabled Without Invalid Arithmetic. The final condition <c>StepSequence.UseVertical(false, 320, limit)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void StepAutomaticLayoutCanBeDisabledWithoutInvalidArithmetic()
    { foreach (double limit in new[] { 0d, -1d, double.NaN, double.PositiveInfinity }) Assert.IsFalse(StepSequence.UseVertical(false, 320, limit)); }
    private sealed class CountedSource(int count) : IReadOnlyList<IndustrialProcessStep>
    {
        /// <summary>
        /// 供 CountedSource 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in CountedSource. Read again after concurrent updates.</para>
        /// </summary>
        public int Count => count;
        /// <summary>
        /// 记录 CountedSource 场景中的 Reads，用于核对预期和实际行为。
        /// <para>Captures reads for comparing expected and observed behavior in CountedSource.</para>
        /// </summary>
        public int Reads { get; private set; }
        /// <summary>
        /// 记录 CountedSource 场景中的 IndexerDeclaration，用于核对预期和实际行为。
        /// <para>Captures indexer declaration for comparing expected and observed behavior in CountedSource.</para>
        /// </summary>
        /// <param name="index">当前集合内的位置，使用前需核对范围。 / Position within the current collection bounds.</param>
        /// <exception cref="InvalidOperationException">当前状态无法完成 IndexerDeclaration 所要求的操作。 / The current state prevents completion of indexer declaration.</exception>
        public IndustrialProcessStep this[int index] { get { Reads++; throw new InvalidOperationException(); } }
        /// <summary>
        /// 在 CountedSource 中核对 Get Enumerator 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the get enumerator scenario in CountedSource within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IEnumerator&lt;IndustrialProcessStep&gt; 结果。 / IEnumerator&lt;IndustrialProcessStep&gt; result for the caller of get enumerator.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 GetEnumerator 所要求的操作。 / The current state prevents completion of get enumerator.</exception>
        public IEnumerator<IndustrialProcessStep> GetEnumerator() => throw new NotSupportedException(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
    private sealed class StreamingSource : IEnumerable<IndustrialProcessStep>
    {
    /// <summary>
    /// 供 StreamingSource 在处理 Enumerated 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enumerated in StreamingSource. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Enumerated;
    /// <summary>
    /// 在 StreamingSource 中核对 Get Enumerator 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the get enumerator scenario in StreamingSource within the supplied test conditions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IEnumerator&lt;IndustrialProcessStep&gt; 结果。 / IEnumerator&lt;IndustrialProcessStep&gt; result for the caller of get enumerator.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 GetEnumerator 所要求的操作。 / The current state prevents completion of get enumerator.</exception>
    public IEnumerator<IndustrialProcessStep> GetEnumerator() { Enumerated = true; throw new InvalidOperationException(); } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
}
