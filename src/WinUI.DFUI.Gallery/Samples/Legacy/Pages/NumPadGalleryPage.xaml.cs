using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class NumPadGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private Flyout? _flyout;
    private int _commits;
    public NumPadGalleryPage()
    {
        InitializeComponent(); DataContext = new NumPadGalleryModel(); ShowStatus();
        Unloaded += (_, _) => _flyout?.Hide();
    }
    private void ShowStatus() => CommitStatus.Text = string.Format(CultureInfo.CurrentCulture, LegacyText.Get("NumPadCommitStatus"), _commits, EmbeddedPad.Value);
    private void OnCommitted(object? sender, IndustrialNumberCommittedEventArgs args) { _commits++; ShowStatus(); }
    private void OnIntegerOnly(object sender, RoutedEventArgs args) => EmbeddedPad.AllowDecimal = ((CheckBox)sender).IsChecked != true;
    private void OnPopup(object sender, RoutedEventArgs args) { _flyout?.Hide(); _flyout = DfuiNumPad.ShowFor(TargetNumber); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) { _flyout?.Hide(); _flyout = null; EmbeddedPad.Reset(); _navigation = null; }
}

public sealed class NumPadGalleryModel : ObservableObject
{
    private double _targetValue = 25;
    public double TargetValue { get => _targetValue; set => SetProperty(ref _targetValue, value); }
}
