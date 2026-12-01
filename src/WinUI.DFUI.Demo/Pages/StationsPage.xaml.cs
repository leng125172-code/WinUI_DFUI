using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class StationsPage : Page, IWorkbenchPage
{
    public StationsPage() => InitializeComponent();

    public void SetViewportWidth(double width) => StationWrap.Padding = IWorkbenchPage.PaddingFor(width);
}
