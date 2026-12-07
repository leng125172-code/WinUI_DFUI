using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Forms;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
public sealed partial class FormGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private long _focusGeneration;
    public DeviceFormViewModel ViewModel { get; }
    public FormGalleryPage(DeviceFormViewModel model) { ViewModel = model; InitializeComponent(); }
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; ++_focusGeneration; }
    public Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
    private void OnOpenTable(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Table);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnSave(object sender, RoutedEventArgs args)
    {
        long generation = ++_focusGeneration;
        await ViewModel.SaveAsync();
        if (generation == _focusGeneration && IsLoaded && ViewModel.Errors.FirstOrDefault() is { } error) FocusField(error.FieldKey);
    }
    private void OnErrorInvoked(object sender, object error) { if (error is FormValidationIssue issue) FocusField(issue.FieldKey); }
    private void FocusField(string key)
    { _ = key switch { nameof(DeviceFormViewModel.Name) => NameField.FocusEditor(), nameof(DeviceFormViewModel.Code) => CodeField.FocusEditor(), nameof(DeviceFormViewModel.IntervalText) => IntervalField.FocusEditor(), _ => false }; }
}
