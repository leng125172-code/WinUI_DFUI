using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class FeedbackGalleryPage : Page, IWorkbenchPage
{
    public FeedbackGalleryPage() => InitializeComponent();
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    private void OnRestoreNotices(object sender, RoutedEventArgs args)
    { Information.IsOpen = Success.IsOpen = Warning.IsOpen = Error.IsOpen = true; }
    private void OnSelectState(object sender, RoutedEventArgs args)
    {
        if (DataContext is FeedbackGalleryViewModel model && sender is Button { Tag: string text }
            && Enum.TryParse<IndustrialViewState>(text, out var state)) model.Select(state);
    }
}
