using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Trends;
public sealed class TrendGalleryViewModel : ObservableObject,IDfuiViewModel
{
    private readonly IDfuiTrendStore _store;private DfuiTrendSnapshot? _snapshot;private DfuiTrendPoint? _selected;private int _series,_window=1,_plot=1;private bool _paused,_active=true,_applying,_pendingSelection;
    public TrendGalleryViewModel(IDfuiTrendStore store){_store=store;ClearSelectionCommand=new RelayCommand(()=>{_selected=null;OnPropertyChanged(nameof(Selected));});Refresh();}
    public IRelayCommand ClearSelectionCommand {get;}
    public DfuiTrendSnapshot? Snapshot=>_snapshot;
    public DfuiTrendPoint? Selected
    {
        get=>_selected;
        set{if(_applying)return;if(value is null&&_selected is not null&&(_snapshot?.Points.Contains(_selected)??false)){OnPropertyChanged();return;}if(value is not null&&!(_snapshot?.Points.Contains(value)??false))return;SetProperty(ref _selected,value);}
    }
    public int SeriesSelection{get=>_series;set{if(value is >=0 and <=2&&SetProperty(ref _series,value)){_selected=null;OnPropertyChanged(nameof(Selected));Refresh(true);}}}
    public int WindowSelection{get=>_window;set{if(value is >=0 and <=2&&SetProperty(ref _window,value))Refresh(true);}}
    public int PlotSelection{get=>_plot;set{if(value is >=0 and <=2&&SetProperty(ref _plot,value))OnPropertyChanged(nameof(MaximumPlotPoints));}}
    public int MaximumPlotPoints=>_plot switch{0=>64,2=>1024,_=>256};
    public bool IsPaused{get=>_paused;set{if(SetProperty(ref _paused,value)){if(!value)Refresh();OnPropertyChanged(nameof(Status));}}}
    public bool HasSamples=>_snapshot?.Points.Count>0;
    public string Status=>$"通道 {_snapshot?.Definition.Title}；窗口 {(_window==0?60:_window==1?300:900)} 秒；保留 {_snapshot?.RetainedCount??0} 点；窗口内 {_snapshot?.Points.Count??0} 点；淘汰 {_snapshot?.EvictedCount??0} 点"+(IsPaused?"；显示已暂停。":"；实时刷新。");
    public void Refresh()=>Refresh(false);
    private void Refresh(bool force)
    {
        if(!_active){_pendingSelection|=force;return;}
        if(IsPaused&&!force)return;
        _pendingSelection=false;
        string key=_series switch{1=>"cycle",2=>"pressure",_=>"wave"};var span=TimeSpan.FromSeconds(_window==0?60:_window==1?300:900);var snapshot=_store.ReadRecent(key,span);
        if(!force&&_snapshot is {} old&&old.Definition.Key==key&&old.Revision==snapshot.Revision&&(snapshot.Revision==0||old.From==snapshot.From&&old.To==snapshot.To))return;
        var selected=_selected;_snapshot=snapshot;_applying=true;
        try{OnPropertyChanged(nameof(Snapshot));_selected=selected is not null?snapshot.Points.FirstOrDefault(p=>ReferenceEquals(p,selected)):null;OnPropertyChanged(nameof(Selected));}
        finally{_applying=false;}
        OnPropertyChanged(nameof(HasSamples));OnPropertyChanged(nameof(Status));
    }
    public void Activate(DfuiNavigationContext context){_active=true;Refresh(_pendingSelection);}
    public void Deactivate(DfuiNavigationContext context)=>_active=false;
}
