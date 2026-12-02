using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo;

// Test-only observation of the actual singleton page and its window-owned modal.
internal static class InteractionLifecycleObserver
{
    internal static async Task<object> ObserveAsync(MainWindow window, IDfuiNavigationService navigation)
    {
        if (navigation.CurrentView is not InteractionGalleryPage original)
            throw new InvalidOperationException("The interaction page must be displayed.");
        var scopeField = typeof(InteractionGalleryPage).GetField("_page", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var operation = original.AcceptancePendingAction ?? throw new InvalidOperationException("A real page action must be running.");
        var oldScope = (CancellationTokenSource)scopeField.GetValue(original)!;
        var oldToken = oldScope.Token; // Capture before OnNavigatedFrom disposes the source.
        var outcome = Descendants(original).OfType<TextBox>().Single(x => AutomationProperties.GetAutomationId(x) == "InteractionOutcome");
        string previousOutcome = outcome.Text;
        var checks = new Dictionary<string, bool>();
        bool cancelled = false;
        using var registration = oldToken.Register(() => cancelled = true);
        checks["native busy modal is open before leaving the page"] = BusyOpen(window);
        checks["actual navigation can leave the busy page"] = await navigation.NavigateAsync(WorkbenchRoutes.Settings);
        checks["leaving cancels the old page scope"] = cancelled && oldToken.IsCancellationRequested;
        checks["actual frame returns to the singleton page"] = navigation.GoBack() && ReferenceEquals(navigation.CurrentView, original);
        var newScope = (CancellationTokenSource)scopeField.GetValue(original)!;
        checks["return creates an independent active cancellation scope"] = !ReferenceEquals(oldScope, newScope) && !newScope.IsCancellationRequested;
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (BusyOpen(window) && DateTime.UtcNow < deadline) await Task.Delay(20);
        await operation.WaitAsync(TimeSpan.FromSeconds(5));
        checks["old page action has actually completed"] = operation.IsCompletedSuccessfully;
        checks["old modal finishes closing after page cancellation"] = !BusyOpen(window);
        checks["late cancellation does not overwrite the new page outcome"] = outcome.Text == previousOutcome;
        checks["new page actions are enabled after old work finishes"] = Descendants(original).OfType<Button>()
            .Where(b => AutomationProperties.GetAutomationId(b).StartsWith("Interaction", StringComparison.Ordinal)).All(b => b.IsEnabled);
        return new { Result = checks.Values.All(v => v) ? "PASS" : "FAIL", ProcessId = Environment.ProcessId, Checks = checks, Route = navigation.Current?.Key };
    }
    private static bool BusyOpen(MainWindow window) => VisualTreeHelper.GetOpenPopupsForXamlRoot(((FrameworkElement)window.Content).XamlRoot)
        .Where(p => p.Child is not null).SelectMany(p => Descendants(p.Child))
        .OfType<FrameworkElement>().Any(x => AutomationProperties.GetAutomationId(x) == "Dfui.BusyDialog");
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }
}
