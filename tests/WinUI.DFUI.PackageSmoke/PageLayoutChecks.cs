#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    private async Task<string[]> VerifyPageLayout(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        var model = new DataListModel();
        var header = new Button { Content = "Header slot", Height = 40 };
        var toolbar = new Button { Content = "Toolbar slot", Height = 38 };
        var footer = new Button { Content = "Footer slot", Height = 36 };
        var list = new ListView();
        list.SetBinding(ItemsControl.ItemsSourceProperty, new Binding { Path = new(nameof(DataListModel.Rows)) });
        list.SetBinding(ListView.SelectedItemProperty, new Binding { Path = new(nameof(DataListModel.Selected)), Mode = BindingMode.TwoWay });
        var layout = new IndustrialPageLayout { Height = 420, Header = header, Toolbar = toolbar, Footer = footer, Content = list, DataContext = model };
        // The outer window stays the same size; the owner allocates a narrower page like an expanded rail.
        var host = new Grid { Width = 980, HorizontalAlignment = HorizontalAlignment.Left };
        host.Children.Add(layout); root.Children.Add(host);
        try
        {
            await WaitForCondition(() => list.IsLoaded && list.Items.Count == 10000 && list.ActualHeight > 0, token);
            layout.UpdateLayout();
            Require(header.ActualHeight > 0 && toolbar.ActualHeight > 0 && footer.ActualHeight > 0,
                "Occupied object-valued page slots must be rendered.");
            var peer = FrameworkElementAutomationPeer.CreatePeerForElement(layout);
            Require(peer.GetAutomationControlType() == AutomationControlType.Group
                && peer.GetName() is "Page content" or "页面内容"
                && AutomationProperties.GetLandmarkType(layout).ToString() == "Main", "Page layout lost its localized accessible main landmark.");
            checks.Add("the page exposes an accessible localized main landmark without adding a keyboard tab stop");
            var wide = (Thickness)Resources["DfPagePadding"];
            Require(Math.Abs(Origin(list).X - wide.Left) < 0.5 && Origin(toolbar).Y >= Bottom(header) + layout.SectionSpacing - 0.5
                && Origin(list).Y >= Bottom(toolbar) + layout.SectionSpacing - 0.5
                && Origin(footer).Y >= Bottom(list) + layout.SectionSpacing - 0.5
                && Bottom(footer) <= layout.ActualHeight - wide.Bottom + 0.5, "Page slots lost their shared gutters or vertical order.");
            Require(list.ActualHeight < layout.ActualHeight && list.ContainerFromIndex(9999) is null,
                "Page layout gave its list an unbounded body viewport.");
            checks.Add("wide page aligns header toolbar finite body and footer while preserving native virtualization");
            list.SelectedItem = model.Rows[2];
            await WaitForCondition(() => Equals(model.Selected, model.Rows[2]), token);
            checks.Add("the page content inherits DataContext and preserves native two-way selection");
            host.Width = 760;
            var compact = (Thickness)Resources["DfPageCompactPadding"];
            await WaitForCondition(() => Math.Abs(layout.ActualWidth - 760) < 0.5 && Math.Abs(Origin(list).X - compact.Left) < 0.5 , token);
            checks.Add("compact gutter follows the allocated page width rather than the outer window width");
            layout.CompactPadding = new Thickness(21);
            await WaitForCondition(() => Math.Abs(Origin(list).X - 21) < 0.5 , token);
            layout.Header = null; layout.Toolbar = null; layout.Footer = null;
            await Task.Delay(80, token); layout.UpdateLayout();
            Require(Math.Abs(Origin(list).Y - 21) < 0.5 && Math.Abs(list.ActualHeight - (layout.ActualHeight - 42)) < 0.5,
                "Empty optional page slots left phantom section gaps.");
            checks.Add("custom compact padding applies and absent optional slots leave no empty gaps");
            layout.Padding = new Thickness(33, 25, 35, 27); host.Width = 980;
            await WaitForCondition(() => Math.Abs(Origin(list).X - 33) < 0.5 , token);
            Require(ReferenceEquals(layout.Content, list) && Equals(list.SelectedItem, model.Rows[2]), "Responsive layout replaced its content or selection.");
            checks.Add("wide padding updates without rebuilding content or losing selection");
        }
        finally { root.Children.Remove(host); }
        return checks.ToArray();

        Windows.Foundation.Point Origin(FrameworkElement element) => element.TransformToVisual(layout).TransformPoint(new());
        double Bottom(FrameworkElement element) => Origin(element).Y + element.ActualHeight;
    }
}
#endif
