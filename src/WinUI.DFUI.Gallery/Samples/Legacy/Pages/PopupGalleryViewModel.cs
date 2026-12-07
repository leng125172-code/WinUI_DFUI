using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed class PopupGalleryViewModel : ObservableObject
{
    private string _note = "ST-01", _outcome = "等待操作";
    private bool _simulation = true;
    private int _commands;
    public PopupGalleryViewModel() => ApplyCommand = new RelayCommand(() => { _commands++; Outcome = $"菜单：已执行 {_commands} 次"; });
    public IRelayCommand ApplyCommand { get; }
    public string Note { get => _note; set => SetProperty(ref _note, value); }
    public bool Simulation { get => _simulation; set => SetProperty(ref _simulation, value); }
    public string Outcome { get => _outcome; set => SetProperty(ref _outcome, value); }
}
