using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

internal static class WorkbenchRoutes
{
    public const string ControlLab = nameof(ControlLab);
    public const string Overview = nameof(Overview);
    public const string Stations = nameof(Stations);
    public const string Notices = nameof(Notices);
    public const string Detail = nameof(Detail);
    public const string Settings = nameof(Settings);
    public const string Tasks = nameof(Tasks);
    public const string TaskDetail = nameof(TaskDetail);
    public const string Inputs = nameof(Inputs);
    public const string Feedback = nameof(Feedback);
    public const string Popups = nameof(Popups);
    public const string Interactions = nameof(Interactions);
    public const string Navigation = nameof(Navigation);
    public const string Pagination = nameof(Pagination);
    public const string DataList = nameof(DataList);
    public const string Parameters = "parameters";
    public const string Trends = "trends-gallery";
    public const string Alarms = "alarms-gallery";
    public const string Logs = "logs-gallery";
    public const string Table = "table-gallery";
    public const string Form = "form-gallery";
    public const string Confirmation = nameof(Confirmation);
    public const string NumPad = nameof(NumPad);
    public const string Hmi = nameof(Hmi);
    public const string LedMatrix = nameof(LedMatrix);
    public const string Steps = nameof(Steps);
    public const string Workspace = nameof(Workspace);
    public const string Tree = nameof(Tree);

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
