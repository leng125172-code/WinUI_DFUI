using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Demo.Parameters;

/// <summary>Simulated device only. Revision check, current authorization and mutation share one commit critical section.</summary>
public sealed class DemoParameterAdapter(IDfuiAuthorizationService authorization, IDfuiAuthService auth) : IDfuiParameterAdapter
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _ordering = new(1,1);
    private DfuiParameterSnapshot _source = Initial();
    public bool RejectNextWrite { get; set; }
    public bool LoseNextConfirmation { get; set; }
    private static DfuiParameterSnapshot Initial() => new("SIM-LINE-A", 1,
    [new("cycle.interval","采集周期",DfuiParameterKind.Integer,"s",1,3600,1),
     new("pressure.target","目标气压",DfuiParameterKind.Decimal,"MPa",0,1.60m,.01m),
     new("run.mode","运行模式",DfuiParameterKind.Choice,options:[new("manual","手动"),new("auto","自动")]),
     new("inspection.enabled","视觉检测",DfuiParameterKind.Boolean),
     new("serial.number","设备序列号",DfuiParameterKind.Text,isReadOnly:true,readOnlyReason:"出厂标识不可写")],
    new Dictionary<string,DfuiParameterValue>{["cycle.interval"]=DfuiParameterValue.Number(30),["pressure.target"]=DfuiParameterValue.Number(.5m),["run.mode"]=DfuiParameterValue.Choice("manual"),["inspection.enabled"]=DfuiParameterValue.Boolean(true),["serial.number"]=DfuiParameterValue.Text("DFUI-SIM-0001")});
    public async Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken cancellationToken)
    { await _ordering.WaitAsync(cancellationToken).ConfigureAwait(false);try{await Task.Delay(180,cancellationToken).ConfigureAwait(false);lock(_gate){if(deviceId!=_source.DeviceId)throw new KeyNotFoundException("Unknown simulated device.");return _source;}}finally{_ordering.Release();} }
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
                return new(DfuiParameterWriteStatus.Rejected,message:"当前身份无参数写权限。");
            if(request.DeviceId!=_source.DeviceId)return new(DfuiParameterWriteStatus.Rejected,message:"设备不匹配。");
            if(request.ExpectedRevision!=_source.Revision)return new(DfuiParameterWriteStatus.Conflict,message:"模拟设备已被其他终端修改。");
            var values=_source.Values.ToDictionary(x=>x.Key,x=>x.Value);
            foreach(var change in request.Changes)
            {
                var definition=_source.Definitions.SingleOrDefault(x=>x.Key==change.Key);
                if(definition is null||definition.IsReadOnly||definition.Validate(change.Value).Length!=0)return new(DfuiParameterWriteStatus.Rejected,message:"字段、类型、范围或只读状态无效。");
                values[change.Key]=change.Value;
            }
            if(RejectNextWrite){RejectNextWrite=false;return new(DfuiParameterWriteStatus.Rejected,message:"模拟维护锁拒绝写入。");}
            _source=new(_source.DeviceId,_source.Revision+1,_source.Definitions,values);
            if(LoseNextConfirmation){LoseNextConfirmation=false;throw new IOException("模拟设备已应用，但确认报文丢失；请读回。");}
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
