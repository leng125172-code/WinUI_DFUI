using CommunityToolkit.Mvvm.ComponentModel;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed class InputGalleryViewModel : ObservableObject
{
    private string _station = "ST-01", _password = "", _device = "";
    private double _quantity = 20, _speed = 50;
    private bool? _inspection = true;
    private bool _automatic = true;
    private int _modeIndex, _priorityIndex;
    private DateTimeOffset? _productionDate = DateTimeOffset.Now.Date, _deliveryDate = DateTimeOffset.Now.Date.AddDays(1);
    private TimeSpan? _startTime = TimeSpan.FromHours(8);
    public IReadOnlyList<string> Devices { get; } = ["ST-01", "ST-02", "ST-03"];
    public string Station { get => _station; set { if (SetProperty(ref _station, value)) Refresh(); } }
    public string Password { get => _password; set { if (SetProperty(ref _password, value)) Refresh(); } }
    public string Device { get => _device; set { if (SetProperty(ref _device, value)) Refresh(); } }
    public double Quantity { get => _quantity; set { if (SetProperty(ref _quantity, value)) Refresh(); } }
    public double Speed { get => _speed; set { if (SetProperty(ref _speed, value)) Refresh(); } }
    public bool? Inspection { get => _inspection; set { if (SetProperty(ref _inspection, value)) Refresh(); } }
    public bool Automatic { get => _automatic; set { if (SetProperty(ref _automatic, value)) Refresh(); } }
    public int ModeIndex { get => _modeIndex; set { if (SetProperty(ref _modeIndex, value)) Refresh(); } }
    public int PriorityIndex { get => _priorityIndex; set { if (SetProperty(ref _priorityIndex, value)) Refresh(); } }
    public DateTimeOffset? ProductionDate { get => _productionDate; set { if (SetProperty(ref _productionDate, value)) Refresh(); } }
    public DateTimeOffset? DeliveryDate { get => _deliveryDate; set { if (SetProperty(ref _deliveryDate, value)) Refresh(); } }
    public TimeSpan? StartTime { get => _startTime; set { if (SetProperty(ref _startTime, value)) Refresh(); } }
    public string Summary => $"工位 {Station} · 数量 {Quantity:0} · 速度 {Speed:0} · 模式 {ModeIndex} · 自动运行 {(Automatic ? "开" : "关")} · 优先级 {PriorityIndex}";
    private void Refresh() => OnPropertyChanged(nameof(Summary));
}
