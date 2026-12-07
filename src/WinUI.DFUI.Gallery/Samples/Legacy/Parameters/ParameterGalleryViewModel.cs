using WinUI.DFUI.Gallery.Samples.Parameters;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Parameters;
public sealed class ParameterGalleryViewModel : ObservableObject,IDfuiViewModel,IDisposable
{
    private readonly DemoParameterAdapter _adapter;
    private string _operation="模拟设备；未连接现场控制器。";
    public ParameterGalleryViewModel(DemoParameterAdapter adapter,IDfuiAuthorizationService authorization,IDfuiAuthService auth)
    {
        _adapter=adapter;Session=new(adapter,"SIM-LINE-A",()=>authorization.IsAuthorized(DfuiRole.Engineer,"Parameters.Write"),()=>auth.CurrentSession?.Account??"");
        Session.PropertyChanged+=OnSessionChanged;
        ExternalChangeCommand=new RelayCommand(()=>Operation=_adapter.SimulateExternalChange()?"模拟外部修改完成；未覆盖当前草稿。":"当前身份无模拟写权限。",()=>CanSimulate);
    }
    public DfuiParameterEditSession Session { get; }
    public bool CanSimulate=>Session.CanRead&&Session.HasWriteAccess;
    public IRelayCommand ExternalChangeCommand { get; }
    public bool RejectNextWrite {get=>_adapter.RejectNextWrite;set{_adapter.RejectNextWrite=value;OnPropertyChanged();}}
    public bool LoseNextConfirmation {get=>_adapter.LoseNextConfirmation;set{_adapter.LoseNextConfirmation=value;OnPropertyChanged();}}
    public string Operation {get=>_operation;private set=>SetProperty(ref _operation,value);}
    public void Activate(DfuiNavigationContext context){Session.SetActive(true);if(Session.Baseline is null&&!Session.IsBusy)_=Session.ReadAsync();}
    public void Deactivate(DfuiNavigationContext context)=>Session.SetActive(false);
    private void OnSessionChanged(object? sender,System.ComponentModel.PropertyChangedEventArgs args){if(args.PropertyName is nameof(Session.CanRead) or nameof(Session.HasWriteAccess)){OnPropertyChanged(nameof(CanSimulate));ExternalChangeCommand.NotifyCanExecuteChanged();}if(args.PropertyName==nameof(Session.IsBusy)){OnPropertyChanged(nameof(RejectNextWrite));OnPropertyChanged(nameof(LoseNextConfirmation));}}
    public void Dispose(){Session.PropertyChanged-=OnSessionChanged;Session.Dispose();}
}
