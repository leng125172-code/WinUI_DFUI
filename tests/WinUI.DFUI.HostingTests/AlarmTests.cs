// ============================================================================
// 文件名称 / File Name   : AlarmTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Alarm 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Alarm.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对报警列表和确认状态。
//                          Checks alarm display and acknowledgement using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Gallery.Samples.Legacy.Alarms;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 Alarm 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Alarm.</para>
/// </summary>
[TestClass]
public sealed class AlarmTests
{
    private static ServiceProvider Build(int capacity = 10, TimeProvider? clock = null)
    {
        var services = new ServiceCollection(); if (clock is not null) services.AddSingleton(clock);
        services.AddDfuiAlarms(options => { options.Capacity = capacity; for(int i=0;i<4;i++) options.Definitions.Add(new(((char)('A'+i)).ToString(), "Alarm " + i, "Line A", (DfuiAlarmSeverity)(i%3))); });
        return services.BuildServiceProvider();
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmRegistrationIsIdempotentAndHostLocal，核对触发条件和可观察结果。
    /// <para>Checks that alarm Registration Is Idempotent And Host Local.</para>
    /// </summary>
    [TestMethod]
    public void AlarmRegistrationIsIdempotentAndHostLocal()
    {
        var services = new ServiceCollection(); services.AddDfuiAlarms(o => o.Definitions.Add(new("A", "Title", "Source"))); services.AddDfuiAlarms(o => o.Definitions.Add(new("A", "Title", "Source")));
        using var first = services.BuildServiceProvider(); using var second = services.BuildServiceProvider();
        Assert.AreEqual(1, first.GetServices<IDfuiAlarmService>().Count()); var a = first.GetRequiredService<IDfuiAlarmService>(); a.SetActive("A", true, 1); Assert.AreEqual(1, a.Read().Entries.Count); Assert.AreEqual(0, second.GetRequiredService<IDfuiAlarmService>().Read().Entries.Count);
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmAcknowledgmentNeverRecoversActiveEquipment，核对触发条件和可观察结果。
    /// <para>Checks that alarm Acknowledgment Never Recovers Active Equipment.</para>
    /// </summary>
    [TestMethod]
    public void AlarmAcknowledgmentNeverRecoversActiveEquipment()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var id=a.Read().Entries.Single().Id;
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.Acknowledged,a.Acknowledge(id,"operator"));var row=a.Read().Entries.Single();Assert.IsTrue(row.IsActive&&row.IsAcknowledged&&!row.IsClosed);Assert.IsNull(row.RecoveredAt);Assert.AreEqual("operator",row.AcknowledgedBy);
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.AlreadyAcknowledged,a.Acknowledge(id,"other"));Assert.AreEqual("operator",a.Read().Entries.Single().AcknowledgedBy);
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmRecoveryRetainsTheUnacknowledgedOccurrence，核对触发条件和可观察结果。
    /// <para>Checks that alarm Recovery Retains The Unacknowledged Occurrence.</para>
    /// </summary>
    [TestMethod]
    public void AlarmRecoveryRetainsTheUnacknowledgedOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var old=a.Read().Entries.Single();a.SetActive("A",false,2);var row=a.Read().Entries.Single();Assert.AreEqual(old.Id,row.Id);Assert.IsFalse(row.IsActive||row.IsAcknowledged||row.IsClosed);Assert.IsNotNull(row.RecoveredAt);Assert.IsNull(row.AcknowledgedBy);
    }
    /// <summary>
    /// 检查 Alarm 场景结束时 <c>rows[1].IsActive</c> 为真。
    /// <para>Checks that Alarm Reraise Creates Distinct Identity And Late Ack Cannot Confirm New Occurrence. The final condition <c>rows[1].IsActive</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void AlarmReraiseCreatesDistinctIdentityAndLateAckCannotConfirmNewOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var old=a.Read().Entries.Single();a.SetActive("A",false,2);a.SetActive("A",true,3);var newer=a.Read().Entries.Last();Assert.AreNotEqual(old.Id,newer.Id);Assert.IsTrue(newer.Sequence>old.Sequence);a.Acknowledge(old.Id,"old-operator");var rows=a.Read().Entries;Assert.IsTrue(rows[0].IsClosed);Assert.IsFalse(rows[1].IsAcknowledged);Assert.IsTrue(rows[1].IsActive);
    }
    /// <summary>
    /// 检查 Alarm 场景结束时 <c>a.Read().Entries.Single().IsActive</c> 为真。
    /// <para>Checks that Alarm Duplicate Active Signals Advance Watermark Without Repeated Rows. The final condition <c>a.Read().Entries.Single().IsActive</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void AlarmDuplicateActiveSignalsAdvanceWatermarkWithoutRepeatedRows()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,5);var first=a.Read();Assert.AreEqual(DfuiAlarmUpdateStatus.Unchanged,a.SetActive("A",true,10));Assert.AreEqual(first.Revision,a.Read().Revision);Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,9));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,10));Assert.IsTrue(a.Read().Entries.Single().IsActive);
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmNormalBaselineRejectsLateRaiseBeforeAnyOccurrenceExists，核对触发条件和可观察结果。
    /// <para>Checks that alarm Normal Baseline Rejects Late Raise Before Any Occurrence Exists.</para>
    /// </summary>
    [TestMethod]
    public void AlarmNormalBaselineRejectsLateRaiseBeforeAnyOccurrenceExists()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();Assert.AreEqual(DfuiAlarmUpdateStatus.Unchanged,a.SetActive("A",false,100));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",true,99));Assert.AreEqual(0,a.Read().Entries.Count);Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("A",true,101));
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmCapacityProtectsActiveAckedRowsAndAllowsSameRevisionRetry，核对触发条件和可观察结果。
    /// <para>Checks that alarm Capacity Protects Active Acked Rows And Allows Same Revision Retry.</para>
    /// </summary>
    [TestMethod]
    public void AlarmCapacityProtectsActiveAckedRowsAndAllowsSameRevisionRetry()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var id=a.Read().Entries.Single().Id;Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));a.Acknowledge(id,"operator");Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));a.SetActive("A",false,2);Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("B",true,1));Assert.AreEqual("B",a.Read().Entries.Single().Definition.Key);Assert.AreEqual(1L,a.Read().EvictedCount);Assert.AreEqual(2L,a.Read().RejectedCount);Assert.AreEqual(DfuiAlarmAcknowledgeStatus.NotFound,a.Acknowledge(id,"operator"));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",true,2));
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmCapacityProtectsRecoveredUnacknowledgedRows，核对触发条件和可观察结果。
    /// <para>Checks that alarm Capacity Protects Recovered Unacknowledged Rows.</para>
    /// </summary>
    [TestMethod]
    public void AlarmCapacityProtectsRecoveredUnacknowledgedRows()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);a.SetActive("A",false,2);var row=a.Read().Entries.Single();Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));Assert.AreEqual(row.Id,a.Read().Entries.Single().Id);a.Acknowledge(row.Id,"operator");Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("B",true,1));
    }
    /// <summary>
    /// 检查 Alarm 场景结束时 <c>before.Entries[1].IsActive</c> 为真。
    /// <para>Checks that Alarm Eviction Finds Oldest Closed Row And Keeps Protected Neighbors. The final condition <c>before.Entries[1].IsActive</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void AlarmEvictionFindsOldestClosedRowAndKeepsProtectedNeighbors()
    {
        using var p=Build(3);var a=p.GetRequiredService<IDfuiAlarmService>();foreach(var key in new[]{"A","B","C"})a.SetActive(key,true,1);var before=a.Read();var b=before.Entries[1];a.SetActive("B",false,2);a.Acknowledge(b.Id,"operator");a.SetActive("D",true,1);CollectionAssert.AreEqual(new[]{"A","C","D"},a.Read().Entries.Select(row=>row.Definition.Key).ToArray());Assert.AreEqual(3,before.Entries.Count);Assert.IsTrue(before.Entries[1].IsActive);
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmConcurrentRaiseAndAckCommitOneOccurrenceAndOneActor，核对触发条件和可观察结果。
    /// <para>Checks that alarm Concurrent Raise And Ack Commit One Occurrence And One Actor.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AlarmConcurrentRaiseAndAckCommitOneOccurrenceAndOneActor()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();await Task.Run(()=>Parallel.For(0,1000,i=>a.SetActive("A",true,i+1)));var row=a.Read().Entries.Single();int applied=0;await Task.Run(()=>Parallel.For(0,100,i=>{if(a.Acknowledge(row.Id,"operator-"+i)==DfuiAlarmAcknowledgeStatus.Acknowledged)Interlocked.Increment(ref applied);}));Assert.AreEqual(1,applied);Assert.AreEqual(2L,a.Read().Revision);Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,999));
    }
    /// <summary>
    /// 验证 AlarmTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Alarm Invalid Definitions And Inputs Fail Before State Mutation by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void AlarmInvalidDefinitionsAndInputsFailBeforeStateMutation()
    {
        Assert.ThrowsExactly<ArgumentException>(()=>new DfuiAlarmDefinition(" ","Title","Source"));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>new DfuiAlarmDefinition("A","Title","Source",(DfuiAlarmSeverity)99));
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();Assert.AreEqual(DfuiAlarmUpdateStatus.UnknownKey,a.SetActive("unknown",true,1));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>a.SetActive("A",true,-1));Assert.ThrowsExactly<ArgumentException>(()=>a.Acknowledge(Guid.NewGuid()," "));Assert.AreEqual(0L,a.Read().Revision);
        var services=new ServiceCollection();services.AddDfuiAlarms(o=>{o.Definitions.Add(new("A","First","Source"));o.Definitions.Add(new("A","Conflicting","Source"));});using var bad=services.BuildServiceProvider();Assert.ThrowsExactly<InvalidOperationException>(()=>bad.GetRequiredService<IDfuiAlarmService>());
        using var badCapacity=Build(0);Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>badCapacity.GetRequiredService<IDfuiAlarmService>());
    }
    private sealed class Clock : TimeProvider {
    /// <summary>
    /// 记录 Clock 场景中的 Value，用于核对预期和实际行为。
    /// <para>Captures value for comparing expected and observed behavior in Clock.</para>
    /// </summary>
    public DateTimeOffset Value { get; set; }=new(2026,12,2,0,0,0,TimeSpan.Zero);
    /// <inheritdoc />
    /// <remarks>
    /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
    /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
    /// </remarks>
    public override DateTimeOffset GetUtcNow()=>Value; }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmSnapshotsAreImmutableAndTransitionTimesDoNotMoveBackwards，核对触发条件和可观察结果。
    /// <para>Checks that alarm Snapshots Are Immutable And Transition Times Do Not Move Backwards.</para>
    /// </summary>
    [TestMethod]
    public void AlarmSnapshotsAreImmutableAndTransitionTimesDoNotMoveBackwards()
    {
        var clock=new Clock();using var p=Build(clock:clock);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var first=a.Read();clock.Value=clock.Value.AddDays(-1);a.SetActive("A",false,2);a.Acknowledge(first.Entries[0].Id,"operator");var row=a.Read().Entries.Single();Assert.IsTrue(row.RecoveredAt>=row.RaisedAt&&row.AcknowledgedAt>=row.RecoveredAt);Assert.IsTrue(first.Entries[0].IsActive&&!first.Entries[0].IsAcknowledged);Assert.ThrowsExactly<NotSupportedException>(()=>((IList<DfuiAlarmOccurrence>)first.Entries).Clear());StringAssert.Contains(row.ToString(),"Line A/A: Alarm 0");StringAssert.Contains(row.Detail,"operator");
    }
    /// <summary>
    /// 验证 AlarmTests 的场景 AlarmProjectionResolvesUpdatedSelectionAndFiltersIndependentStates，核对触发条件和可观察结果。
    /// <para>Checks that alarm Projection Resolves Updated Selection And Filters Independent States.</para>
    /// </summary>
    [TestMethod]
    public void AlarmProjectionResolvesUpdatedSelectionAndFiltersIndependentStates()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);a.SetActive("C",true,1);var vm=new AlarmGalleryViewModel(a);Assert.AreEqual("C",vm.Rows[0].Definition.Key);vm.Selected=vm.Rows[0];var old=vm.Selected!;vm.Acknowledge(old,"operator");Assert.AreEqual(old.Id,vm.Selected!.Id);Assert.AreNotSame(old,vm.Selected);Assert.IsTrue(vm.Selected.IsActive&&vm.Selected.IsAcknowledged);vm.StateSelection=2;Assert.AreEqual("A",vm.Rows.Single().Definition.Key);Assert.IsNull(vm.Selected);vm.SeveritySelection=2;Assert.AreEqual(0,vm.Rows.Count);vm.StateSelection=0;Assert.AreEqual("C",vm.Rows.Single().Definition.Key);
    }
    /// <summary>
    /// 检查 Alarm 场景结束时 <c>vm.Rows.Single().IsActive</c> 为假。
    /// <para>Checks that Alarm Projection Coalesces Unchanged Reads And Ignores Inactive Refresh. The final condition <c>vm.Rows.Single().IsActive</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void AlarmProjectionCoalescesUnchangedReadsAndIgnoresInactiveRefresh()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);var rows=vm.Rows;for(int i=0;i<100;i++)vm.Refresh();Assert.AreSame(rows,vm.Rows);vm.Deactivate(null!);a.SetActive("A",false,2);vm.Refresh();Assert.IsTrue(vm.Rows.Single().IsActive);vm.Activate(null!);Assert.IsFalse(vm.Rows.Single().IsActive);
    }
    /// <summary>
    /// 检查 Alarm 场景结束时 <c>a.Read().Entries[1].IsAcknowledged</c> 为假。
    /// <para>Checks that Alarm Projection Late Command Acknowledges Only Original Occurrence. The final condition <c>a.Read().Entries[1].IsAcknowledged</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void AlarmProjectionLateCommandAcknowledgesOnlyOriginalOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);var old=vm.Rows.Single();a.SetActive("A",false,2);a.SetActive("A",true,3);vm.Acknowledge(old,"operator");Assert.IsTrue(a.Read().Entries[0].IsClosed);Assert.IsFalse(a.Read().Entries[1].IsAcknowledged);
    }
    /// <summary>
    /// 在 Alarm 场景下核对 <c>a.Read().Entries.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Alarm Projection Clears Selection Without Deleting And Exposes Capacity Failure by comparing <c>a.Read().Entries.Count</c> with <c>1</c>.</para>
    /// </summary>
    [TestMethod]
    public void AlarmProjectionClearsSelectionWithoutDeletingAndExposesCapacityFailure()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);vm.Filter="line a";vm.Selected=vm.Rows.Single();vm.ClearSelectionCommand.Execute(null);Assert.IsNull(vm.Selected);Assert.AreEqual(1,vm.Rows.Count);a.SetActive("B",true,1);vm.Refresh();StringAssert.Contains(vm.Status,"拒绝新增 1 次");vm.StateSelection=3;Assert.IsFalse(vm.HasRows);Assert.AreEqual(1,a.Read().Entries.Count);
    }
}
