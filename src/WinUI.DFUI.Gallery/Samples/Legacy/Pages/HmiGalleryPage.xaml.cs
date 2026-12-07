using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class HmiGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private readonly HmiGalleryModel _model = new();
    public HmiGalleryPage() { InitializeComponent(); DataContext = _model; }
    private void OnGaugeSizeChanged(object sender, SizeChangedEventArgs args)
    {
        bool wide = args.NewSize.Width >= 660;
        SecondGaugeColumn.Width = new(wide ? 1 : 0, GridUnitType.Star);
        Grid.SetColumn(LevelGauge, wide ? 1 : 0); Grid.SetRow(LevelGauge, wide ? 0 : 1);
    }
    private void OnSample(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string sample }) _model.Value = sample switch { "Normal" => 3.5, "Warning" => 6.5, "Fault" => 9, "Above" => 12, _ => double.NaN };
    }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
}
public sealed class HmiGalleryModel : ObservableObject
{
    private double _value = 3.5;
    public double Value { get => _value; set { if (SetProperty(ref _value, value)) OnPropertyChanged(nameof(Level)); } }
    public double Level => Value * 10;
}
