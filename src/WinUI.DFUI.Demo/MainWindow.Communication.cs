using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Demo.Pages;

namespace WinUI.DFUI.Demo;

public sealed partial class MainWindow
{
    private void InitializeCommunicationNavigation()
    {
        var item = new IndustrialNavigationRailItem
        {
            RouteKey = WorkbenchRoutes.Communication,
            Content = DemoText.Get("CommunicationNav"),
            LabelAutomationId = "CommunicationNavLabel",
            IconData = CreateCommunicationIcon()
        };
        if (Root.Resources["WorkbenchRailItem"] is Style style)
            item.Style = style;
        AutomationProperties.SetName(item, DemoText.Get("CommunicationNav"));
        AutomationProperties.SetAutomationId(item, "CommunicationNav");
        NavRail.MenuItems.Insert(2, item);
    }

    private static Geometry CreateCommunicationIcon()
    {
        var geometry = new GeometryGroup();
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(2, 4, 20, 16) });
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(8, 1, 8, 3) });
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(8, 20, 8, 3) });
        return geometry;
    }
}
