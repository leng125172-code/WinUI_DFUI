using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

internal static class WorkbenchRoutes
{
    public const string Overview = nameof(Overview);
    public const string Stations = nameof(Stations);
#if DFUI_DEMO_COMMUNICATION
    public const string Communication = nameof(Communication);
#endif
    public const string Notices = nameof(Notices);
    public const string Detail = nameof(Detail);
    public const string Settings = nameof(Settings);
    public const string Tasks = nameof(Tasks);
    public const string TaskDetail = nameof(TaskDetail);

    public static readonly DfuiNavigationOptions TopLevel = new(ResetHistory: true);
}

internal interface IWorkbenchPage
{
    void SetViewportWidth(double width);

    public static Thickness PaddingFor(double width)
    {
        var resources = Application.Current.Resources;
        double breakpoint = resources.TryGetValue("DfPageCompactBreakpoint", out var limit) && limit is double value ? value : 850;
        bool compact = width < breakpoint;
        return resources.TryGetValue(compact ? "DfPageCompactPadding" : "DfPagePadding", out var padding) && padding is Thickness inset
            ? inset : compact ? new Thickness(14, 18, 14, 18) : new Thickness(28, 22, 28, 26);
    }
}

internal static class WorkbenchFocus
{
    public static void Restore(FrameworkElement page, Control? target)
    {
        if (target is null)
            return;
        page.DispatcherQueue.TryEnqueue(() =>
        {
            if (page.IsLoaded)
                target.Focus(FocusState.Programmatic);
        });
    }
}
