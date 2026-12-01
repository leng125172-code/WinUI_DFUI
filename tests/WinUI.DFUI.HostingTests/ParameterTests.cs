using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.HostingTests;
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
        public DfuiParameterSnapshot Source=Snapshot();
        public Func<CancellationToken,Task<DfuiParameterSnapshot>>? Reader;
        public Func<DfuiParameterWriteRequest,CancellationToken,Task<DfuiParameterWriteResult>>? Writer;
        public List<DfuiParameterWriteRequest> Writes=[];
        public int Reads;
        public Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken token){Reads++;return Reader?.Invoke(token)??Task.FromResult(Source);}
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
    [TestMethod] public void ParameterTypesBoundsStepsAndChoicesAreValidated()
    {Assert.AreEqual("",Definitions[1].Validate(DfuiParameterValue.Number(1.60m)));Assert.AreNotEqual("",Definitions[0].Validate(DfuiParameterValue.Number(1.1m)));Assert.AreNotEqual("",Definitions[1].Validate(DfuiParameterValue.Number(.001m)));Assert.AreNotEqual("",Definitions[3].Validate(DfuiParameterValue.Choice("AUTO")));Assert.AreNotEqual("",Definitions[2].Validate(DfuiParameterValue.Text("True")));}
    [TestMethod] public void ParameterExtremeDecimalStepValidationNeverOverflows()
    {var d=new DfuiParameterDefinition("n","N",DfuiParameterKind.Decimal,minimum:decimal.MinValue,maximum:decimal.MaxValue,step:decimal.MaxValue);Assert.AreEqual("",d.Validate(DfuiParameterValue.Number(decimal.MaxValue)));Assert.AreNotEqual("",d.Validate(DfuiParameterValue.Number(1)));}
    [TestMethod] public void ParameterCatalogAndSnapshotRejectMalformedData()
    {Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterDefinition("x","X",DfuiParameterKind.Integer,minimum:0,maximum:10,step:.5m));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterDefinition("x","X",DfuiParameterKind.Choice,options:[new("a","A"),new("a","B")]));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterSnapshot("A",1,[Definitions[0],Definitions[0]],Snapshot().Values));Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterSnapshot("A",1,Definitions,new Dictionary<string,DfuiParameterValue>()));}
    [TestMethod] public void ParameterSnapshotsAndWritePayloadsCopyTheirInputs()
    {var old=Snapshot();Assert.ThrowsExactly<NotSupportedException>(()=>((IDictionary<string,DfuiParameterValue>)old.Values).Clear());var changes=new Dictionary<string,DfuiParameterValue>{{"cycle",DfuiParameterValue.Number(31)}};var request=new DfuiParameterWriteRequest("A",1,Guid.NewGuid(),"E",changes);changes.Clear();Assert.AreEqual(1,request.Changes.Count);Assert.ThrowsExactly<ArgumentException>(()=>new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied));}
    [TestMethod] public async Task ParameterSaveSendsOnlyDirtyTypedValuesAndAdvancesBaseline()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"pressure").Text="1.23";await s.SaveAsync();var w=a.Writes.Single();Assert.AreEqual(1,w.ExpectedRevision);Assert.AreEqual("ENG-02",w.Actor);Assert.AreNotEqual(Guid.Empty,w.OperationId);Assert.AreEqual(1,w.Changes.Count);Assert.AreEqual(1.23m,w.Changes["pressure"].NumericValue);Assert.AreEqual(2,s.Baseline!.Revision);Assert.IsFalse(s.IsDirty);}
    [TestMethod] public async Task ParameterInvalidDraftNeverReachesAdapter()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();foreach(string value in new[]{"NaN","Infinity","1e2","1.001","2.00"}){Row(s,"pressure").Text=value;await s.SaveAsync();Assert.AreEqual(1,s.Errors.Count);Assert.IsTrue(s.HasErrors);}Assert.AreEqual(0,a.Writes.Count);Assert.ThrowsExactly<InvalidOperationException>(()=>Row(s,"serial").Text="other");}
    [TestMethod] public async Task ParameterReadOnlyPermissionFailsClosedAndCanRefresh()
    {var a=new Adapter();bool allow=false;using var s=Session(a,()=>allow);await s.ReadAsync();Assert.IsFalse(Row(s,"cycle").CanEdit);Row(s,"cycle").Text="33";await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);allow=true;s.RefreshAccess();Assert.IsTrue(s.CanSave&&Row(s,"cycle").CanEdit);allow=false;s.RefreshAccess();await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);using var broken=Session(a,()=>throw new InvalidOperationException());Assert.IsFalse(broken.HasWriteAccess);}
    [TestMethod] public async Task ParameterConflictPreservesDraftAndRequiresExplicitReadback()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="42";a.Source=Snapshot(2);await s.SaveAsync();Assert.AreEqual(DfuiParameterEditState.Conflict,s.State);Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.AreEqual(1,s.Baseline!.Revision);await s.ReadAsync();Assert.AreEqual("42",Row(s,"cycle").Text);Assert.AreEqual(1,a.Reads);await s.ReadAsync(true);Assert.AreEqual(2,s.Baseline!.Revision);Assert.IsFalse(s.IsDirty||s.NeedsReadback);}
    [TestMethod] public async Task ParameterKnownRejectionRetainsRetryableDraft()
    {var a=new Adapter{Writer=(r,t)=>Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Rejected,message:"maintenance"))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.IsDirty&&s.CanSave);Assert.IsFalse(s.NeedsReadback);Assert.AreEqual(1,s.Baseline!.Revision);}
    [TestMethod] public async Task ParameterWriteExceptionIsUnconfirmedRatherThanSafeRetry()
    {var a=new Adapter{Writer=(r,t)=>throw new IOException("lost reply")};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.IsFalse(s.CanSave);Assert.AreEqual(DfuiParameterEditState.Unconfirmed,s.State);s.ResetDraft();Assert.IsTrue(s.NeedsReadback);}
    [TestMethod] public async Task ParameterCanceledPendingWriteBlocksReadAndSecondWriteUntilSettlement()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();CancellationToken token=default;var a=new Adapter{Writer=(r,t)=>{token=t;return pending.Task;}};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();s.CancelPending();Assert.IsTrue(token.IsCancellationRequested&&s.IsBusy&&s.NeedsReadback);await s.ReadAsync(true);await s.SaveAsync();Assert.AreEqual(1,a.Reads);Assert.AreEqual(1,a.Writes.Count);pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.AreEqual(1,s.Baseline!.Revision);Assert.AreEqual("40",Row(s,"cycle").Text);Assert.IsFalse(s.IsBusy||s.CanSave);await s.ReadAsync(true);Assert.IsFalse(s.NeedsReadback);}
    [TestMethod] public async Task ParameterDuplicateSubmitDispatchesOneWrite()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var one=s.SaveAsync();await s.SaveAsync();Assert.AreEqual(1,a.Writes.Count);pending.SetResult(new(DfuiParameterWriteStatus.Rejected));await one;Assert.IsTrue(s.CanSave);}
    [TestMethod] public async Task ParameterLateConfirmationCannotOverwriteNewerDraft()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();Row(s,"cycle").Text="41";pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.AreEqual("41",Row(s,"cycle").Text);Assert.AreEqual(1,s.Baseline!.Revision);Assert.IsTrue(s.NeedsReadback);}
    [TestMethod] public async Task ParameterLeavingDuringWritePreservesUnconfirmedStateOnReturn()
    {var pending=new TaskCompletionSource<DfuiParameterWriteResult>();var a=new Adapter{Writer=(r,t)=>pending.Task};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";var write=s.SaveAsync();s.SetActive(false);s.SetActive(true);Assert.IsTrue(s.IsBusy&&!s.CanRead);pending.SetResult(new(DfuiParameterWriteStatus.Applied,Snapshot(2)));await write;Assert.IsTrue(s.NeedsReadback);Assert.AreEqual(1,s.Baseline!.Revision);}
    [TestMethod] public async Task ParameterCanceledReadAndOldDeviceResponseDoNotReplaceState()
    {var pending=new TaskCompletionSource<DfuiParameterSnapshot>();var a=new Adapter{Reader=t=>pending.Task};using var s=Session(a);var read=s.ReadAsync();s.CancelPending();pending.SetResult(Snapshot());await read;Assert.IsNull(s.Baseline);a.Reader=t=>Task.FromResult(Snapshot(device:"B"));await s.ReadAsync();Assert.IsNull(s.Baseline);Assert.AreEqual(DfuiParameterEditState.Error,s.State);}
    [TestMethod] public async Task ParameterOldReadbackCannotRegressConfirmedRevision()
    {var a=new Adapter{Source=Snapshot(3)};using var s=Session(a);await s.ReadAsync();a.Source=Snapshot(2);await s.ReadAsync(true);Assert.AreEqual(3,s.Baseline!.Revision);Assert.AreEqual(DfuiParameterEditState.Error,s.State);}
    [TestMethod] public async Task ParameterAuthoritativeNormalizedValuesReplaceSubmittedDraftOnlyAfterConfirmation()
    {var a=new Adapter();a.Writer=(r,t)=>{var values=Snapshot().Values.ToDictionary(x=>x.Key,x=>x.Value);values["pressure"]=DfuiParameterValue.Number(1.20m);return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,new("A",2,Definitions,values)));};using var s=Session(a);await s.ReadAsync();Row(s,"pressure").Text="1.23";await s.SaveAsync();Assert.AreEqual("1.2",Row(s,"pressure").Text);Assert.IsFalse(s.IsDirty);}
    [TestMethod] public async Task ParameterMalformedAppliedAndPartialOutcomesRequireReadback()
    {foreach(bool malformed in new[]{true,false}){var a=new Adapter{Writer=(r,t)=>Task.FromResult(malformed?new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,Snapshot()):new DfuiParameterWriteResult(DfuiParameterWriteStatus.Indeterminate,message:"partial"))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="50";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty&&!s.CanSave);Assert.AreEqual(1,s.Baseline!.Revision);}}
    [TestMethod] public async Task ParameterDisposeRejectsLateReplyWithoutWaitingForAdapter()
    {var pending=new TaskCompletionSource<DfuiParameterSnapshot>();var a=new Adapter{Reader=t=>pending.Task};var s=Session(a);var read=s.ReadAsync();s.Dispose();pending.SetException(new IOException("late failure"));await read;Assert.IsNull(s.Baseline);Assert.IsFalse(s.CanRead||s.CanSave);}
    [TestMethod] public async Task ParameterBooleanChoiceAndResetKeepTypedDeviceBaseline()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"enabled").BooleanValue=false;Row(s,"mode").ChoiceKey="auto";await s.SaveAsync();Assert.AreEqual(false,a.Writes.Single().Changes["enabled"].BooleanValue);Assert.AreEqual("auto",s.Baseline!.Values["mode"].TextValue);Row(s,"mode").ChoiceKey="invalid";await s.SaveAsync();Assert.AreEqual(1,s.Errors.Count);s.ResetDraft();Assert.AreEqual("auto",Row(s,"mode").ChoiceKey);Assert.IsFalse(s.IsDirty||s.HasErrors);}
    [TestMethod] public void ParameterSmallAndExtremeDecimalDraftsRoundTripWithoutExponents()
    {foreach(decimal n in new[]{.0000001m,.0000000000000000000000000001m,-.0000001m,decimal.MinValue,decimal.MaxValue}){var d=new DfuiParameterDefinition("n","N",DfuiParameterKind.Decimal,minimum:decimal.MinValue,maximum:decimal.MaxValue,step:.0000000000000000000000000001m);var row=new DfuiParameterDraft(d,DfuiParameterValue.Number(n));Assert.IsFalse(row.Text.Contains('E'));Assert.IsTrue(row.TryGetValue(out var value,out _));Assert.AreEqual(n,value!.NumericValue);}}
    [TestMethod] public async Task ParameterSavingNotificationCancellationPreventsInitialDispatch()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)s.CancelPending();};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback||s.IsBusy);Assert.IsTrue(s.IsDirty);}
    [TestMethod] public async Task ParameterSavingNotificationDeactivationPreventsInitialDispatch()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)s.SetActive(false);};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback);s.SetActive(true);Assert.IsTrue(s.CanSave);}
    [TestMethod] public async Task ParameterSavingNotificationPermissionRevocationPreventsInitialDispatch()
    {var a=new Adapter();bool allow=true;using var s=Session(a,()=>allow);await s.ReadAsync();Row(s,"cycle").Text="40";s.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(s.State)&&s.State==DfuiParameterEditState.Saving)allow=false;};await s.SaveAsync();Assert.AreEqual(0,a.Writes.Count);Assert.IsFalse(s.NeedsReadback||s.CanSave);}
    [TestMethod] public async Task ParameterAppliedConfirmationMustContainSubmittedFieldKindsAndUnits()
    {var a=new Adapter{Writer=(r,t)=>Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,new("A",2,[new("other","Other",DfuiParameterKind.Boolean)],new Dictionary<string,DfuiParameterValue>{{"other",DfuiParameterValue.Boolean(true)}})))};using var s=Session(a);await s.ReadAsync();Row(s,"cycle").Text="40";await s.SaveAsync();Assert.IsTrue(s.NeedsReadback&&s.IsDirty);Assert.AreEqual(1,s.Baseline!.Revision);}
    [TestMethod] public async Task ParameterSameRevisionCannotChangeValuesOrSemanticSchema()
    {var a=new Adapter();using var s=Session(a);await s.ReadAsync();var values=Snapshot().Values.ToDictionary(x=>x.Key,x=>x.Value);values["cycle"]=DfuiParameterValue.Number(50);a.Source=new("A",1,Definitions,values);await s.ReadAsync(true);Assert.AreEqual(DfuiParameterEditState.Error,s.State);Assert.AreEqual(30m,s.Baseline!.Values["cycle"].NumericValue);var definitions=Definitions.ToArray();definitions[0]=new("cycle","Cycle",DfuiParameterKind.Integer,"ms",1,3600,1);a.Source=new("A",1,definitions,Snapshot().Values);await s.ReadAsync(true);StringAssert.Contains(s.Status,"schema");}
}
