using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class OverviewPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    private Control? _returnFocus;
    private readonly IDfuiWindowManager _windows;

    public OverviewPage(IDfuiTaskService tasks, IDfuiMessageBus messages, IDfuiWindowManager windows)
    {
        _windows = windows;
        InitializeComponent();
        OverviewHeader.Title = DemoText.Get("OverviewTitle");
        OverviewHeader.Subtitle = DemoText.Get("OverviewSubtitle");
        OpenTelemetryButton.Content = DemoText.Get("OverviewOpenTelemetry");
        TotalMetric.Title = DemoText.Get("OverviewTotal");
        MetricTwo.Title = DemoText.Get("OverviewActive");
        MetricThree.Title = DemoText.Get("OverviewAlerts");
        FeaturedNoticesLabel.Text = DemoText.Get("OverviewFeaturedNotices");
        AllNoticesButton.Content = DemoText.Get("OverviewAllNotices");
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    private void OnOpenTelemetry(object sender, RoutedEventArgs args) => _windows.OpenSecondary<TelemetryWindow>("telemetry");

    public void SetViewportWidth(double width)
    {
        OverviewWrap.Padding = IWorkbenchPage.PaddingFor(width);
        bool stack = width < 560;
        MetricCol2.Width = MetricCol3.Width = stack ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Grid.SetColumn(MetricTwo, stack ? 0 : 1);
        Grid.SetColumn(MetricThree, stack ? 0 : 2);
        Grid.SetRow(MetricTwo, stack ? 1 : 0);
        Grid.SetRow(MetricThree, stack ? 2 : 0);
    }

    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        if (context.Mode == NavigationMode.Back)
            WorkbenchFocus.Restore(this, _returnFocus);
        _returnFocus = null;
    }

    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;

    private async void OnAllNotices(object sender, RoutedEventArgs args)
    {
        if (_route?.Navigation is { } navigation &&
            await navigation.NavigateAsync(WorkbenchRoutes.Notices, options: WorkbenchRoutes.TopLevel) &&
            navigation.CurrentView is NoticesPage notices)
        {
            notices.FocusCategory();
        }
    }

    private async void OnFeatureInvoked(object? sender, FeatureItem feature)
    {
        if (_route is not { } route)
            return;
        _returnFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
        await route.Navigation.NavigateAsync(WorkbenchRoutes.Detail, feature.Id, new(SelectionKey: route.SelectionKey));
    }
}
