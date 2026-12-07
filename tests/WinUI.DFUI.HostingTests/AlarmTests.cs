using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Gallery.Samples.Legacy.Alarms;
namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class AlarmTests
{
    private static ServiceProvider Build(int capacity = 10, TimeProvider? clock = null)
    {
        var services = new ServiceCollection(); if (clock is not null) services.AddSingleton(clock);
        services.AddDfuiAlarms(options => { options.Capacity = capacity; for(int i=0;i<4;i++) options.Definitions.Add(new(((char)('A'+i)).ToString(), "Alarm " + i, "Line A", (DfuiAlarmSeverity)(i%3))); });
        return services.BuildServiceProvider();
    }
    [TestMethod]
    public void AlarmRegistrationIsIdempotentAndHostLocal()
    {
        var services = new ServiceCollection(); services.AddDfuiAlarms(o => o.Definitions.Add(new("A", "Title", "Source"))); services.AddDfuiAlarms(o => o.Definitions.Add(new("A", "Title", "Source")));
        using var first = services.BuildServiceProvider(); using var second = services.BuildServiceProvider();
        Assert.AreEqual(1, first.GetServices<IDfuiAlarmService>().Count()); var a = first.GetRequiredService<IDfuiAlarmService>(); a.SetActive("A", true, 1); Assert.AreEqual(1, a.Read().Entries.Count); Assert.AreEqual(0, second.GetRequiredService<IDfuiAlarmService>().Read().Entries.Count);
    }
    [TestMethod]
    public void AlarmAcknowledgmentNeverRecoversActiveEquipment()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var id=a.Read().Entries.Single().Id;
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.Acknowledged,a.Acknowledge(id,"operator"));var row=a.Read().Entries.Single();Assert.IsTrue(row.IsActive&&row.IsAcknowledged&&!row.IsClosed);Assert.IsNull(row.RecoveredAt);Assert.AreEqual("operator",row.AcknowledgedBy);
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.AlreadyAcknowledged,a.Acknowledge(id,"other"));Assert.AreEqual("operator",a.Read().Entries.Single().AcknowledgedBy);
    }
    [TestMethod]
    public void AlarmRecoveryRetainsTheUnacknowledgedOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var old=a.Read().Entries.Single();a.SetActive("A",false,2);var row=a.Read().Entries.Single();Assert.AreEqual(old.Id,row.Id);Assert.IsFalse(row.IsActive||row.IsAcknowledged||row.IsClosed);Assert.IsNotNull(row.RecoveredAt);Assert.IsNull(row.AcknowledgedBy);
    }
    [TestMethod]
    public void AlarmReraiseCreatesDistinctIdentityAndLateAckCannotConfirmNewOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var old=a.Read().Entries.Single();a.SetActive("A",false,2);a.SetActive("A",true,3);var newer=a.Read().Entries.Last();Assert.AreNotEqual(old.Id,newer.Id);Assert.IsTrue(newer.Sequence>old.Sequence);a.Acknowledge(old.Id,"old-operator");var rows=a.Read().Entries;Assert.IsTrue(rows[0].IsClosed);Assert.IsFalse(rows[1].IsAcknowledged);Assert.IsTrue(rows[1].IsActive);
    }
    [TestMethod]
    public void AlarmDuplicateActiveSignalsAdvanceWatermarkWithoutRepeatedRows()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,5);var first=a.Read();Assert.AreEqual(DfuiAlarmUpdateStatus.Unchanged,a.SetActive("A",true,10));Assert.AreEqual(first.Revision,a.Read().Revision);Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,9));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,10));Assert.IsTrue(a.Read().Entries.Single().IsActive);
    }
    [TestMethod]
    public void AlarmNormalBaselineRejectsLateRaiseBeforeAnyOccurrenceExists()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();Assert.AreEqual(DfuiAlarmUpdateStatus.Unchanged,a.SetActive("A",false,100));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",true,99));Assert.AreEqual(0,a.Read().Entries.Count);Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("A",true,101));
    }
    [TestMethod]
    public void AlarmCapacityProtectsActiveAckedRowsAndAllowsSameRevisionRetry()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var id=a.Read().Entries.Single().Id;Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));a.Acknowledge(id,"operator");Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));a.SetActive("A",false,2);Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("B",true,1));Assert.AreEqual("B",a.Read().Entries.Single().Definition.Key);Assert.AreEqual(1L,a.Read().EvictedCount);Assert.AreEqual(2L,a.Read().RejectedCount);Assert.AreEqual(DfuiAlarmAcknowledgeStatus.NotFound,a.Acknowledge(id,"operator"));Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",true,2));
    }
    [TestMethod]
    public void AlarmCapacityProtectsRecoveredUnacknowledgedRows()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);a.SetActive("A",false,2);var row=a.Read().Entries.Single();Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded,a.SetActive("B",true,1));Assert.AreEqual(row.Id,a.Read().Entries.Single().Id);a.Acknowledge(row.Id,"operator");Assert.AreEqual(DfuiAlarmUpdateStatus.Applied,a.SetActive("B",true,1));
    }
    [TestMethod]
    public void AlarmEvictionFindsOldestClosedRowAndKeepsProtectedNeighbors()
    {
        using var p=Build(3);var a=p.GetRequiredService<IDfuiAlarmService>();foreach(var key in new[]{"A","B","C"})a.SetActive(key,true,1);var before=a.Read();var b=before.Entries[1];a.SetActive("B",false,2);a.Acknowledge(b.Id,"operator");a.SetActive("D",true,1);CollectionAssert.AreEqual(new[]{"A","C","D"},a.Read().Entries.Select(row=>row.Definition.Key).ToArray());Assert.AreEqual(3,before.Entries.Count);Assert.IsTrue(before.Entries[1].IsActive);
    }
    [TestMethod]
    public async Task AlarmConcurrentRaiseAndAckCommitOneOccurrenceAndOneActor()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();await Task.Run(()=>Parallel.For(0,1000,i=>a.SetActive("A",true,i+1)));var row=a.Read().Entries.Single();int applied=0;await Task.Run(()=>Parallel.For(0,100,i=>{if(a.Acknowledge(row.Id,"operator-"+i)==DfuiAlarmAcknowledgeStatus.Acknowledged)Interlocked.Increment(ref applied);}));Assert.AreEqual(1,applied);Assert.AreEqual(2L,a.Read().Revision);Assert.AreEqual(DfuiAlarmUpdateStatus.Stale,a.SetActive("A",false,999));
    }
    [TestMethod]
    public void AlarmInvalidDefinitionsAndInputsFailBeforeStateMutation()
    {
        Assert.ThrowsExactly<ArgumentException>(()=>new DfuiAlarmDefinition(" ","Title","Source"));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>new DfuiAlarmDefinition("A","Title","Source",(DfuiAlarmSeverity)99));
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();Assert.AreEqual(DfuiAlarmUpdateStatus.UnknownKey,a.SetActive("unknown",true,1));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>a.SetActive("A",true,-1));Assert.ThrowsExactly<ArgumentException>(()=>a.Acknowledge(Guid.NewGuid()," "));Assert.AreEqual(0L,a.Read().Revision);
        var services=new ServiceCollection();services.AddDfuiAlarms(o=>{o.Definitions.Add(new("A","First","Source"));o.Definitions.Add(new("A","Conflicting","Source"));});using var bad=services.BuildServiceProvider();Assert.ThrowsExactly<InvalidOperationException>(()=>bad.GetRequiredService<IDfuiAlarmService>());
        using var badCapacity=Build(0);Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>badCapacity.GetRequiredService<IDfuiAlarmService>());
    }
    private sealed class Clock : TimeProvider { public DateTimeOffset Value { get; set; }=new(2026,12,2,0,0,0,TimeSpan.Zero);public override DateTimeOffset GetUtcNow()=>Value; }
    [TestMethod]
    public void AlarmSnapshotsAreImmutableAndTransitionTimesDoNotMoveBackwards()
    {
        var clock=new Clock();using var p=Build(clock:clock);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var first=a.Read();clock.Value=clock.Value.AddDays(-1);a.SetActive("A",false,2);a.Acknowledge(first.Entries[0].Id,"operator");var row=a.Read().Entries.Single();Assert.IsTrue(row.RecoveredAt>=row.RaisedAt&&row.AcknowledgedAt>=row.RecoveredAt);Assert.IsTrue(first.Entries[0].IsActive&&!first.Entries[0].IsAcknowledged);Assert.ThrowsExactly<NotSupportedException>(()=>((IList<DfuiAlarmOccurrence>)first.Entries).Clear());StringAssert.Contains(row.ToString(),"Line A/A: Alarm 0");StringAssert.Contains(row.Detail,"operator");
    }
    [TestMethod]
    public void AlarmProjectionResolvesUpdatedSelectionAndFiltersIndependentStates()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);a.SetActive("C",true,1);var vm=new AlarmGalleryViewModel(a);Assert.AreEqual("C",vm.Rows[0].Definition.Key);vm.Selected=vm.Rows[0];var old=vm.Selected!;vm.Acknowledge(old,"operator");Assert.AreEqual(old.Id,vm.Selected!.Id);Assert.AreNotSame(old,vm.Selected);Assert.IsTrue(vm.Selected.IsActive&&vm.Selected.IsAcknowledged);vm.StateSelection=2;Assert.AreEqual("A",vm.Rows.Single().Definition.Key);Assert.IsNull(vm.Selected);vm.SeveritySelection=2;Assert.AreEqual(0,vm.Rows.Count);vm.StateSelection=0;Assert.AreEqual("C",vm.Rows.Single().Definition.Key);
    }
    [TestMethod]
    public void AlarmProjectionCoalescesUnchangedReadsAndIgnoresInactiveRefresh()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);var rows=vm.Rows;for(int i=0;i<100;i++)vm.Refresh();Assert.AreSame(rows,vm.Rows);vm.Deactivate(null!);a.SetActive("A",false,2);vm.Refresh();Assert.IsTrue(vm.Rows.Single().IsActive);vm.Activate(null!);Assert.IsFalse(vm.Rows.Single().IsActive);
    }
    [TestMethod]
    public void AlarmProjectionLateCommandAcknowledgesOnlyOriginalOccurrence()
    {
        using var p=Build();var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);var old=vm.Rows.Single();a.SetActive("A",false,2);a.SetActive("A",true,3);vm.Acknowledge(old,"operator");Assert.IsTrue(a.Read().Entries[0].IsClosed);Assert.IsFalse(a.Read().Entries[1].IsAcknowledged);
    }
    [TestMethod]
    public void AlarmProjectionClearsSelectionWithoutDeletingAndExposesCapacityFailure()
    {
        using var p=Build(1);var a=p.GetRequiredService<IDfuiAlarmService>();a.SetActive("A",true,1);var vm=new AlarmGalleryViewModel(a);vm.Filter="line a";vm.Selected=vm.Rows.Single();vm.ClearSelectionCommand.Execute(null);Assert.IsNull(vm.Selected);Assert.AreEqual(1,vm.Rows.Count);a.SetActive("B",true,1);vm.Refresh();StringAssert.Contains(vm.Status,"拒绝新增 1 次");vm.StateSelection=3;Assert.IsFalse(vm.HasRows);Assert.AreEqual(1,a.Read().Entries.Count);
    }
}
