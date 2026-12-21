// ============================================================================
// 文件名称 / File Name   : ParameterAdapterTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ParameterAdapter 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ParameterAdapter.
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
using WinUI.DFUI.Gallery.Samples.Parameters;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 ParameterAdapter 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ParameterAdapter.</para>
/// </summary>
[TestClass]
public sealed class ParameterAdapterTests
{
    private sealed class Access : IDfuiAuthService, IDfuiAuthorizationService
    {
        /// <summary>
        /// 记录 Access 场景中的 CurrentSession，用于核对预期和实际行为。
        /// <para>Captures current session for comparing expected and observed behavior in Access.</para>
        /// </summary>
        public DfuiUserSession? CurrentSession { get; set; } = new("ENG","Engineer",DfuiRole.Engineer,"Test",DateTimeOffset.UtcNow);
        /// <summary>
        /// 当前身份是否已通过认证，具体操作仍须授权。
        /// <para>Whether identity has been verified independently of authorization.</para>
        /// </summary>
        public bool IsAuthenticated => CurrentSession is not null;
        /// <summary>
        /// 当前交互受到锁定限制，恢复前须重新确认状态。
        /// <para>Interaction remains locked pending state verification.</para>
        /// </summary>
        public bool IsLocked { get; private set; }
        /// <summary>
        /// 在 Access 中核对 Has Role 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the has role scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="role">传给 HasRole 的 DfuiRole 输入。 / DfuiRole input to HasRole.</param>
        /// <returns>满足 HasRole 判定条件时为真。 / True when the has role condition holds.</returns>
        public bool HasRole(DfuiRole role) => !IsLocked && CurrentSession?.Role >= role;
        /// <summary>
        /// 在 Access 中核对 Is Authorized 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the is authorized scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="requiredRole">传给 HasRole 的 DfuiRole 输入。省略时为 <c>DfuiRole.None</c>。 / DfuiRole input to HasRole. Defaults to <c>DfuiRole.None</c>.</param>
        /// <param name="requiredPermission">传给 IsAuthorized 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsAuthorized. Defaults to <c>null</c>.</param>
        /// <returns>满足 IsAuthorized 判定条件时为真。 / True when the is authorized condition holds.</returns>
        public bool IsAuthorized(DfuiRole requiredRole=DfuiRole.None,string? requiredPermission=null) => requiredPermission=="Parameters.Write" && HasRole(requiredRole);
        /// <summary>
        /// 在 Access 的 Session Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Access subscribers of Session Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiUserSession?>? SessionChanged { add { } remove { } }
        /// <summary>
        /// 在 Access 的 Lock State Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Access subscribers of Lock State Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<bool>? LockStateChanged { add { } remove { } }
        /// <summary>
        /// 在 Access 中核对 Sign In 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign in scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 SignInAsync 的处理结果。 / Await for the result of sign in.</returns>
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request,CancellationToken cancellationToken=default)=>Task.FromResult(DfuiLoginResult.Failure("Not a login fixture."));
        /// <summary>
        /// 在 Access 中核对 Lock 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the lock scenario in Access within the supplied test conditions.</para>
        /// </summary>
        public void Lock()=>IsLocked=true;
        /// <summary>
        /// 在 Access 中核对 Sign Out 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign out scenario in Access within the supplied test conditions.</para>
        /// </summary>
        public void SignOut()=>CurrentSession=null;
    }
    private static DfuiParameterWriteRequest Write(long revision=1,string key="cycle.interval",DfuiParameterValue? value=null,string actor="ENG",string device="SIM-LINE-A")=>new(device,revision,Guid.NewGuid(),actor,new Dictionary<string,DfuiParameterValue>{{key,value??DfuiParameterValue.Number(40)}});
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterAtomicCasLetsOneConcurrentWriterCommit，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Atomic Cas Lets One Concurrent Writer Commit.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterAtomicCasLetsOneConcurrentWriterCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var results=await Task.WhenAll(a.WriteAsync(Write(),default),a.WriteAsync(Write(value:DfuiParameterValue.Number(41)),default));Assert.AreEqual(1,results.Count(r=>r.Status==DfuiParameterWriteStatus.Applied));Assert.AreEqual(1,results.Count(r=>r.Status==DfuiParameterWriteStatus.Conflict));Assert.AreEqual(2,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterRechecksPermissionAtActualCommit，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Rechecks Permission At Actual Commit.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterRechecksPermissionAtActualCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var pending=a.WriteAsync(Write(),default);access.Lock();var result=await pending;Assert.AreEqual(DfuiParameterWriteStatus.Rejected,result.Status);Assert.AreEqual(1,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    /// <summary>
    /// 检查 ParameterAdapter 场景结束时 <c>a.SimulateExternalChange()</c> 为假。
    /// <para>Checks that Parameter Adapter Rejects Operator And Forged Actor. The final condition <c>a.SimulateExternalChange()</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterRejectsOperatorAndForgedActor()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(actor:"OTHER"),default)).Status);access.CurrentSession=access.CurrentSession! with{Role=DfuiRole.Operator};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(),default)).Status);Assert.IsFalse(a.SimulateExternalChange());}
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterValidatesUnknownReadonlyTypeAndBoundsWithoutPartialCommit，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Validates Unknown Readonly Type And Bounds Without Partial Commit.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterValidatesUnknownReadonlyTypeAndBoundsWithoutPartialCommit()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);foreach(var request in new[]{Write(key:"unknown"),Write(key:"serial.number",value:DfuiParameterValue.Text("forged")),Write(key:"pressure.target",value:DfuiParameterValue.Boolean(true)),Write(key:"pressure.target",value:DfuiParameterValue.Number(.001m))})Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(request,default)).Status);var changes=new Dictionary<string,DfuiParameterValue>{{"cycle.interval",DfuiParameterValue.Number(99)},{"unknown",DfuiParameterValue.Boolean(true)}};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(new("SIM-LINE-A",1,Guid.NewGuid(),"ENG",changes),default)).Status);var read=await a.ReadAsync("SIM-LINE-A",default);Assert.AreEqual(1,read.Revision);Assert.AreEqual(30m,read.Values["cycle.interval"].NumericValue);}
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterKnownRejectDoesNotApplyAndConsumesSimulationFlag，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Known Reject Does Not Apply And Consumes Simulation Flag.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterKnownRejectDoesNotApplyAndConsumesSimulationFlag()
    {var access=new Access();var a=new DemoParameterAdapter(access,access){RejectNextWrite=true};Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(),default)).Status);Assert.IsFalse(a.RejectNextWrite);Assert.AreEqual(DfuiParameterWriteStatus.Applied,(await a.WriteAsync(Write(),default)).Status);}
    /// <summary>
    /// 检查 ParameterAdapter 场景结束时 <c>a.LoseNextConfirmation</c> 为假。
    /// <para>Checks that Parameter Adapter Lost Confirmation Can Have Applied And Readback Reconciles. The final condition <c>a.LoseNextConfirmation</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterLostConfirmationCanHaveAppliedAndReadbackReconciles()
    {var access=new Access();var a=new DemoParameterAdapter(access,access){LoseNextConfirmation=true};await Assert.ThrowsExactlyAsync<IOException>(()=>a.WriteAsync(Write(),default));var read=await a.ReadAsync("SIM-LINE-A",default);Assert.AreEqual(2,read.Revision);Assert.AreEqual(40m,read.Values["cycle.interval"].NumericValue);Assert.IsFalse(a.LoseNextConfirmation);}
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterCancellationBeforeCommitDoesNotMutateDevice，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Cancellation Before Commit Does Not Mutate Device.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterCancellationBeforeCommitDoesNotMutateDevice()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);using var cancel=new CancellationTokenSource();var pending=a.WriteAsync(Write(),cancel.Token);cancel.Cancel();try{await pending;Assert.Fail("Expected cancellation");}catch(OperationCanceledException){}Assert.AreEqual(1,(await a.ReadAsync("SIM-LINE-A",default)).Revision);}
    /// <summary>
    /// 验证 ParameterAdapterTests 拒绝不符合约束的输入，预期抛出 KeyNotFoundException。
    /// <para>Checks that Parameter Adapter Rejects Another Device And Reports External Revision Conflict by requiring KeyNotFoundException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterRejectsAnotherDeviceAndReportsExternalRevisionConflict()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);Assert.AreEqual(DfuiParameterWriteStatus.Rejected,(await a.WriteAsync(Write(device:"OTHER"),default)).Status);Assert.IsTrue(a.SimulateExternalChange());Assert.AreEqual(DfuiParameterWriteStatus.Conflict,(await a.WriteAsync(Write(),default)).Status);await Assert.ThrowsExactlyAsync<KeyNotFoundException>(()=>a.ReadAsync("OTHER",default));}
    /// <summary>
    /// 验证 ParameterAdapterTests 的场景 ParameterAdapterReadbackFencesPreviouslySubmittedWrite，核对触发条件和可观察结果。
    /// <para>Checks that parameter Adapter Readback Fences Previously Submitted Write.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod] public async Task ParameterAdapterReadbackFencesPreviouslySubmittedWrite()
    {var access=new Access();var a=new DemoParameterAdapter(access,access);var write=a.WriteAsync(Write(),default);var read=a.ReadAsync("SIM-LINE-A",default);var snapshot=await read;Assert.AreEqual(DfuiParameterWriteStatus.Applied,(await write).Status);Assert.AreEqual(2,snapshot.Revision);Assert.AreEqual(40m,snapshot.Values["cycle.interval"].NumericValue);}
}
