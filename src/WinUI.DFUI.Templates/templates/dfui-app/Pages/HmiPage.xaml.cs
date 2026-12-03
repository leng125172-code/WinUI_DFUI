using Microsoft.UI.Xaml.Controls;

namespace DFUI_APP_NAMESPACE.Pages;

public sealed partial class HmiPage : Page
{
    public HmiPage()
    {
        InitializeComponent();
        Heading.Text = AppText.Get("Hmi");
        Gauge.Label = AppText.Get("Pressure");
    }
}
