// ============================================================================
// 文件名称 / File Name   : WorkspaceTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Workspace 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Workspace.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对工作区与选项卡布局。
//                          Checks workspace and tab layout using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Gallery.Samples.Legacy;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 Workspace 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Workspace.</para>
/// </summary>
[TestClass]
public sealed class WorkspaceTests
{
    private static IndustrialWorkspaceDocument Doc(string id, bool canClose = true) => new(id, "Document " + id, new object(), canClose);
    private static IndustrialWorkspaceModel Model()
    { var m = new IndustrialWorkspaceModel(); m.Open(Doc("A")); m.Open(Doc("B")); m.Open(Doc("C"), IndustrialWorkspacePane.Secondary); return m; }
    private static string[] Ids(IndustrialWorkspaceModel m, IndustrialWorkspacePane pane = IndustrialWorkspacePane.Primary) => m.Documents.Where(t => t.Pane == pane).Select(t => t.Document.Id).ToArray();
    private static IndustrialWorkspacePlacement Placement(string id, IndustrialWorkspacePane pane = IndustrialWorkspacePane.Primary, bool pinned = false) => new() { Id = id, Pane = pane, IsPinned = pinned };

    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceDocumentValidatesStableIdAndBoundedTitle，核对触发条件和可观察结果。
    /// <para>Checks that workspace Document Validates Stable Id And Bounded Title.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceDocumentValidatesStableIdAndBoundedTitle()
    {
        foreach (string id in new[] { "", " ", " A", "A ", "A\nB", new string('a', 129) }) Assert.Throws<ArgumentException>(() => Doc(id));
        Assert.AreEqual(128, Doc(new string('a', 128)).Id.Length);
        foreach (string title in new[] { "", " ", new string('x', 513) }) Assert.Throws<ArgumentException>(() => new IndustrialWorkspaceDocument("A", title));
        Assert.AreEqual(512, new IndustrialWorkspaceDocument("A", new string('x', 512)).Title.Length);
    }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.Revision</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Workspace Starts Empty And Single Pane by comparing <c>m.Revision</c> with <c>0L</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceStartsEmptyAndSinglePane()
    { var m = new IndustrialWorkspaceModel(); Assert.AreEqual(0, m.Documents.Count); Assert.IsFalse(m.IsSplit); Assert.IsNull(m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(0L, m.Revision); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.ActivePane</c>，期望结果为 <c>IndustrialWorkspacePane.Secondary</c>。
    /// <para>Checks that Workspace Opening Selects And Secondary Opening Splits by comparing <c>m.ActivePane</c> with <c>IndustrialWorkspacePane.Secondary</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceOpeningSelectsAndSecondaryOpeningSplits()
    { var m = Model(); CollectionAssert.AreEqual(new[] { "A", "B" }, Ids(m)); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); Assert.IsTrue(m.IsSplit); Assert.AreEqual(IndustrialWorkspacePane.Secondary, m.ActivePane); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.ActivePane</c>，期望结果为 <c>IndustrialWorkspacePane.Primary</c>。
    /// <para>Checks that Workspace Duplicate Open Activates Original Without Replacing View by comparing <c>m.ActivePane</c> with <c>IndustrialWorkspacePane.Primary</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceDuplicateOpenActivatesOriginalWithoutReplacingView()
    { var m = Model(); var original = m.Documents[0].Document; Assert.IsFalse(m.Open(Doc("A"), IndustrialWorkspacePane.Secondary)); Assert.AreEqual(3, m.Documents.Count); Assert.AreSame(original, m.Documents[0].Document); Assert.AreEqual("A", m.PrimarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceIdsAreOrdinalAndIndependentOfTitles，核对触发条件和可观察结果。
    /// <para>Checks that workspace Ids Are Ordinal And Independent Of Titles.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceIdsAreOrdinalAndIndependentOfTitles()
    { var m = new IndustrialWorkspaceModel(); m.Open(new("A", "Same")); m.Open(new("a", "Same")); Assert.AreEqual(2, m.Documents.Count); Assert.IsTrue(m.Select("A")); Assert.AreEqual("A", m.PrimarySelectedId); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.Documents.Count</c>，期望结果为 <c>128</c>。
    /// <para>Checks that Workspace Has AFinite Document Limit by comparing <c>m.Documents.Count</c> with <c>128</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceHasAFiniteDocumentLimit()
    { var m = new IndustrialWorkspaceModel(); for (int i = 0; i < IndustrialWorkspaceModel.MaximumDocumentCount; i++) m.Open(Doc(i.ToString())); Assert.ThrowsExactly<InvalidOperationException>(() => m.Open(Doc("extra"))); Assert.IsFalse(m.Open(Doc("0"))); Assert.AreEqual(128, m.Documents.Count); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspacePinningDoesNotReorderAndAllClosePathsShareProtection，核对触发条件和可观察结果。
    /// <para>Checks that workspace Pinning Does Not Reorder And All Close Paths Share Protection.</para>
    /// </summary>
    [TestMethod]
    public void WorkspacePinningDoesNotReorderAndAllClosePathsShareProtection()
    { var m = Model(); m.SetPinned("A", true); CollectionAssert.AreEqual(new[] { "A", "B" }, Ids(m)); Assert.IsFalse(m.Documents[0].CanClose); Assert.IsFalse(m.Close("A")); m.SetPinned("A", false); Assert.IsTrue(m.Documents[0].CanClose); Assert.IsTrue(m.Close("A")); }
    /// <summary>
    /// 检查 Workspace 场景结束时 <c>m.Documents[0].CanClose</c> 为假。
    /// <para>Checks that Workspace Permanent Protection Survives Unpin And Move. The final condition <c>m.Documents[0].CanClose</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void WorkspacePermanentProtectionSurvivesUnpinAndMove()
    { var m = new IndustrialWorkspaceModel(); m.Open(Doc("A", false)); m.SetPinned("A", true); m.SetPinned("A", false); m.Move("A", IndustrialWorkspacePane.Secondary); Assert.IsFalse(m.Close("A")); Assert.IsFalse(m.Documents[0].CanClose); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceClosingSelectedDocumentChoosesNextThenPrevious，核对触发条件和可观察结果。
    /// <para>Checks that workspace Closing Selected Document Chooses Next Then Previous.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceClosingSelectedDocumentChoosesNextThenPrevious()
    { var m = Model(); m.Open(Doc("D")); m.Select("B"); m.Close("B"); Assert.AreEqual("D", m.PrimarySelectedId); m.Close("D"); Assert.AreEqual("A", m.PrimarySelectedId); m.Close("A"); Assert.IsNull(m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.ActivePane</c>，期望结果为 <c>IndustrialWorkspacePane.Secondary</c>。
    /// <para>Checks that Workspace Closing Unselected Document Preserves Selections by comparing <c>m.ActivePane</c> with <c>IndustrialWorkspacePane.Secondary</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceClosingUnselectedDocumentPreservesSelections()
    { var m = Model(); m.Close("A"); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("C", m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Secondary, m.ActivePane); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.Revision</c>，期望结果为 <c>revision</c>。
    /// <para>Checks that Workspace Missing Document Operations Are No Ops by comparing <c>m.Revision</c> with <c>revision</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceMissingDocumentOperationsAreNoOps()
    { var m = Model(); long revision = m.Revision; Assert.IsFalse(m.Close("missing")); Assert.IsFalse(m.SetPinned("missing", true)); Assert.IsFalse(m.Select("missing")); Assert.IsFalse(m.Move("missing", IndustrialWorkspacePane.Secondary)); Assert.AreEqual(revision, m.Revision); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceSelectedMoveIsOneTransactionAndKeepsRuntimeContent，核对触发条件和可观察结果。
    /// <para>Checks that workspace Selected Move Is One Transaction And Keeps Runtime Content.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceSelectedMoveIsOneTransactionAndKeepsRuntimeContent()
    { var m = Model(); object? view = m.Documents[1].Document.Content; int changes = 0; m.Changed += (_, _) => changes++; m.Move("B", IndustrialWorkspacePane.Secondary, 0); Assert.AreEqual(1, changes); Assert.AreEqual("A", m.PrimarySelectedId); Assert.AreEqual("B", m.SecondarySelectedId); CollectionAssert.AreEqual(new[] { "B", "C" }, Ids(m, IndustrialWorkspacePane.Secondary)); Assert.AreSame(view, m.Documents.Single(t => t.Document.Id == "B").Document.Content); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceUnselectedMovePreservesSourceSelection，核对触发条件和可观察结果。
    /// <para>Checks that workspace Unselected Move Preserves Source Selection.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceUnselectedMovePreservesSourceSelection()
    { var m = Model(); m.Move("A", IndustrialWorkspacePane.Secondary); Assert.AreEqual("B", m.PrimarySelectedId); Assert.AreEqual("A", m.SecondarySelectedId); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceMovingTheLastDocumentLeavesAnExplicitEmptyPane，核对触发条件和可观察结果。
    /// <para>Checks that workspace Moving The Last Document Leaves An Explicit Empty Pane.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceMovingTheLastDocumentLeavesAnExplicitEmptyPane()
    { var m = Model(); m.Move("C", IndustrialWorkspacePane.Primary); Assert.IsNull(m.SecondarySelectedId); Assert.IsTrue(m.IsSplit); CollectionAssert.AreEqual(new[] { "A", "B", "C" }, Ids(m)); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceReorderUsesFinalPaneIndexAndPreservesPin，核对触发条件和可观察结果。
    /// <para>Checks that workspace Reorder Uses Final Pane Index And Preserves Pin.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceReorderUsesFinalPaneIndexAndPreservesPin()
    { var m = Model(); m.SetPinned("A", true); m.Move("A", IndustrialWorkspacePane.Primary, 1); CollectionAssert.AreEqual(new[] { "B", "A" }, Ids(m)); Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); Assert.AreEqual("A", m.PrimarySelectedId); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Workspace Invalid Move Is Atomic by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceInvalidMoveIsAtomic()
    { var m = Model(); string before = JsonSerializer.Serialize(m.CaptureLayout()); foreach (int i in new[] { -2, 2, int.MaxValue }) Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Move("A", IndustrialWorkspacePane.Secondary, i)); Assert.AreEqual(before, JsonSerializer.Serialize(m.CaptureLayout())); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Move("A", (IndustrialWorkspacePane)9)); Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => m.Open(Doc("D"), (IndustrialWorkspacePane)9)); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>changes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Workspace Repeated Pin Selection And Move Do Not Raise Duplicate Events by comparing <c>changes</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceRepeatedPinSelectionAndMoveDoNotRaiseDuplicateEvents()
    { var m = Model(); int changes = 0; m.Changed += (_, _) => changes++; m.Select("C"); m.SetPinned("A", false); m.Move("C", IndustrialWorkspacePane.Secondary, 0); m.SetSplit(true); Assert.AreEqual(0, changes); }
    /// <summary>
    /// 检查 Workspace 场景结束时 <c>m.IsSplit</c> 为假。
    /// <para>Checks that Workspace Merge Preserves Order Pin And Active Secondary Document. The final condition <c>m.IsSplit</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceMergePreservesOrderPinAndActiveSecondaryDocument()
    { var m = Model(); m.SetPinned("C", true); m.SetSplit(false); CollectionAssert.AreEqual(new[] { "A", "B", "C" }, Ids(m)); Assert.AreEqual("C", m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); Assert.IsTrue(m.Documents[2].IsPinned); Assert.IsFalse(m.IsSplit); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceMergePreservesActivePrimarySelection，核对触发条件和可观察结果。
    /// <para>Checks that workspace Merge Preserves Active Primary Selection.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceMergePreservesActivePrimarySelection()
    { var m = Model(); m.Select("A"); m.SetSplit(false); Assert.AreEqual("A", m.PrimarySelectedId); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Workspace Snapshot And Document Views Do Not Alias Subsequent Changes by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceSnapshotAndDocumentViewsDoNotAliasSubsequentChanges()
    { var m = Model(); var tabs = m.Documents; var layout = m.CaptureLayout(); m.Move("A", IndustrialWorkspacePane.Secondary); m.Close("B"); Assert.AreEqual(3, tabs.Count); Assert.AreEqual(IndustrialWorkspacePane.Primary, tabs[0].Pane); Assert.AreEqual(3, layout.Documents.Count); Assert.AreEqual(IndustrialWorkspacePane.Primary, layout.Documents[0].Pane); Assert.ThrowsExactly<NotSupportedException>(() => ((IList<IndustrialWorkspaceTab>)tabs).Clear()); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceLayoutSerializesOnlyStablePresentationData，核对触发条件和可观察结果。
    /// <para>Checks that workspace Layout Serializes Only Stable Presentation Data.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceLayoutSerializesOnlyStablePresentationData()
    { var m = new IndustrialWorkspaceModel(); m.Open(new("A", "SECRET_TITLE", new { Password = "SECRET_CONTENT" })); string json = JsonSerializer.Serialize(m.CaptureLayout()); Assert.IsFalse(json.Contains("SECRET", StringComparison.Ordinal)); Assert.IsFalse(json.Contains("Content", StringComparison.Ordinal)); Assert.IsFalse(json.Contains("Title", StringComparison.Ordinal)); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceRestoresPaneOrderPinsSelectionsAndRuntimeDocuments，核对触发条件和可观察结果。
    /// <para>Checks that workspace Restores Pane Order Pins Selections And Runtime Documents.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceRestoresPaneOrderPinsSelectionsAndRuntimeDocuments()
    { var original = Model(); original.SetPinned("C", true); original.Move("A", IndustrialWorkspacePane.Secondary, 0); original.Select("C"); var m = new IndustrialWorkspaceModel(); var docs = original.Documents.Select(t => t.Document).ToArray(); Assert.IsTrue(m.TryRestoreLayout(JsonSerializer.Deserialize<IndustrialWorkspaceLayout>(JsonSerializer.Serialize(original.CaptureLayout()))!, docs)); Assert.AreEqual(JsonSerializer.Serialize(original.CaptureLayout()), JsonSerializer.Serialize(m.CaptureLayout())); Assert.AreSame(docs[0], m.Documents[0].Document); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceRestoreSkipsMissingDocumentsWithoutOpeningUnlistedOnes，核对触发条件和可观察结果。
    /// <para>Checks that workspace Restore Skips Missing Documents Without Opening Unlisted Ones.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceRestoreSkipsMissingDocumentsWithoutOpeningUnlistedOnes()
    { var m = new IndustrialWorkspaceModel(); Assert.IsTrue(m.TryRestoreLayout(new() { Documents = new[] { Placement("missing"), Placement("A") }, PrimarySelectedId = "missing" }, new[] { Doc("A"), Doc("B") })); CollectionAssert.AreEqual(new[] { "A" }, Ids(m)); Assert.AreEqual("A", m.PrimarySelectedId); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.ActivePane</c>，期望结果为 <c>IndustrialWorkspacePane.Primary</c>。
    /// <para>Checks that Workspace Restore Single Pane Normalizes Secondary Documents by comparing <c>m.ActivePane</c> with <c>IndustrialWorkspacePane.Primary</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceRestoreSinglePaneNormalizesSecondaryDocuments()
    { var m = new IndustrialWorkspaceModel(); Assert.IsTrue(m.TryRestoreLayout(new() { Documents = new[] { Placement("A", IndustrialWorkspacePane.Secondary) }, ActivePane = IndustrialWorkspacePane.Secondary }, new[] { Doc("A") })); Assert.IsFalse(m.IsSplit); Assert.AreEqual("A", m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); Assert.AreEqual(IndustrialWorkspacePane.Primary, m.ActivePane); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>JsonSerializer.Serialize(m.CaptureLayout())</c>，期望结果为 <c>before</c>。
    /// <para>Checks that Workspace Unknown Or Malformed Layouts Leave Current State Intact by comparing <c>JsonSerializer.Serialize(m.CaptureLayout())</c> with <c>before</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceUnknownOrMalformedLayoutsLeaveCurrentStateIntact()
    {
        var m = Model(); string before = JsonSerializer.Serialize(m.CaptureLayout());
        foreach (var layout in new IndustrialWorkspaceLayout[] { new() { Version = 2 }, new() { Documents = null! }, new() { ActivePane = (IndustrialWorkspacePane)8 }, new() { Documents = new[] { Placement("A"), Placement("A") } }, new() { Documents = new[] { Placement("A", (IndustrialWorkspacePane)8) } }, new() { Documents = new[] { Placement(" ") } }, new() { Documents = new IndustrialWorkspacePlacement[] { null! } }, new() { PrimarySelectedId = " " }, new() { Documents = Enumerable.Range(0, 129).Select(i => Placement(i.ToString())).ToArray() } })
        { Assert.IsFalse(m.TryRestoreLayout(layout, new[] { Doc("A") })); Assert.AreEqual(before, JsonSerializer.Serialize(m.CaptureLayout())); }
    }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>m.Revision</c>，期望结果为 <c>revision</c>。
    /// <para>Checks that Workspace Restore Rejects Duplicate Runtime Identities Without Mutation by comparing <c>m.Revision</c> with <c>revision</c>.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceRestoreRejectsDuplicateRuntimeIdentitiesWithoutMutation()
    { var m = Model(); long revision = m.Revision; Assert.ThrowsExactly<ArgumentException>(() => m.TryRestoreLayout(new(), new[] { Doc("A"), Doc("A") })); Assert.ThrowsExactly<ArgumentException>(() => m.TryRestoreLayout(new(), new IndustrialWorkspaceDocument[] { null! })); Assert.AreEqual(revision, m.Revision); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceEmptyRestoreClearsSelectionsAndNotifiesOnce，核对触发条件和可观察结果。
    /// <para>Checks that workspace Empty Restore Clears Selections And Notifies Once.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceEmptyRestoreClearsSelectionsAndNotifiesOnce()
    { var m = Model(); int events = 0; m.Changed += (_, _) => events++; Assert.IsTrue(m.TryRestoreLayout(new(), [])); Assert.AreEqual(1, events); Assert.AreEqual(0, m.Documents.Count); Assert.IsNull(m.PrimarySelectedId); Assert.IsNull(m.SecondarySelectedId); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceChangesAreCommittedBeforeReentrantObservers，核对触发条件和可观察结果。
    /// <para>Checks that workspace Changes Are Committed Before Reentrant Observers.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceChangesAreCommittedBeforeReentrantObservers()
    { var m = Model(); int events = 0; m.Changed += (_, _) => { events++; if (events == 1) { Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); m.Move("A", IndustrialWorkspacePane.Secondary); } }; m.SetPinned("A", true); Assert.AreEqual(2, events); Assert.AreEqual("A", m.SecondarySelectedId); Assert.IsTrue(m.Documents.Single(t => t.Document.Id == "A").IsPinned); }

    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Workspace Store Requires Successful Load Before Queueing by comparing <c>config.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreRequiresSuccessfulLoadBeforeQueueing()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); Assert.ThrowsExactly<InvalidOperationException>(() => store.QueueSave(Model().CaptureLayout())); Assert.IsNull(await store.LoadAsync()); store.QueueSave(Model().CaptureLayout()); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceStoreCoalescesBurstAndOwnsDetachedSnapshots，核对触发条件和可观察结果。
    /// <para>Checks that workspace Store Coalesces Burst And Owns Detached Snapshots.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreCoalescesBurstAndOwnsDetachedSnapshots()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); var m = Model(); for (int i = 0; i < 100; i++) { m.SetPinned("A", i % 2 == 0); store.QueueSave(m.CaptureLayout()); } await store.FlushAsync(); Assert.IsTrue(config.Writes < 100); Assert.AreEqual(JsonSerializer.Serialize(m.CaptureLayout(), new JsonSerializerOptions(JsonSerializerDefaults.Web)), config.Settings.CustomSections["Dfui.Workspace.test"].GetRawText()); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceStoreKeepsIndependentKeysAndOtherConfigSections，核对触发条件和可观察结果。
    /// <para>Checks that workspace Store Keeps Independent Keys And Other Config Sections.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreKeepsIndependentKeysAndOtherConfigSections()
    { var config = new Config(); config.Settings.CustomSections["business"] = JsonSerializer.SerializeToElement("keep"); await using var a = new IndustrialWorkspaceLayoutStore(config, "A"); await using var b = new IndustrialWorkspaceLayoutStore(config, "B"); await Task.WhenAll(a.LoadAsync(), b.LoadAsync()); a.QueueSave(Model().CaptureLayout()); b.QueueSave(new()); await Task.WhenAll(a.FlushAsync(), b.FlushAsync()); Assert.AreEqual(3, config.Settings.CustomSections.Count); Assert.AreEqual("keep", config.Settings.CustomSections["business"].GetString()); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Workspace Store Preserves Unsupported Or Malformed Stored Layouts by comparing <c>config.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStorePreservesUnsupportedOrMalformedStoredLayouts()
    {
        foreach (string json in new[] { "null", "[]", "{}", "{\"documents\":[]}", "{\"version\":9}", "{\"version\":99,\"version\":1}", "{\"version\":1,\"Version\":99}", "{\"version\":1,\"documents\":[{\"id\":\"A\"},{\"id\":\"A\"}]}" })
        { var config = new Config(); config.Settings.CustomSections["Dfui.Workspace.test"] = JsonDocument.Parse(json).RootElement.Clone(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.LoadAsync()); Assert.ThrowsExactly<InvalidOperationException>(() => store.QueueSave(new())); Assert.AreEqual(json, config.Settings.CustomSections["Dfui.Workspace.test"].GetRawText()); Assert.AreEqual(0, config.Writes); }
    }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>JsonSerializer.Serialize(two)</c>，期望结果为 <c>JsonSerializer.Serialize(expected)</c>。
    /// <para>Checks that Workspace Store Reads Detached Layout And Round Trips Restart by comparing <c>JsonSerializer.Serialize(two)</c> with <c>JsonSerializer.Serialize(expected)</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreReadsDetachedLayoutAndRoundTripsRestart()
    { var config = new Config(); var expected = Model().CaptureLayout(); await using (var first = new IndustrialWorkspaceLayoutStore(config, "test")) { await first.LoadAsync(); first.QueueSave(expected); } await using var second = new IndustrialWorkspaceLayoutStore(config, "test"); var one = await second.LoadAsync(); var two = await second.LoadAsync(); Assert.AreNotSame(one, two); Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(two)); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Workspace Store Failed Writes Remain Pending For Explicit Retry by comparing <c>config.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreFailedWritesRemainPendingForExplicitRetry()
    { var config = new Config { FailWrites = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync()); Assert.IsNotNull(store.LastSaveError); config.FailWrites = false; await store.FlushAsync(); Assert.IsNull(store.LastSaveError); Assert.AreEqual(1, config.Writes); await store.DisposeAsync(); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 IOException。
    /// <para>Checks that Workspace Store Does Not Overwrite Newer Schema Introduced After Load by requiring IOException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreDoesNotOverwriteNewerSchemaIntroducedAfterLoad()
    { var config = new Config(); var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); config.Settings.CustomSections["Dfui.Workspace.test"] = JsonSerializer.SerializeToElement(new { version = 42 }); store.QueueSave(Model().CaptureLayout()); await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync()); Assert.AreEqual(42, config.Settings.CustomSections["Dfui.Workspace.test"].GetProperty("version").GetInt32()); await Assert.ThrowsExactlyAsync<IOException>(() => store.DisposeAsync().AsTask()); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Workspace Store Cancelled Wait Does Not Discard Accepted Write by comparing <c>config.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreCancelledWaitDoesNotDiscardAcceptedWrite()
    { var config = new Config { HoldWrites = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); await Assert.ThrowsAsync<OperationCanceledException>(() => store.FlushAsync(cancelled.Token)); config.ReleaseWrite.TrySetResult(); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>JsonSerializer.Serialize(await store.LoadAsync())</c>，期望结果为 <c>JsonSerializer.Serialize(m.CaptureLayout())</c>。
    /// <para>Checks that Workspace Store Retains Latest Update Arriving During An Older Write by comparing <c>JsonSerializer.Serialize(await store.LoadAsync())</c> with <c>JsonSerializer.Serialize(m.CaptureLayout())</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreRetainsLatestUpdateArrivingDuringAnOlderWrite()
    { var config = new Config { HoldWrites = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); var m = Model(); store.QueueSave(m.CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); m.SetPinned("A", true); store.QueueSave(m.CaptureLayout()); config.ReleaseWrite.TrySetResult(); await store.FlushAsync(); Assert.AreEqual(2, config.Writes); Assert.AreEqual(JsonSerializer.Serialize(m.CaptureLayout()), JsonSerializer.Serialize(await store.LoadAsync())); Assert.IsTrue(config.Settings.CustomSections["Dfui.Workspace.test"].GetProperty("documents")[0].GetProperty("isPinned").GetBoolean()); }
    /// <summary>
    /// 检查 Workspace 场景结束时 <c>entered.Wait(TimeSpan.FromSeconds(5))</c> 为真。
    /// <para>Checks that Workspace Store Invokes Even Synchronous Custom Io Away From Caller. The final condition <c>entered.Wait(TimeSpan.FromSeconds(5))</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreInvokesEvenSynchronousCustomIoAwayFromCaller()
    { var config = new Config(); await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); int caller = Environment.CurrentManagedThreadId; using var entered = new ManualResetEventSlim(); config.OnLoad = () => { Assert.AreNotEqual(caller, Environment.CurrentManagedThreadId); entered.Set(); }; Task load = store.LoadAsync(); Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(5))); await load; store.QueueSave(new()); await store.FlushAsync(); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Workspace Store Dispose Flushes Final Accepted State And Is Idempotent by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreDisposeFlushesFinalAcceptedStateAndIsIdempotent()
    { var config = new Config(); var store = new IndustrialWorkspaceLayoutStore(config, "test"); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await store.DisposeAsync(); await store.DisposeAsync(); Assert.AreEqual(1, config.Writes); Assert.ThrowsExactly<ObjectDisposedException>(() => store.QueueSave(new())); await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => store.LoadAsync()); }

    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceStoreTransientLoadFailureCanBeRetried，核对触发条件和可观察结果。
    /// <para>Checks that workspace Store Transient Load Failure Can Be Retried.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreTransientLoadFailureCanBeRetried()
    { var config = new Config { FailLoads = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); await Assert.ThrowsExactlyAsync<IOException>(() => store.LoadAsync()); config.FailLoads = false; Assert.IsNull(await store.LoadAsync()); store.QueueSave(Model().CaptureLayout()); await store.FlushAsync(); Assert.IsNotNull(await store.LoadAsync()); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Workspace Store Cancelled Load Wait Does Not Cancel Shared Load by comparing <c>config.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreCancelledLoadWaitDoesNotCancelSharedLoad()
    { var config = new Config { HoldLoads = true }; await using var store = new IndustrialWorkspaceLayoutStore(config, "test"); using var cancelled = new CancellationTokenSource(); Task load = store.LoadAsync(cancelled.Token); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); cancelled.Cancel(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); config.ReleaseLoad.TrySetResult(); Assert.IsNull(await store.LoadAsync()); store.QueueSave(new()); await store.FlushAsync(); Assert.AreEqual(1, config.Writes); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Workspace Store Dispose Waits For In Flight Load by comparing <c>config.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreDisposeWaitsForInFlightLoad()
    { var config = new Config { HoldLoads = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test"); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); Task disposal = store.DisposeAsync().AsTask(); await Task.Delay(30); Assert.IsFalse(disposal.IsCompleted); config.ReleaseLoad.TrySetResult(); await load; await disposal; Assert.AreEqual(0, config.Writes); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 ObjectDisposedException。
    /// <para>Checks that Workspace Store Bounds Shutdown And Rejects Late Load Publication by requiring ObjectDisposedException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreBoundsShutdownAndRejectsLateLoadPublication()
    { var config = new Config { HoldLoads = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseLoad.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); Assert.ThrowsExactly<ObjectDisposedException>(() => store.QueueSave(new())); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Settings.CustomSections.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Workspace Store Bounds Shutdown And Prevents Late Uncooperative Mutation by comparing <c>config.Settings.CustomSections.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreBoundsShutdownAndPreventsLateUncooperativeMutation()
    { var config = new Config { HoldWrites = true }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); await store.LoadAsync(); store.QueueSave(Model().CaptureLayout()); await config.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseWrite.TrySetResult(); await config.WriteExited.Task.WaitAsync(TimeSpan.FromSeconds(5)); Assert.AreEqual(0, config.Writes); Assert.AreEqual(0, config.Settings.CustomSections.Count); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Workspace Store Rejects Unbounded Shutdown Timeouts by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void WorkspaceStoreRejectsUnboundedShutdownTimeouts()
    { foreach (var duration in new[] { TimeSpan.Zero, TimeSpan.FromMilliseconds(-1), TimeSpan.FromMinutes(2) }) Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new IndustrialWorkspaceLayoutStore(new Config(), "test", duration)); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 OperationCanceledException。
    /// <para>Checks that Workspace Store Throwing Cancellation Callback Does Not Replace Shutdown Timeout by requiring OperationCanceledException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 WorkspaceStoreThrowingCancellationCallbackDoesNotReplaceShutdownTimeout 所要求的操作。 / The current state prevents completion of workspace store throwing cancellation callback does not replace shutdown timeout.</exception>
    [TestMethod]
    public async Task WorkspaceStoreThrowingCancellationCallbackDoesNotReplaceShutdownTimeout()
    { var config = new Config { HoldLoads = true, OnCancel = () => throw new InvalidOperationException("Fixture callback failure") }; var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)); await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))); config.ReleaseLoad.TrySetResult(); await Assert.ThrowsAsync<OperationCanceledException>(() => load); }
    /// <summary>
    /// 验证 WorkspaceTests 拒绝不符合约束的输入，预期抛出 OperationCanceledException。
    /// <para>Checks that Workspace Store Blocking Cancellation Callback Does Not Block Window Shutdown by requiring OperationCanceledException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceStoreBlockingCancellationCallbackDoesNotBlockWindowShutdown()
    {
        using var release = new ManualResetEventSlim(); using var entered = new ManualResetEventSlim();
        var config = new Config { HoldLoads = true, OnCancel = () => { entered.Set(); release.Wait(TimeSpan.FromSeconds(5)); } };
        var store = new IndustrialWorkspaceLayoutStore(config, "test", TimeSpan.FromMilliseconds(80)); Task load = store.LoadAsync(); await config.LoadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        try { await Assert.ThrowsExactlyAsync<TimeoutException>(() => store.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2))); Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(2))); }
        finally { release.Set(); config.ReleaseLoad.TrySetResult(); }
        await Assert.ThrowsAsync<OperationCanceledException>(() => load);
    }

    /// <summary>
    /// 检查 Workspace 场景结束时 <c>persistence.TryQueueSave(new())</c> 为假。
    /// <para>Checks that Workspace Gallery Shutdown Without Opening Page Does Not Write Defaults. The final condition <c>persistence.TryQueueSave(new())</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceGalleryShutdownWithoutOpeningPageDoesNotWriteDefaults()
    { var config = new Config(); await using var persistence = new WorkspaceGalleryPersistence(config); var lifetime = new WorkspaceGalleryLifetime(persistence); await lifetime.StartAsync(CancellationToken.None); await lifetime.StopAsync(CancellationToken.None); Assert.AreEqual(0, config.Writes); Assert.IsFalse(persistence.TryQueueSave(new())); }
    /// <summary>
    /// 验证 WorkspaceTests 的场景 WorkspaceGalleryHostStopFlushesFinalAcceptedSnapshotAndStopsAcceptance，核对触发条件和可观察结果。
    /// <para>Checks that workspace Gallery Host Stop Flushes Final Accepted Snapshot And Stops Acceptance.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceGalleryHostStopFlushesFinalAcceptedSnapshotAndStopsAcceptance()
    { var config = new Config(); await using var persistence = new WorkspaceGalleryPersistence(config); await persistence.LoadAsync(); Assert.IsTrue(persistence.TryQueueSave(Model().CaptureLayout())); await new WorkspaceGalleryLifetime(persistence).StopAsync(CancellationToken.None); Assert.AreEqual(1, config.Writes); Assert.IsFalse(persistence.TryQueueSave(new())); Assert.AreEqual(3, config.Settings.CustomSections["Dfui.Workspace.Gallery"].GetProperty("documents").GetArrayLength()); }
    /// <summary>
    /// 在 Workspace 场景下核对 <c>config.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Workspace Gallery Disposal Stops Acceptance And Drains Pending Changes by comparing <c>config.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WorkspaceGalleryDisposalStopsAcceptanceAndDrainsPendingChanges()
    { var config = new Config(); var persistence = new WorkspaceGalleryPersistence(config); await persistence.LoadAsync(); persistence.TryQueueSave(Model().CaptureLayout()); await persistence.DisposeAsync(); await persistence.DisposeAsync(); Assert.IsFalse(persistence.TryQueueSave(new())); Assert.AreEqual(1, config.Writes); }

    private sealed class Config : IDfuiConfigStore
    {
        /// <summary>
        /// 记录 Config 场景中的 Settings，用于核对预期和实际行为。
        /// <para>Captures settings for comparing expected and observed behavior in Config.</para>
        /// </summary>
        public DfuiAppSettings Settings { get; } = new();
        private readonly SemaphoreSlim _gate = new(1, 1);
        /// <summary>
        /// 供 Config 在处理 Fail Writes 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail writes in Config. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FailWrites, HoldWrites, FailLoads, HoldLoads;
        /// <summary>
        /// 记录 Config 场景中的 Writes，用于核对预期和实际行为。
        /// <para>Captures writes for comparing expected and observed behavior in Config.</para>
        /// </summary>
        public int Writes;
        /// <summary>
        /// 记录 Config 场景中的 OnLoad，用于核对预期和实际行为。
        /// <para>Captures on load for comparing expected and observed behavior in Config.</para>
        /// </summary>
        public Action? OnLoad;
        /// <summary>
        /// 记录 Config 场景中的 OnCancel，用于核对预期和实际行为。
        /// <para>Captures on cancel for comparing expected and observed behavior in Config.</para>
        /// </summary>
        public Action? OnCancel;
        /// <summary>
        /// 供等待方观察 Config 的 Write Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Write Entered milestone in Config without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource WriteEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Config 的 Release Write 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Release Write milestone in Config without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource ReleaseWrite { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Config 的 Write Exited 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Write Exited milestone in Config without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource WriteExited { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Config 的 Load Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Load Entered milestone in Config without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource LoadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Config 的 Release Load 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Release Load milestone in Config without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource ReleaseLoad { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 记录 Config 场景中的 FilePath，用于核对预期和实际行为。
        /// <para>Captures file path for comparing expected and observed behavior in Config.</para>
        /// </summary>
        public string FilePath => "unused";
        /// <summary>
        /// 由当前实例的 <c>Settings</c> 计算，读取时以 Config 的状态为准。
        /// <para>Derived from <c>Settings</c> in the current Config context.</para>
        /// </summary>
        public DfuiAppSettings Current => Settings;
        /// <summary>
        /// 在 Config 的 Settings Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Config subscribers of Settings Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        /// <summary>
        /// 在 Config 中核对 Load 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load scenario in Config within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>FailLoads</c>。 / Rejected when a guard holds, including <c>FailLoads</c>.</exception>
        public async Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default) { using var registration = cancellationToken.Register(() => OnCancel?.Invoke()); OnLoad?.Invoke(); LoadEntered.TrySetResult(); if (HoldLoads) await ReleaseLoad.Task.ConfigureAwait(false); if (FailLoads) throw new IOException("Fixture load failure"); return Settings; }
        /// <summary>
        /// 在 Config 中核对 Save 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the save scenario in Config within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>
        /// 在 Config 中核对 Update 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the update scenario in Config within the supplied test conditions.</para>
        /// </summary>
        /// <param name="mutate">本次调用使用的 mutate 委托，由调用方提供。 / Caller-provided delegate for mutate.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>FailWrites</c>。 / Rejected when a guard holds, including <c>FailWrites</c>.</exception>
        public async Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default)
        { await _gate.WaitAsync(cancellationToken).ConfigureAwait(false); try { WriteEntered.TrySetResult(); if (HoldWrites) await ReleaseWrite.Task.ConfigureAwait(false); if (FailWrites) throw new IOException("Fixture disk failure"); mutate(Settings); Writes++; } finally { _gate.Release(); WriteExited.TrySetResult(); } }
        /// <summary>
        /// 在 Config 中核对 Get Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the get section scenario in Config within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 GetSection 所用的 T 类型。 / Type used for the T contract in GetSection.</typeparam>
        /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="defaultValue">找不到有效配置项时由调用方指定的回退值。 / Caller-provided fallback when no usable setting is found.</param>
        /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get section.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 GetSection 所要求的操作。 / The current state prevents completion of get section.</exception>
        public T GetSection<T>(string key, T defaultValue) => throw new NotSupportedException();
        /// <summary>
        /// 在 Config 中核对 Set Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the set section scenario in Config within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 SetSectionAsync 所用的 T 类型。 / Type used for the T contract in SetSectionAsync.</typeparam>
        /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="value">本次调用的 value 输入，按 T 约定处理。 / T input for value in this operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 SetSectionAsync 所要求的操作。 / The current state prevents completion of set section async.</exception>
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
