// ============================================================================
// 文件名称 / File Name   : ParameterTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 验证固定只读参数与可写草稿 / Check fixed read-only parameters and writable drafts
// 功能说明 / Description : 验证 Parameter 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Parameter.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对参数编辑、校验与提交。
//                          Checks parameter editing, validation and submission using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 Parameter 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Parameter.</para>
/// </summary>
[TestClass]
public sealed class ParameterTests
{
    private static readonly DfuiParameterDefinition[] Definitions = [
        new("cycle","Cycle",DfuiParameterKind.Integer,"s",1,3600,1),
        new("pressure","Pressure",DfuiParameterKind.Decimal,"MPa",0,1.60m,.01m),
        new("enabled","Enabled",DfuiParameterKind.Boolean),
        new("mode","Mode",DfuiParameterKind.Choice,options:[new("manual","Manual"),new("auto","Auto")]),
        new("serial","Serial",DfuiParameterKind.Text,isReadOnly:true,readOnlyReason:"Factory identity")];
    private static DfuiParameterSnapshot Snapshot(long revision=1,string device="A") => new(device,revision,Definitions,new Dictionary<string,DfuiParameterValue>{["cycle"]=DfuiParameterValue.Number(30),["pressure"]=DfuiParameterValue.Number(.50m),["enabled"]=DfuiParameterValue.Boolean(true),["mode"]=DfuiParameterValue.Choice("manual"),["serial"]=DfuiParameterValue.Text("SIM-A")});
    private sealed class Adapter : IDfuiParameterAdapter
    {
        /// <summary>
        /// 记录 Adapter 场景中的 Source，用于核对预期和实际行为。
        /// <para>Captures source for comparing expected and observed behavior in Adapter.</para>
        /// </summary>
        public DfuiParameterSnapshot Source=Snapshot();
        /// <summary>
        /// 记录 Adapter 场景中的 Reader，用于核对预期和实际行为。
        /// <para>Captures reader for comparing expected and observed behavior in Adapter.</para>
        /// </summary>
        public Func<CancellationToken,Task<DfuiParameterSnapshot>>? Reader;
        /// <summary>
        /// 记录 Adapter 场景中的 Writer，用于核对预期和实际行为。
        /// <para>Captures writer for comparing expected and observed behavior in Adapter.</para>
        /// </summary>
        public Func<DfuiParameterWriteRequest,CancellationToken,Task<DfuiParameterWriteResult>>? Writer;
        /// <summary>
        /// 记录 Adapter 场景中的 Writes，用于核对预期和实际行为。
        /// <para>Captures writes for comparing expected and observed behavior in Adapter.</para>
        /// </summary>
        public List<DfuiParameterWriteRequest> Writes=[];
        /// <summary>
        /// 记录 Adapter 场景中的 Reads，用于核对预期和实际行为。
        /// <para>Captures reads for comparing expected and observed behavior in Adapter.</para>
        /// </summary>
        public int Reads;
        /// <inheritdoc />
        /// <remarks>
        /// 在 Adapter 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in Adapter within the supplied test conditions.</para>
        /// </remarks>
        public Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken token){Reads++;return Reader?.Invoke(token)??Task.FromResult(Source);}
        /// <inheritdoc />
        /// <remarks>
        /// 在 Adapter 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in Adapter within the supplied test conditions.</para>
        /// </remarks>
        public Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request,CancellationToken token)
        {
            Writes.Add(request);if(Writer is not null)return Writer(request,token);
            if(request.ExpectedRevision!=Source.Revision)return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Conflict));
            var values=Source.Values.ToDictionary(x=>x.Key,x=>x.Value);
            foreach(var change in request.Changes){var d=Source.Definitions.SingleOrDefault(d=>d.Key==change.Key);if(d is null||d.IsReadOnly||d.Validate(change.Value).Length!=0)return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Rejected));values[change.Key]=change.Value;}
            Source=new(Source.DeviceId,Source.Revision+1,Source.Definitions,values);return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,Source));
        }
    }
    private static DfuiParameterEditSession Session(Adapter a,Func<bool>? canWrite=null)=>new(a,"A",canWrite??(()=>true),()=>"ENG-02");
    private static DfuiParameterDraft Row(DfuiParameterEditSession s,string key)=>s.Rows.Single(r=>r.Definition.Key==key);
    /// <summary>
    /// 固定点数可读取，不提示输入范围。权限切换后也不能修改定义级只读值。
    /// <para>A fixed count shows no editing range. Restored permissions must leave immutable rows locked.</para>
    /// </summary>
    /// <returns>在模拟设备完成读取和保存后核对变更集。 / Completes after checking the simulated read and saved changes.</returns>
    [TestMethod]
    public async Task ParameterReadOnlyCountRetainsValueAndReasonWithoutEditingHints()
    {
        var count = new DfuiParameterDefinition("points", "Points", DfuiParameterKind.Integer,
            minimum: 2, maximum: 2, step: 1, isReadOnly: true, readOnlyReason: "Profile");
        var adapter = new Adapter
        {
            Source = new DfuiParameterSnapshot("A", 1, [count, Definitions[0]],
                new Dictionary<string, DfuiParameterValue>
                {
                    ["points"] = DfuiParameterValue.Number(2),
                    [Definitions[0].Key] = DfuiParameterValue.Number(30)
                })
        };
        bool allowed = false;
        using var session = Session(adapter, () => allowed);
        await session.ReadAsync();
        var fixedCount = Row(session, "points");
        Assert.IsTrue(fixedCount.IsTextReadOnly);
        Assert.IsFalse(fixedCount.Description.Contains("2", StringComparison.Ordinal));
        StringAssert.Contains(fixedCount.Description, "Profile");
        var cycle = Row(session, Definitions[0].Key);
        StringAssert.Contains(cycle.Description, Definitions[0].Unit);
        StringAssert.Contains(cycle.Description, "3600");
        allowed = true;
        session.RefreshAccess();
        Assert.IsFalse(cycle.IsTextReadOnly);
        Assert.IsTrue(fixedCount.IsTextReadOnly);
        Assert.ThrowsExactly<InvalidOperationException>(() => fixedCount.Text = "2");
        Assert.ThrowsExactly<InvalidOperationException>(() => fixedCount.Text = "3");
        Assert.AreEqual("2", fixedCount.Text);
        Assert.IsFalse(session.IsDirty);
        cycle.Text = "31";
        await session.SaveAsync();
        Assert.AreEqual(1, adapter.Writes.Count);
        CollectionAssert.AreEqual(new[] { cycle.Definition.Key }, adapter.Writes[0].Changes.Keys.ToArray());
        Assert.AreEqual("2", Row(session, "points").Text);
    }

    /// <summary>
    /// 验证 ParameterTests 的场景 ParameterTypesBoundsStepsAndChoicesAreValidated，核对触发条件和可观察结果。
    /// <para>Checks that parameter Types Bounds Steps And Choices Are Validated.</para>
    /// </summary>
    [TestMethod] public void ParameterTypesBoundsStepsAndChoicesAreValidated()
    {Assert.AreEqual("",Definitions[1].Validate(DfuiParameterValue.Number(1.60m)));Assert.AreNotEqual("",Definitions[0].Validate(DfuiParameterValue.Number(1.1m)));Assert.AreNotEqual("",Definitions[1].Validate(DfuiParameterValue.Number(.001m)));Assert.AreNotEqual("",Definitions[3].Validate(DfuiParameterValue.Choice("AUTO")));Assert.AreNotEqual("",Definitions[2].Validate(DfuiParameterValue.Text("True")));}
    /// <summary>
    /// 验证 ParameterTests 的场景 ParameterExtremeDecimalStepValidationNeverOverflows，核对触发条件和可观察结果。
    /// <para>Checks that parameter Extreme Decimal Step Validation Never Overflows.</para>
    /// </summary>
    [TestMethod] public void ParameterExtremeDecimalStepValidationNeverOverflows()
    {var d=new DfuiParameterDefinition("n","N",DfuiParameterKind.Decimal,minimum:decimal.MinValue,maximum:decimal.MaxValue,step:decimal.MaxValue);Assert.AreEqual("",d.Validate(DfuiParameterValue.Number(decimal.MaxValue)));Assert.AreNotEqual("",d.Validate(DfuiParameterValue.Number(1)));}
    /// <summary>
    /// 验证 ParameterTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Parameter Catalog And Snapshot Reject Malformed Data by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod] public void ParameterCatalogAndSnapshotRejectMalformedData()
    {Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterDefinition("x","X",DfuiParameterKind.Integer,minimum:0,maximum:10,step:.5m));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterDefinition("x","X",DfuiParameterKind.Choice,options:[new("a","A"),new("a","B")]));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterSnapshot("A",1,[Definitions[0],Definitions[0]],Snapshot().Values));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterSnapshot("A",1,Definitions,new Dictionary<string,DfuiParameterValue>()));}
    /// <summary>
    /// 验证 ParameterTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Parameter Snapshots And Write Payloads Copy Their Inputs by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod] public void ParameterSnapshotsAndWritePayloadsCopyTheirInputs()
    {var old=Snapshot();Assert.ThrowsExactly<NotSupportedException>(()=>((IDictionary<string,DfuiParameterValue>)old.Values).Clear());var changes=new Dictionary<string,DfuiParameterValue>{{"cycle",DfuiParameterValue.Number(31)}};var request=new DfuiParameterWriteRequest("A",1,Guid.NewGuid(),"E",changes);changes.Clear();Assert.AreEqual(1,request.Changes.Count);Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied));}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.IsDirty</c> 为假。
    /// <para>Checks that Parameter Save Sends Only Dirty Typed Values And Advances Baseline. The final condition <c>s.IsDirty</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterSaveSendsOnlyDirtyTypedValuesAndAdvancesBaseline()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"pressure").Text="1.23";await s.SaveAsync();var w=a.Writes.Single();Assert.AreEqual(1,w.ExpectedRevision);Assert.AreEqual("ENG-02",w.Actor);Assert.AreNotEqual(Guid.Empty,w.OperationId);Assert.AreEqual(1,w.Changes.Count);Assert.AreEqual(1.23m,w.Changes["pressure"].NumericValue);Assert.AreEqual(2,s.Baseline!.Revision);Assert.IsFalse(s.IsDirty);}
    /// <summary>
    /// 验证 ParameterTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Parameter Invalid Draft Never Reaches Adapter by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterInvalidDraftNeverReachesAdapter()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();foreach(string value in new[]{"NaN","Infinity","1e2","1.001","2.00"}){Row(s,"pressure").Text=value;await s.SaveAsync();Assert.AreEqual(1,s.Errors.Count);Assert.IsTrue(s.HasErrors);}Assert.AreEqual(0,a.Writes.Count);Assert.ThrowsExactly<InvalidOperationException>(()=>Row(s,"serial").Text="other");}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>broken.HasWriteAccess</c> 为假。
    /// <para>Checks that Parameter Read Only Permission Fails Closed And Can Refresh. The final condition <c>broken.HasWriteAccess</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ParameterReadOnlyPermissionFailsClosedAndCanRefresh 所要求的操作。 / The current state prevents completion of parameter read only permission fails closed and can refresh.</exception>
    [TestMethod] public async Task ParameterReadOnlyPermissionFailsClosedAndCanRefresh()
    {var a=new Adapter();bool allow=false;using var s=Session(a,()=>allow);await s.ReadAsync();Assert.IsFalse(Row(s,"cycle").CanEdit);Row(s,"cycle").Text="33";await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);allow=true;s.RefreshAccess();Assert.IsTrue(s.CanSave&&Row(s,"cycle").CanEdit);allow=false;s.RefreshAccess();await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);using var broken=Session(a,()=>throw new InvalidOperationException());Assert.IsFalse(broken.HasWriteAccess);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.IsDirty||s.NeedsReadback</c> 为假。
    /// <para>Checks that Parameter Conflict Preserves Draft And Requires Explicit Readback. The final condition <c>s.IsDirty||s.NeedsReadback</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterConflictPreservesDraftAndRequiresExplicitReadback()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="42";a.Source=Snapshot(2);await s.SaveAsync();Assert.AreEqual(DfuiParameterEditState.Conflict,s.State);Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.AreEqual(1,s.Baseline!.Revision);await s.ReadAsync();Assert.AreEqual("42",Row(s,"cycle").Text);Assert.AreEqual(1,a.Reads);await s.ReadAsync(true);Assert.AreEqual(2,s.Baseline!.Revision);Assert.IsFalse(s.IsDirty||s.NeedsReadback);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.Baseline!.Revision</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Parameter Known Rejection Retains Retryable Draft by comparing <c>s.Baseline!.Revision</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterKnownRejectionRetainsRetryableDraft()
    {var a=new Adapter{Writer=(r,t)=>Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Rejected,message:"maintenance"))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.IsDirty&&s.CanSave);Assert.IsFalse(s.NeedsReadback);Assert.AreEqual(1,s.Baseline!.Revision);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.NeedsReadback</c> 为真。
    /// <para>Checks that Parameter Write Exception Is Unconfirmed Rather Than Safe Retry. The final condition <c>s.NeedsReadback</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.IOException">当前状态无法完成 ParameterWriteExceptionIsUnconfirmedRatherThanSafeRetry 所要求的操作。 / The current state prevents completion of parameter write exception is unconfirmed rather than safe retry.</exception>
    [TestMethod] public async Task ParameterWriteExceptionIsUnconfirmedRatherThanSafeRetry()
    {var a=new Adapter{Writer=(r,t)=>throw new IOException("lost reply")};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.IsFalse(s.CanSave);Assert.AreEqual(DfuiParameterEditState.Unconfirmed,s.State);s.ResetDraft();Assert.IsTrue(s.NeedsReadback);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.NeedsReadback</c> 为假。
    /// <para>Checks that Parameter Canceled Pending Write Blocks Read And Second Write Until Settlement. The final condition <c>s.NeedsReadback</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterCanceledPendingWriteBlocksReadAndSecondWriteUntilSettlement()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();CancellationToken token=default;var a=new Adapter{Writer=(r,t)=>{token=t;return pending.Task;}};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();s.CancelPending();Assert.IsTrue(token.IsCancellationRequested&&s.IsBusy&&s.NeedsReadback);await s.ReadAsync(true);await s.SaveAsync();Assert.AreEqual(1,a.Reads);Assert.AreEqual(1,a.Writes.Count);pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.AreEqual(1,s.Baseline!.Revision);Assert.AreEqual("40",Row(s,"cycle").Text);Assert.IsFalse(s.IsBusy||s.CanSave);await s.ReadAsync(true);Assert.IsFalse(s.NeedsReadback);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.CanSave</c> 为真。
    /// <para>Checks that Parameter Duplicate Submit Dispatches One Write. The final condition <c>s.CanSave</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterDuplicateSubmitDispatchesOneWrite()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var one=s.SaveAsync();await s.SaveAsync();Assert.AreEqual(1,a.Writes.Count);pending.SetResult(new(DfuiParameterWriteStatus.Rejected));await one;Assert.IsTrue(s.CanSave);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.NeedsReadback</c> 为真。
    /// <para>Checks that Parameter Late Confirmation Cannot Overwrite Newer Draft. The final condition <c>s.NeedsReadback</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterLateConfirmationCannotOverwriteNewerDraft()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();Row(s,"cycle").Text="41";pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.AreEqual("41",Row(s,"cycle").Text);Assert.AreEqual(1,s.Baseline!.Revision);Assert.IsTrue(s.NeedsReadback);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.Baseline!.Revision</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Parameter Leaving During Write Preserves Unconfirmed State On Return by comparing <c>s.Baseline!.Revision</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterLeavingDuringWritePreservesUnconfirmedStateOnReturn()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();s.SetActive(false);s.SetActive(true);Assert.IsTrue(s.IsBusy&&!s.CanRead);pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.IsTrue(s.NeedsReadback);Assert.AreEqual(1,s.Baseline!.Revision);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.State</c>，期望结果为 <c>DfuiParameterEditState.Error</c>。
    /// <para>Checks that Parameter Canceled Read And Old Device Response Do Not Replace State by comparing <c>s.State</c> with <c>DfuiParameterEditState.Error</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterCanceledReadAndOldDeviceResponseDoNotReplaceState()
    {var pending=new TaskCompletionSource<DfuiParameterSnapshot>();var a=new Adapter{Reader=t=>pending.Task};using var s=Session(a);var read=s.ReadAsync();s.CancelPending();pending.SetResult(Snapshot());await read;Assert.IsNull(s.Baseline);a.Reader=t=>Task.FromResult(Snapshot(device:"B"));await s.ReadAsync();Assert.IsNull(s.Baseline);Assert.AreEqual(DfuiParameterEditState.Error,s.State);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.State</c>，期望结果为 <c>DfuiParameterEditState.Error</c>。
    /// <para>Checks that Parameter Old Readback Cannot Regress Confirmed Revision by comparing <c>s.State</c> with <c>DfuiParameterEditState.Error</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterOldReadbackCannotRegressConfirmedRevision()
    {var a=new Adapter{Source=Snapshot(3)};using var s=Session(a);await s.ReadAsync();a.Source=Snapshot(2);await s.ReadAsync(true);Assert.AreEqual(3,s.Baseline!.Revision);Assert.AreEqual(DfuiParameterEditState.Error,s.State);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.IsDirty</c> 为假。
    /// <para>Checks that Parameter Authoritative Normalized Values Replace Submitted Draft Only After Confirmation. The final condition <c>s.IsDirty</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAuthoritativeNormalizedValuesReplaceSubmittedDraftOnlyAfterConfirmation()
    {var a=new Adapter();a.Writer=(r,t)=>{var values=Snapshot().Values.ToDictionary(x=>x.Key,x=>x.Value);values["pressure"]=DfuiParameterValue.Number(1.20m);return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,new("A",2,Definitions,values)));};using var s=Session(a);await s.ReadAsync();Row(s,"pressure").Text="1.23";await s.SaveAsync();Assert.AreEqual("1.2",Row(s,"pressure").Text);Assert.IsFalse(s.IsDirty);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.Baseline!.Revision</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Parameter Malformed Applied And Partial Outcomes Require Readback by comparing <c>s.Baseline!.Revision</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterMalformedAppliedAndPartialOutcomesRequireReadback()
    {foreach(bool malformed in new[]{true,false}){var a=new Adapter{Writer=(r,t)=>Task.FromResult(malformed?new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,Snapshot()):new DfuiParameterWriteResult(DfuiParameterWriteStatus.Indeterminate,message:"partial"))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="50";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty&&!s.CanSave);Assert.AreEqual(1,s.Baseline!.Revision);}}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.CanRead||s.CanSave</c> 为假。
    /// <para>Checks that Parameter Dispose Rejects Late Reply Without Waiting For Adapter. The final condition <c>s.CanRead||s.CanSave</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterDisposeRejectsLateReplyWithoutWaitingForAdapter()
    {var pending=new TaskCompletionSource<DfuiParameterSnapshot>();var a=new Adapter{Reader=t=>pending.Task};var s=Session(a);var read=s.ReadAsync();s.Dispose();pending.SetException(new IOException("late failure"));await read;Assert.IsNull(s.Baseline);Assert.IsFalse(s.CanRead||s.CanSave);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.IsDirty||s.HasErrors</c> 为假。
    /// <para>Checks that Parameter Boolean Choice And Reset Keep Typed Device Baseline. The final condition <c>s.IsDirty||s.HasErrors</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterBooleanChoiceAndResetKeepTypedDeviceBaseline()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"enabled").BooleanValue=false;Row(s,"mode").ChoiceKey="auto";await s.SaveAsync();Assert.AreEqual(false,a.Writes.Single().Changes["enabled"].BooleanValue);Assert.AreEqual("auto",s.Baseline!.Values["mode"].TextValue);Row(s,"mode").ChoiceKey="invalid";await s.SaveAsync();Assert.AreEqual(1,s.Errors.Count);s.ResetDraft();Assert.AreEqual("auto",Row(s,"mode").ChoiceKey);Assert.IsFalse(s.IsDirty||s.HasErrors);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>value!.NumericValue</c>，期望结果为 <c>n</c>。
    /// <para>Checks that Parameter Small And Extreme Decimal Drafts Round Trip Without Exponents by comparing <c>value!.NumericValue</c> with <c>n</c>.</para>
    /// </summary>
    [TestMethod] public void ParameterSmallAndExtremeDecimalDraftsRoundTripWithoutExponents()
    {foreach(decimal n in new[]{.0000001m,.0000000000000000000000000001m,-.0000001m,decimal.MinValue,decimal.MaxValue}){var d=new DfuiParameterDefinition("n","N",DfuiParameterKind.Decimal,minimum:decimal.MinValue,maximum:decimal.MaxValue,step:.0000000000000000000000000001m);var row=new DfuiParameterDraft(d,DfuiParameterValue.Number(n));Assert.IsFalse(row.Text.Contains('E'));Assert.IsTrue(row.TryGetValue(out var value,out _));Assert.AreEqual(n,value!.NumericValue);}}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.IsDirty</c> 为真。
    /// <para>Checks that Parameter Saving Notification Cancellation Prevents Initial Dispatch. The final condition <c>s.IsDirty</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterSavingNotificationCancellationPreventsInitialDispatch()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)s.CancelPending();};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback||s.IsBusy);Assert.IsTrue(s.IsDirty);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.CanSave</c> 为真。
    /// <para>Checks that Parameter Saving Notification Deactivation Prevents Initial Dispatch. The final condition <c>s.CanSave</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterSavingNotificationDeactivationPreventsInitialDispatch()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)s.SetActive(false);};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback);s.SetActive(true);Assert.IsTrue(s.CanSave);}
    /// <summary>
    /// 检查 Parameter 场景结束时 <c>s.NeedsReadback||s.CanSave</c> 为假。
    /// <para>Checks that Parameter Saving Notification Permission Revocation Prevents Initial Dispatch. The final condition <c>s.NeedsReadback||s.CanSave</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterSavingNotificationPermissionRevocationPreventsInitialDispatch()
    {var a=new Adapter();bool allow=true;using var s=Session(a,()=>allow);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)allow=false;};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback||s.CanSave);}
    /// <summary>
    /// 在 Parameter 场景下核对 <c>s.Baseline!.Revision</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Parameter Applied Confirmation Must Contain Submitted Field Kinds And Units by comparing <c>s.Baseline!.Revision</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAppliedConfirmationMustContainSubmittedFieldKindsAndUnits()
    {var a=new Adapter{Writer=(r,t)=>Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,new("A",2,[new("other","Other",DfuiParameterKind.Boolean)],new Dictionary<string,DfuiParameterValue>{{"other",DfuiParameterValue.Boolean(true)}})))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.AreEqual(1,s.Baseline!.Revision);}
    /// <summary>
    /// 验证 ParameterTests 的场景 ParameterSameRevisionCannotChangeValuesOrSemanticSchema，核对触发条件和可观察结果。
    /// <para>Checks that parameter Same Revision Cannot Change Values Or Semantic Schema.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterSameRevisionCannotChangeValuesOrSemanticSchema()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();var values=Snapshot().Values.ToDictionary(x=>x.Key,x=>x.Value);values["cycle"]=DfuiParameterValue.Number(50);a.Source=new("A",1,Definitions,values);await s.ReadAsync(true);Assert.AreEqual(DfuiParameterEditState.Error,s.State);Assert.AreEqual(30m,s.Baseline!.Values["cycle"].NumericValue);var definitions=Definitions.ToArray();definitions[0]=new("cycle","Cycle",DfuiParameterKind.Integer,"ms",1,3600,1);a.Source=new("A",1,definitions,Snapshot().Values);await s.ReadAsync(true);StringAssert.Contains(s.Status,"schema");}
}
