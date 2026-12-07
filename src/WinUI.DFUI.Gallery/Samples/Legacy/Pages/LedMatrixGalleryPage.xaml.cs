using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class LedMatrixGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private readonly IndustrialIoPoint[] _points;
    public LedMatrixGalleryPage(IDfuiDispatcher dispatcher)
    {
        InitializeComponent();
        _points = Enumerable.Range(0, 512).Select(i => new IndustrialIoPoint($"DI-{i:000}", string.Format(System.Globalization.CultureInfo.CurrentCulture, LegacyText.Get("LedInputName"), i / 8 + 1, i % 8 + 1), (IndustrialIoState)(i % 5), dispatcher)).ToArray();
        Matrix.ItemsSource = _points; Matrix.SelectedItem = _points[0];
    }
    private void OnCycle(object sender, RoutedEventArgs args)
    { if (Matrix.SelectedItem is IndustrialIoPoint point) point.State = (IndustrialIoState)(((int)point.State + 1) % 5); }
    private void OnBatch(object sender, RoutedEventArgs args)
    { foreach (var point in _points) point.State = (IndustrialIoState)(((int)point.State + 1) % 5); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
}
