using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed class FeedbackGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private IndustrialViewState _state = IndustrialViewState.Empty;
    private string _description = "暂无设备记录，可切换到失败状态后重试。", _note = "ST-01 · 装配工位";
    private double _percent = 40;
    private bool _indeterminate, _paused, _progressError;
    private int _attempts;
    public FeedbackGalleryViewModel()
    {
        ReloadCommand = new AsyncRelayCommand(ReloadAsync);
        ReloadCommand.PropertyChanged += (_, args) =>
        { if (args.PropertyName == nameof(ReloadCommand.IsRunning)) OnPropertyChanged(nameof(CanChangeState)); };
    }
    public IAsyncRelayCommand ReloadCommand { get; }
    public IndustrialViewState State { get => _state; private set => SetProperty(ref _state, value); }
    public string Description { get => _description; private set => SetProperty(ref _description, value); }
    public string Note { get => _note; set => SetProperty(ref _note, value); }
    public double Percent { get => _percent; set => SetProperty(ref _percent, value); }
    public bool Indeterminate { get => _indeterminate; set => SetProperty(ref _indeterminate, value); }
    public bool Paused { get => _paused; set => SetProperty(ref _paused, value); }
    public bool ProgressError { get => _progressError; set => SetProperty(ref _progressError, value); }
    public bool CanChangeState => !ReloadCommand.IsRunning;
    public string AttemptsLabel => $"重试次数：{_attempts}";
    public void Select(IndustrialViewState state)
    {
        if (!CanChangeState) return;
        State = state;
        Description = state switch
        {
            IndustrialViewState.Empty => "暂无设备记录，可切换到失败状态后重试。",
            IndustrialViewState.Busy => "正在等待设备数据。",
            IndustrialViewState.Error => "设备读取失败，重试后显示模拟记录。",
            _ => ""
        };
    }
    private async Task ReloadAsync(CancellationToken token)
    {
        _attempts++; OnPropertyChanged(nameof(AttemptsLabel));
        State = IndustrialViewState.Busy;
        Description = "正在读取模拟设备数据。";
        try
        {
            await Task.Delay(900, token);
            State = IndustrialViewState.Content;
            Description = "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { State = IndustrialViewState.Error; Description = "加载已取消，可再次重试。"; }
    }
    public void Activate(DfuiNavigationContext context) { }
    public void Deactivate(DfuiNavigationContext context) => ReloadCommand.Cancel();
}
