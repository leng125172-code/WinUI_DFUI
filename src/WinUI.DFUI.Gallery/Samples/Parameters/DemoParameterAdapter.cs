using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Samples.Parameters;

/// <summary>Simulated device only. Revision check, current authorization and mutation share one commit critical section.</summary>
public sealed class DemoParameterAdapter(IDfuiAuthorizationService authorization, IDfuiAuthService auth, Func<string,string>? text = null) : IDfuiParameterAdapter
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _ordering = new(1,1);
    private DfuiParameterSnapshot _source = Initial(text);
    public bool RejectNextWrite { get; set; }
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
    public async Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken cancellationToken)
    { await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);try{await Task.Delay(180,cancellationToken).ConfigureAwait(false);lock(_gate){if(deviceId!=_source.DeviceId)throw new KeyNotFoundException(T("LabParameterUnknownDevice"));return _source;}}finally{_ordering.Release();} }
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
