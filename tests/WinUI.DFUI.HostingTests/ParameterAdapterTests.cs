using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Parameters;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class ParameterAdapterTests
{
    private sealed class Access : IDfuiAuthService, IDfuiAuthorizationService
    {
        public DfuiUserSession? CurrentSession { get; set; } = new("ENG","Engineer",DfuiRole.Engineer,"Test",DateTimeOffset.UtcNow);
        public bool IsAuthenticated => CurrentSession is not null;
        public bool IsLocked { get; private set; }
        public bool HasRole(DfuiRole role) => !IsLocked && CurrentSession?.Role >= role;
        public bool IsAuthorized(DfuiRole requiredRole=DfuiRole.None,string? requiredPermission=null) => requiredPermission=="Parameters.Write" && HasRole(requiredRole);
        public event EventHandler<DfuiUserSession?>? SessionChanged { add { } remove { } }
        public event EventHandler<bool>? LockStateChanged { add { } remove { } }
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request,CancellationToken cancellationToken=default)=>Task.FromResult(DfuiLoginResult.Failure("Not a login fixture."));
        public void Lock()=>IsLocked=true;
        public void SignOut()=>CurrentSession=null;
    }
    private static DfuiParameterWriteRequest Write(long revision=1,string key="cycle.interval",DfuiParameterValue? value=null,string actor="ENG",string device="SIM-LINE-A")=>new(device,revision,Guid.NewGuid(),actor,new Dictionary<string,DfuiParameterValue>{{key,value??DfuiParameterValue.Number(40)}});
    [TestMethod] public async Task ParameterAdapterAtomicCasLetsOneConcurrentWriterCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var results=await Task.WhenAll(a.WriteAsync(Write(),default),a.WriteAsync(Write(value:DfuiParameterValue.Number(41)),default));Assert.AreEqual(1,results.Count(r=>r.Status==DfuiParameterWriteStatus.Applied));Assert.AreEqual(1,results.Count(r=>r.Status==DfuiParameterWriteStatus.Conflict));Assert.AreEqual(2,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    [TestMethod] public async Task ParameterAdapterRechecksPermissionAtActualCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var pending=a.WriteAsync(Write(),default);access.Lock();var result=await pending;Assert.AreEqual(DfuiParameterWriteStatus.Rejected,result.Status);Assert.AreEqual(1,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    [TestMethod] public async Task ParameterAdapterRejectsOperatorAndForgedActor()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(actor:"OTHER"),default)).Status);access.CurrentSession=access.CurrentSession! with{Role=DfuiRole.Operator};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(),default)).Status);Assert.IsFalse(a.SimulateExternalChange());}
    [TestMethod] public async Task ParameterAdapterValidatesUnknownReadonlyTypeAndBoundsWithoutPartialCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);foreach(var request in new[]{Write(key:"unknown"),Write(key:"serial.number",value:DfuiParameterValue.Text("forged")),Write(key:"pressure.target",value:DfuiParameterValue.Boolean(true)),Write(key:"pressure.target",value:DfuiParameterValue.Number(.001m))})Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(request,default)).Status);var changes=new Dictionary<string,DfuiParameterValue>{{"cycle.interval",DfuiParameterValue.Number(99)},{"unknown",DfuiParameterValue.Boolean(true)}};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(new("SIM-LINE-A",1,Guid.NewGuid(),"ENG",changes),default)).Status);var read=await a.ReadAsync("SIM-LINE-A",default);Assert.AreEqual(1,read.Revision);Assert.AreEqual(30m,read.Values["cycle.interval"].NumericValue);}
    [TestMethod] public async Task ParameterAdapterKnownRejectDoesNotApplyAndConsumesSimulationFlag()
    {var access=new Access();var a=new DemoParameterAdapter(access,access){RejectNextWrite=true};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(),default)).Status);Assert.IsFalse(a.RejectNextWrite);Assert.AreEqual(DfuiParameterWriteStatus.Applied,(await a.WriteAsync(Write(),default)).Status);}
    [TestMethod] public async Task ParameterAdapterLostConfirmationCanHaveAppliedAndReadbackReconciles()
    {var access=new Access();var a=new DemoParameterAdapter(access,access){LoseNextConfirmation=true};await Assert.ThrowsExactlyAsync<IOException>(()=>a.WriteAsync(Write(),default));var read=await a.ReadAsync("SIM-LINE-A",default);Assert.AreEqual(2,read.Revision);Assert.AreEqual(40m,read.Values["cycle.interval"].NumericValue);Assert.IsFalse(a.LoseNextConfirmation);}
    [TestMethod] public async Task ParameterAdapterCancellationBeforeCommitDoesNotMutateDevice()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);using var cancel=new CancellationTokenSource();var pending=a.WriteAsync(Write(),cancel.Token);cancel.Cancel();try{await pending;Assert.Fail("Expected cancellation");}catch(OperationCanceledException){}Assert.AreEqual(1,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    [TestMethod] public async Task ParameterAdapterRejectsAnotherDeviceAndReportsExternalRevisionConflict()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(device:"OTHER"),default)).Status);Assert.IsTrue(a.SimulateExternalChange());Assert.AreEqual(DfuiParameterWriteStatus.Conflict,(await a.WriteAsync(Write(),default)).Status);await Assert.ThrowsExactlyAsync<KeyNotFoundException>(()=>a.ReadAsync("OTHER",default));}
    [TestMethod] public async Task ParameterAdapterReadbackFencesPreviouslySubmittedWrite()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var write=a.WriteAsync(Write(),default);var read=a.ReadAsync("SIM-LINE-A",default);var snapshot=await read;Assert.AreEqual(DfuiParameterWriteStatus.Applied,(await write).Status);Assert.AreEqual(2,snapshot.Revision);Assert.AreEqual(40m,snapshot.Values["cycle.interval"].NumericValue);}
}
