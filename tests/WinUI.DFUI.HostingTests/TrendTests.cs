// ============================================================================
// 文件名称 / File Name   : TrendTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Trend 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Trend.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对时间序列与趋势曲线。
//                          Checks time series and trend plots using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Trends;
using WinUI.DFUI.Gallery.Samples.Legacy.Trends;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 Trend 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Trend.</para>
/// </summary>
[TestClass]
public sealed class TrendTests
{
    private static readonly DateTimeOffset Start=new(2026,12,2,0,0,0,TimeSpan.Zero);
    private static ServiceProvider Build(int capacity=10000,TimeSpan? retention=null)
    {var services=new ServiceCollection();services.AddDfuiTrends(o=>{o.CapacityPerSeries=capacity;o.Retention=retention??TimeSpan.FromHours(1);foreach(var key in new[]{"wave","cycle","pressure"})o.Definitions.Add(new(key,key,key=="pressure"?"MPa":"s"));});return services.BuildServiceProvider();}
    private static DfuiTrendSnapshot All(IDfuiTrendStore s)=>s.Read("wave",Start.AddSeconds(-1),Start.AddHours(2));
    /// <summary>
    /// 验证 TrendTests 的场景 TrendRegistrationIsIdempotentAndHostLocal，核对触发条件和可观察结果。
    /// <para>Checks that trend Registration Is Idempotent And Host Local.</para>
    /// </summary>
    [TestMethod] public void TrendRegistrationIsIdempotentAndHostLocal(){var services=new ServiceCollection();services.AddDfuiTrends(o=>o.Definitions.Add(new("wave","Wave","s")));services.AddDfuiTrends(o=>o.Definitions.Add(new("wave","Wave","s")));using var a=services.BuildServiceProvider();using var b=services.BuildServiceProvider();Assert.AreEqual(1,a.GetServices<IDfuiTrendStore>().Count());a.GetRequiredService<IDfuiTrendStore>().Write("wave",Start,1);Assert.AreEqual(1,All(a.GetRequiredService<IDfuiTrendStore>()).Points.Count);Assert.AreEqual(0,All(b.GetRequiredService<IDfuiTrendStore>()).Points.Count);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>All(s).Revision</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Trend Rejects Duplicate And Older Instants Across Offsets by comparing <c>All(s).Revision</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod] public void TrendRejectsDuplicateAndOlderInstantsAcrossOffsets(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);Assert.AreEqual(DfuiTrendWriteStatus.Stale,s.Write("wave",Start.ToOffset(TimeSpan.FromHours(8)),2));Assert.AreEqual(DfuiTrendWriteStatus.Stale,s.Write("wave",Start.AddTicks(-1),3));var point=All(s).Points.Single();Assert.AreEqual(TimeSpan.Zero,point.Timestamp.Offset);Assert.AreEqual(1d,point.Value);Assert.AreEqual(1L,All(s).Revision);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>All(s).Points.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Trend Series Watermarks And Sequences Are Independent by comparing <c>All(s).Points.Count</c> with <c>1</c>.</para>
    /// </summary>
    [TestMethod] public void TrendSeriesWatermarksAndSequencesAreIndependent(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start.AddSeconds(10),1);s.Write("cycle",Start,2);Assert.AreEqual(1L,s.ReadRecent("cycle",TimeSpan.FromMinutes(1)).Points.Single().Sequence);Assert.AreEqual(2d,s.ReadRecent("cycle",TimeSpan.FromMinutes(1)).Points.Single().Value);Assert.AreEqual(1,All(s).Points.Count);}
    /// <summary>
    /// 验证 TrendTests 的场景 TrendCapacityEvictsOldestAndRetainsItsWatermark，核对触发条件和可观察结果。
    /// <para>Checks that trend Capacity Evicts Oldest And Retains Its Watermark.</para>
    /// </summary>
    [TestMethod] public void TrendCapacityEvictsOldestAndRetainsItsWatermark(){using var p=Build(2);var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<4;i++)s.Write("wave",Start.AddSeconds(i),i);var snapshot=All(s);CollectionAssert.AreEqual(new[]{2d,3d},snapshot.Points.Select(x=>x.Value!.Value).ToArray());Assert.AreEqual(2L,snapshot.EvictedCount);Assert.AreEqual(DfuiTrendWriteStatus.Stale,s.Write("wave",Start.AddSeconds(1),100));}
    /// <summary>
    /// 在 Trend 场景下核对 <c>All(s).EvictedCount</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Trend Retention Keeps The Exact Time Boundary by comparing <c>All(s).EvictedCount</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod] public void TrendRetentionKeepsTheExactTimeBoundary(){using var p=Build(retention:TimeSpan.FromSeconds(10));var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,0);s.Write("wave",Start.AddSeconds(10),10);Assert.AreEqual(2,All(s).Points.Count);s.Write("wave",Start.AddSeconds(11),11);Assert.AreEqual(2,All(s).Points.Count);Assert.AreEqual(1L,All(s).EvictedCount);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>All(s).Points.Single().Value</c>，期望结果为 <c>2d</c>。
    /// <para>Checks that Trend Snapshots Cannot Be Changed By Consumers Or Later Writes by comparing <c>All(s).Points.Single().Value</c> with <c>2d</c>.</para>
    /// </summary>
    [TestMethod] public void TrendSnapshotsCannotBeChangedByConsumersOrLaterWrites(){using var p=Build(1);var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);var old=All(s);s.Write("wave",Start.AddSeconds(1),2);Assert.AreEqual(1d,old.Points.Single().Value);Assert.ThrowsExactly<NotSupportedException>(()=>((IList<DfuiTrendPoint>)old.Points).Clear());Assert.AreEqual(2d,All(s).Points.Single().Value);}
    /// <summary>
    /// 验证 TrendTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Trend Invalid Configuration And Nonfinite Values Do Not Mutate State by requiring InvalidOperationException.</para>
    /// </summary>
    [TestMethod] public void TrendInvalidConfigurationAndNonfiniteValuesDoNotMutateState(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();foreach(double value in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity})Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>s.Write("wave",Start,value));Assert.AreEqual(0L,All(s).Revision);using var bad=Build(0);Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>bad.GetRequiredService<IDfuiTrendStore>());var services=new ServiceCollection();services.AddDfuiTrends(o=>{o.Definitions.Add(new("a","A","s"));o.Definitions.Add(new("a","B","s"));});using var conflict=services.BuildServiceProvider();Assert.ThrowsExactly<InvalidOperationException>(()=>conflict.GetRequiredService<IDfuiTrendStore>());}
    /// <summary>
    /// 在 Trend 场景下核对 <c>row.Sequence</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Trend Explicit Gaps Remain Data And Unknown Series Are Reported by comparing <c>row.Sequence</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod] public void TrendExplicitGapsRemainDataAndUnknownSeriesAreReported(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();Assert.AreEqual(DfuiTrendWriteStatus.UnknownSeries,s.Write("unknown",Start,1));Assert.AreEqual(DfuiTrendWriteStatus.Accepted,s.Write("wave",Start,null));var row=All(s).Points.Single();Assert.IsNull(row.Value);StringAssert.Contains(row.ToString(),"Gap");Assert.AreEqual(1L,row.Sequence);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>All(s).RetainedCount</c>，期望结果为 <c>5</c>。
    /// <para>Checks that Trend Range Queries Are Inclusive And Normalize Offset Bounds by comparing <c>All(s).RetainedCount</c> with <c>5</c>.</para>
    /// </summary>
    [TestMethod] public void TrendRangeQueriesAreInclusiveAndNormalizeOffsetBounds(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<5;i++)s.Write("wave",Start.AddSeconds(i),i);var rows=s.Read("wave",Start.AddSeconds(1).ToOffset(TimeSpan.FromHours(8)),Start.AddSeconds(3)).Points;CollectionAssert.AreEqual(new[]{1d,2d,3d},rows.Select(x=>x.Value!.Value).ToArray());Assert.AreEqual(5,All(s).RetainedCount);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>edge.Points.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Trend Recent Window Follows Source Time And Handles Minimum Timestamp by comparing <c>edge.Points.Count</c> with <c>1</c>.</para>
    /// </summary>
    [TestMethod] public void TrendRecentWindowFollowsSourceTimeAndHandlesMinimumTimestamp(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);s.Write("wave",Start.AddSeconds(100),2);var snapshot=s.ReadRecent("wave",TimeSpan.FromSeconds(10));Assert.AreEqual(Start.AddSeconds(100),snapshot.To);Assert.AreEqual(1,snapshot.Points.Count);s.Write("cycle",DateTimeOffset.MinValue,1);var edge=s.ReadRecent("cycle",TimeSpan.FromMinutes(1));Assert.IsTrue(edge.To>edge.From);Assert.AreEqual(1,edge.Points.Count);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>snapshot.EvictedCount</c>，期望结果为 <c>(long)accepted-snapshot.Points.Count</c>。
    /// <para>Checks that Trend Concurrent Writers Leave An Ordered Bounded Snapshot by comparing <c>snapshot.EvictedCount</c> with <c>(long)accepted-snapshot.Points.Count</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task TrendConcurrentWritersLeaveAnOrderedBoundedSnapshot(){using var p=Build(37);var s=p.GetRequiredService<IDfuiTrendStore>();int accepted=0;await Task.Run(()=>Parallel.For(0,10000,i=>{if(s.Write("wave",Start.AddMilliseconds(i),i)==DfuiTrendWriteStatus.Accepted)Interlocked.Increment(ref accepted);}));var snapshot=All(s);Assert.IsTrue(snapshot.Points.Count<=37);Assert.IsTrue(snapshot.Points.Zip(snapshot.Points.Skip(1)).All(pair=>pair.First.Timestamp<pair.Second.Timestamp&&pair.First.Sequence<pair.Second.Sequence));Assert.AreEqual((long)accepted,snapshot.Revision);Assert.AreEqual(Start.AddMilliseconds(9999),snapshot.Points.Last().Timestamp);Assert.AreEqual((long)accepted-snapshot.Points.Count,snapshot.EvictedCount);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>plot.OmittedValueCount</c>，期望结果为 <c>10000-plot.Vertices.Count</c>。
    /// <para>Checks that Trend Decimation Preserves Global Extrema Endpoints And Budget by comparing <c>plot.OmittedValueCount</c> with <c>10000-plot.Vertices.Count</c>.</para>
    /// </summary>
    [TestMethod] public void TrendDecimationPreservesGlobalExtremaEndpointsAndBudget(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<10000;i++)s.Write("wave",Start.AddMilliseconds(i),i==4999?-1000:i==5000?1000:Math.Sin(i));var snapshot=All(s);var plot=DfuiTrendPlot.Build(snapshot,64);Assert.IsTrue(plot.Vertices.Count<=64);Assert.AreEqual(-1000d,plot.Minimum);Assert.AreEqual(1000d,plot.Maximum);Assert.IsTrue(plot.Vertices.Any(v=>v.Point.Value==-1000)&&plot.Vertices.Any(v=>v.Point.Value==1000));Assert.AreSame(snapshot.Points[0],plot.Vertices[0].Point);Assert.AreSame(snapshot.Points[^1],plot.Vertices[^1].Point);Assert.AreEqual(10000,plot.ValidPointCount);Assert.AreEqual(10000-plot.Vertices.Count,plot.OmittedValueCount);}
    /// <summary>
    /// 检查 Trend 场景结束时 <c>plot.Vertices.All(v=&gt;v.BreakBefore)</c> 为真。
    /// <para>Checks that Trend Decimation Never Bridges An Omitted Gap. The final condition <c>plot.Vertices.All(v=&gt;v.BreakBefore)</c> must be true.</para>
    /// </summary>
    [TestMethod] public void TrendDecimationNeverBridgesAnOmittedGap(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<1000;i++)s.Write("wave",Start.AddMilliseconds(i),i==500?null:i);var plot=DfuiTrendPlot.Build(All(s),4);Assert.AreEqual(1,plot.GapCount);Assert.IsTrue(plot.Vertices.Count<=4);Assert.IsTrue(plot.Vertices.All(v=>v.BreakBefore));}
    /// <summary>
    /// 验证 TrendTests 的场景 TrendConstantAndExtremeCoordinatesStayFinite，核对触发条件和可观察结果。
    /// <para>Checks that trend Constant And Extreme Coordinates Stay Finite.</para>
    /// </summary>
    [TestMethod] public void TrendConstantAndExtremeCoordinatesStayFinite(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,-double.MaxValue);s.Write("wave",Start.AddSeconds(1),double.MaxValue);s.Write("wave",Start.AddSeconds(2),0);var plot=DfuiTrendPlot.Build(All(s));Assert.IsTrue(plot.Vertices.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y)&&v.X is >=0 and <=1&&v.Y is >=0 and <=1));s.Write("cycle",Start,0);Assert.AreEqual(.5,DfuiTrendPlot.Build(s.ReadRecent("cycle",TimeSpan.FromSeconds(1))).Vertices.Single().Y);s.Write("pressure",Start,null);Assert.IsNull(DfuiTrendPlot.Build(s.ReadRecent("pressure",TimeSpan.FromSeconds(1))).Minimum);}
    /// <summary>
    /// 验证 TrendTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Trend Invalid Query And Geometry Budgets Are Rejected by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod] public void TrendInvalidQueryAndGeometryBudgetsAreRejected(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>s.Read("wave",Start,Start));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>s.ReadRecent("wave",TimeSpan.Zero));Assert.ThrowsExactly<KeyNotFoundException>(()=>s.ReadRecent("unknown",TimeSpan.FromSeconds(1)));Assert.ThrowsExactly<ArgumentOutOfRangeException>(()=>DfuiTrendPlot.Build(All(s),3));}
    /// <summary>
    /// 在 Trend 场景下核对 <c>vm.Snapshot!.Points.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Trend Projection Pause Freezes Selection And Resume Clears Eviction by comparing <c>vm.Snapshot!.Points.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod] public void TrendProjectionPauseFreezesSelectionAndResumeClearsEviction(){using var p=Build(2);var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);var vm=new TrendGalleryViewModel(s);vm.Selected=vm.Snapshot!.Points[0];var old=vm.Snapshot;vm.IsPaused=true;s.Write("wave",Start.AddSeconds(1),2);s.Write("wave",Start.AddSeconds(2),3);vm.Refresh();Assert.AreSame(old,vm.Snapshot);Assert.IsNotNull(vm.Selected);vm.IsPaused=false;Assert.IsNull(vm.Selected);Assert.AreEqual(2,vm.Snapshot!.Points.Count);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>vm.Snapshot!.Points.Count</c>，期望结果为 <c>200</c>。
    /// <para>Checks that Trend Explicit Window Selection Queries Even While Paused by comparing <c>vm.Snapshot!.Points.Count</c> with <c>200</c>.</para>
    /// </summary>
    [TestMethod] public void TrendExplicitWindowSelectionQueriesEvenWhilePaused(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<200;i++)s.Write("wave",Start.AddSeconds(i),i);var vm=new TrendGalleryViewModel(s);Assert.AreEqual(200,vm.Snapshot!.Points.Count);vm.IsPaused=true;vm.WindowSelection=0;Assert.AreEqual(61,vm.Snapshot!.Points.Count);Assert.IsTrue(vm.IsPaused);vm.WindowSelection=2;Assert.AreEqual(200,vm.Snapshot!.Points.Count);}
    /// <summary>
    /// 验证 TrendTests 的场景 TrendChannelSwitchClearsOldSelectionAndCarriesUnit，核对触发条件和可观察结果。
    /// <para>Checks that trend Channel Switch Clears Old Selection And Carries Unit.</para>
    /// </summary>
    [TestMethod] public void TrendChannelSwitchClearsOldSelectionAndCarriesUnit(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);s.Write("pressure",Start,2);var vm=new TrendGalleryViewModel(s);vm.Selected=vm.Snapshot!.Points[0];vm.SeriesSelection=2;Assert.IsNull(vm.Selected);Assert.AreEqual("pressure",vm.Snapshot!.Definition.Key);Assert.AreEqual("MPa",vm.Snapshot.Definition.Unit);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>vm.Snapshot!.Points.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Trend Inactive Projection Ignores Delivery And Unchanged Snapshots Keep Identity by comparing <c>vm.Snapshot!.Points.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod] public void TrendInactiveProjectionIgnoresDeliveryAndUnchangedSnapshotsKeepIdentity(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);var vm=new TrendGalleryViewModel(s);var old=vm.Snapshot;vm.Refresh();Assert.AreSame(old,vm.Snapshot);vm.Deactivate(null!);s.Write("wave",Start.AddSeconds(1),2);vm.Refresh();Assert.AreSame(old,vm.Snapshot);vm.Activate(null!);Assert.AreEqual(2,vm.Snapshot!.Points.Count);}
    /// <summary>
    /// 在 Trend 场景下核对 <c>vm.Snapshot!.Points.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Trend Render Budget And Selection Clear Never Change Raw Samples by comparing <c>vm.Snapshot!.Points.Count</c> with <c>1</c>.</para>
    /// </summary>
    [TestMethod] public void TrendRenderBudgetAndSelectionClearNeverChangeRawSamples(){using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();s.Write("wave",Start,1);var vm=new TrendGalleryViewModel(s);var snapshot=vm.Snapshot;vm.Selected=snapshot!.Points[0];vm.PlotSelection=0;Assert.AreEqual(64,vm.MaximumPlotPoints);Assert.AreSame(snapshot,vm.Snapshot);vm.ClearSelectionCommand.Execute(null);Assert.IsNull(vm.Selected);Assert.AreEqual(1,vm.Snapshot!.Points.Count);}
    /// <summary>
    /// 检查 Trend 场景结束时 <c>vm.IsPaused</c> 为真。
    /// <para>Checks that Trend Paused Inactive Explicit Selections Apply On Return Without Unfreezing. The final condition <c>vm.IsPaused</c> must be true.</para>
    /// </summary>
    [TestMethod] public void TrendPausedInactiveExplicitSelectionsApplyOnReturnWithoutUnfreezing()
    {using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();for(int i=0;i<200;i++)s.Write("wave",Start.AddSeconds(i),i);s.Write("pressure",Start,2);var vm=new TrendGalleryViewModel(s);vm.IsPaused=true;var frozen=vm.Snapshot;vm.Deactivate(null!);s.Write("wave",Start.AddSeconds(200),200);vm.Activate(null!);Assert.AreSame(frozen,vm.Snapshot);vm.Deactivate(null!);vm.WindowSelection=0;vm.Activate(null!);Assert.AreEqual(61,vm.Snapshot!.Points.Count);Assert.IsTrue(vm.IsPaused);vm.Deactivate(null!);vm.SeriesSelection=2;vm.Activate(null!);Assert.AreEqual("pressure",vm.Snapshot!.Definition.Key);Assert.IsTrue(vm.IsPaused);}
    /// <summary>
    /// 验证 TrendTests 的场景 TrendOddBudgetsAndMaximumTimestampRemainBounded，核对触发条件和可观察结果。
    /// <para>Checks that trend Odd Budgets And Maximum Timestamp Remain Bounded.</para>
    /// </summary>
    [TestMethod] public void TrendOddBudgetsAndMaximumTimestampRemainBounded()
    {using var p=Build();var s=p.GetRequiredService<IDfuiTrendStore>();var end=DateTimeOffset.MaxValue;for(int i=0;i<1000;i++)s.Write("wave",end.AddMilliseconds(i-999),i%101==0?null:i==500?double.MaxValue:Math.BitDecrement(double.MaxValue));var snapshot=s.ReadRecent("wave",TimeSpan.FromMinutes(1));foreach(int budget in new[]{5,63,1023}){var plot=DfuiTrendPlot.Build(snapshot,budget);Assert.IsTrue(plot.Vertices.Count<=budget);Assert.IsTrue(plot.Vertices.All(v=>double.IsFinite(v.X)&&double.IsFinite(v.Y)&&v.X is >=0 and <=1&&v.Y is >=0 and <=1));}}
}
