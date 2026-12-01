using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Controls;

/// <summary>Application-owned observable column state. Mutate on the owning UI thread.</summary>
[Bindable]
public sealed class IndustrialTableColumn : ObservableObject
{
    private string _key = "", _header = "";
    private double _width = 180, _minimumWidth = 64, _maximumWidth = 800;
    private bool _canSort = true, _canResize = true;
    private DataTemplate? _cellTemplate;
    public string Key { get => _key; set { ArgumentException.ThrowIfNullOrWhiteSpace(value); SetProperty(ref _key, value); } }
    public string Header { get => _header; set { ArgumentNullException.ThrowIfNull(value); SetProperty(ref _header, value); } }
    public double Width
    {
        get => _width;
        set { if (!double.IsFinite(value) || value <= 0) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _width, Math.Clamp(value, MinimumWidth, MaximumWidth)); }
    }
    public double MinimumWidth
    {
        get => _minimumWidth;
        set { if (!double.IsFinite(value) || value < 24 || value > MaximumWidth) throw new ArgumentOutOfRangeException(nameof(value)); if (SetProperty(ref _minimumWidth, value)) Width = Width; }
    }
    public double MaximumWidth
    {
        get => _maximumWidth;
        set { if (!double.IsFinite(value) || value < MinimumWidth || value > 4096) throw new ArgumentOutOfRangeException(nameof(value)); if (SetProperty(ref _maximumWidth, value)) Width = Width; }
    }
    public bool CanSort { get => _canSort; set => SetProperty(ref _canSort, value); }
    public bool CanResize { get => _canResize; set => SetProperty(ref _canResize, value); }
    public DataTemplate? CellTemplate { get => _cellTemplate; set => SetProperty(ref _cellTemplate, value); }
}
public sealed class IndustrialTableSortRequest(string key, bool descending) : EventArgs
{
    public string Key { get; } = key;
    public bool Descending { get; } = descending;
}
