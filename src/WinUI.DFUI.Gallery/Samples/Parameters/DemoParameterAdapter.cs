// ============================================================================
// 文件名称 / File Name   : DemoParameterAdapter.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Parameters 中组织 DemoParameterAdapter 的参数编辑、校验与提交。
//                          Coordinates parameter editing, validation and submission for DemoParameterAdapter in Parameters.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoParameterAdapter。
//                          Map view data and interaction results to DemoParameterAdapter.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Samples.Parameters;

/// <summary>
/// 在 Parameters 中组织 DemoParameterAdapter 的参数编辑、校验与提交。
/// <para>Simulated device only. Revision check, current authorization and mutation share one commit critical section.</para>
/// </summary>
/// <param name="authorization">决定当前身份是否获准执行操作，不能从按钮可见性推断。 / Determines whether the current identity may act independently of UI visibility.</param>
/// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
/// <param name="text">本次调用使用的 text 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for text. Defaults to <c>null</c>.</param>
public sealed class DemoParameterAdapter(IDfuiAuthorizationService authorization, IDfuiAuthService auth, Func<string,string>? text = null) : IDfuiParameterAdapter
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _ordering = new(1,1);
    private DfuiParameterSnapshot _source = Initial(text);
    /// <summary>
    /// 供 DemoParameterAdapter 在处理 Reject Next Write 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for reject next write in DemoParameterAdapter. Re-evaluate after a state change.</para>
    /// </summary>
    public bool RejectNextWrite { get; set; }
    /// <summary>
    /// 供 DemoParameterAdapter 在处理 Lose Next Confirmation 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for lose next confirmation in DemoParameterAdapter. Re-evaluate after a state change.</para>
    /// </summary>
    public bool LoseNextConfirmation { get; set; }
    private static DfuiParameterSnapshot Initial(Func<string,string>? text)
    {
        string T(string key) => text?.Invoke(key) ?? Defaults[key];
        return new("SIM-LINE-A", 1,
    [new("cycle.interval",T("LabParameterCycle"),DfuiParameterKind.Integer,"s",1,3600,1),
     new("pressure.target",T("LabParameterPressure"),DfuiParameterKind.Decimal,"MPa",0,1.60m,.01m),
     new("run.mode",T("LabParameterMode"),DfuiParameterKind.Choice,options:[new("manual",T("LabParameterManual")),new("auto",T("LabParameterAuto"))]),
     new("inspection.enabled",T("LabParameterInspection"),DfuiParameterKind.Boolean),
     new("serial.number",T("LabParameterSerial"),DfuiParameterKind.Text,isReadOnly:true,readOnlyReason:T("LabParameterReadOnly"))],
    new Dictionary<string,DfuiParameterValue>{["cycle.interval"]=DfuiParameterValue.Number(30),["pressure.target"]=DfuiParameterValue.Number(.5m),["run.mode"]=DfuiParameterValue.Choice("manual"),["inspection.enabled"]=DfuiParameterValue.Boolean(true),["serial.number"]=DfuiParameterValue.Text("DFUI-SIM-0001")});
    }
    private string T(string key) => text?.Invoke(key) ?? Defaults[key];
    private static readonly IReadOnlyDictionary<string,string> Defaults = new Dictionary<string,string>
    {
        ["LabParameterCycle"] = "Acquisition interval",
        ["LabParameterPressure"] = "Target pressure",
        ["LabParameterMode"] = "Run mode",
        ["LabParameterManual"] = "Manual",
        ["LabParameterAuto"] = "Automatic",
        ["LabParameterInspection"] = "Visual inspection",
        ["LabParameterSerial"] = "Device serial number",
        ["LabParameterReadOnly"] = "Factory identifier is read-only",
        ["LabParameterUnknownDevice"] = "Unknown simulated device.",
        ["LabParameterNoPermission"] = "The current identity cannot write parameters.",
        ["LabParameterWrongDevice"] = "Device does not match.",
        ["LabParameterConflict"] = "The simulated device was changed by another client.",
        ["LabParameterInvalidField"] = "Invalid field, type, range, or read-only state.",
        ["LabParameterMaintenance"] = "Simulated maintenance lock rejected the write.",
        ["LabParameterConfirmationLost"] = "The simulated device applied the write but confirmation was lost; read back to reconcile.",
    };
    /// <inheritdoc />
    /// <remarks>
    /// 在 DemoParameterAdapter 中执行 Read，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates read in DemoParameterAdapter, awaiting WaitAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="System.Collections.Generic.KeyNotFoundException">不满足调用要求，触发条件包括 <c>deviceId!=_source.DeviceId</c>。 / Rejected when a guard holds, including <c>deviceId!=_source.DeviceId</c>.</exception>
    public async Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken cancellationToken)
    { await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);try{await Task.Delay(180,cancellationToken).ConfigureAwait(false);lock(_gate){if(deviceId!=_source.DeviceId)throw new KeyNotFoundException(T("LabParameterUnknownDevice"));return _source;}}finally{_ordering.Release();} }
    /// <inheritdoc />
    /// <remarks>
    /// 在 DemoParameterAdapter 中执行 Write，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates write in DemoParameterAdapter, awaiting WaitAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>LoseNextConfirmation</c>。 / Rejected when a guard holds, including <c>LoseNextConfirmation</c>.</exception>
    public async Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request,CancellationToken cancellationToken)
    {
        await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
        await Task.Delay(650,cancellationToken).ConfigureAwait(false);
        lock(_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if(!authorization.IsAuthorized(DfuiRole.Engineer,"Parameters.Write")||auth.CurrentSession?.Account!=request.Actor)
                return new(DfuiParameterWriteStatus.Rejected,message:T("LabParameterNoPermission"));
            if(request.DeviceId!=_source.DeviceId)return new(DfuiParameterWriteStatus.Rejected,message:T("LabParameterWrongDevice"));
            if(request.ExpectedRevision!=_source.Revision)return new(DfuiParameterWriteStatus.Conflict,message:T("LabParameterConflict"));
            var values=_source.Values.ToDictionary(x=>x.Key,x=>x.Value);
            foreach(var change in request.Changes)
            {
                var definition=_source.Definitions.SingleOrDefault(x=>x.Key==change.Key);
                if(definition is null||definition.IsReadOnly||definition.Validate(change.Value).Length!=0)return new(DfuiParameterWriteStatus.Rejected,message:T("LabParameterInvalidField"));
                values[change.Key]=change.Value;
            }
            if(RejectNextWrite){RejectNextWrite=false;return new(DfuiParameterWriteStatus.Rejected,message:T("LabParameterMaintenance"));}
            _source=new(_source.DeviceId,_source.Revision+1,_source.Definitions,values);
            if(LoseNextConfirmation){LoseNextConfirmation=false;throw new IOException(T("LabParameterConfirmationLost"));}
            return new(DfuiParameterWriteStatus.Applied,_source);
        }
    }
        finally{_ordering.Release();}
    }
    /// <summary>
    /// DemoParameterAdapter 处理 Simulate External Change 时使用 IsAuthorized，结果受本次调用上下文约束。
    /// <para>Uses IsAuthorized in the DemoParameterAdapter path for simulate external change.</para>
    /// </summary>
    /// <returns>满足 SimulateExternalChange 判定条件时为真。 / True when the simulate external change condition holds.</returns>
    public bool SimulateExternalChange()
    {
        lock(_gate)
        {
            if(!authorization.IsAuthorized(DfuiRole.Engineer,"Parameters.Write"))return false;
            var values=_source.Values.ToDictionary(x=>x.Key,x=>x.Value);values["pressure.target"]=DfuiParameterValue.Number(values["pressure.target"].NumericValue==.6m?.5m:.6m);
            _source=new(_source.DeviceId,_source.Revision+1,_source.Definitions,values);return true;
        }
    }
}
