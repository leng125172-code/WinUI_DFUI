using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class ConfirmationGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private int _holds, _slides;
    public IRelayCommand HoldCommand { get; }
    public IRelayCommand SlideCommand { get; }
    public ConfirmationGalleryPage()
    {
        HoldCommand = new RelayCommand(() => { _holds++; ShowCounts(); });
        SlideCommand = new RelayCommand(() => { _slides++; ShowCounts(); });
        InitializeComponent(); ShowCounts();
    }
    private void ShowCounts() => SampleStatus.Text = string.Format(CultureInfo.CurrentCulture, LegacyText.Get("ConfirmationDemoCounts"), _holds, _slides);
    private void OnDisable(object sender, RoutedEventArgs args) => HoldAction.IsEnabled = SlideAction.IsEnabled = ((CheckBox)sender).IsChecked != true;
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) { HoldAction.Cancel(); SlideAction.Cancel(); _navigation = null; }
}
