#if SMOKE_CONTROLS
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    private void LaunchActivityLocalization(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, Margin = new Thickness(24) };
        var status = new TextBlock { Text = "Activity localization checks running" };
        root.Children.Add(status);
        var window = new Window { Title = "DFUI Activity Localization", Content = root };
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyActivityLocalization(root, token);
                status.Text = "ACTIVITY LOCALIZATION PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks });
            }
            catch (Exception error) { status.Text = "ACTIVITY LOCALIZATION FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }

    private async Task<string[]> VerifyActivityLocalization(StackPanel root, CancellationToken token)
    {
        var context = DfuiNotifications.FindWindowContext(root) ?? throw new InvalidOperationException("No notification window.");
        var service = _lifecycle.GetRequiredService<IDfuiNotificationService>();
        var request = service.Show(new() { Title = "Application title", Message = "Application message", Duration = null }, context.WindowId);
        Require(request.Status == DfuiNotificationStatus.Accepted, "Notification admission failed.");
        await WaitForCondition(() => context.GetSnapshots().Count > 0, token);
        var snapshot = context.GetSnapshots().Single();
        var center = new IndustrialNotificationCenter { Height = 100, ItemsSource = new[] { snapshot } };
        var tasks = new IndustrialTaskPanel { Height = 60 };
        var card = new IndustrialNotificationCard { Notification = snapshot };
        var explicitCard = new IndustrialNotificationCard { Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Button x:Name="PART_Dismiss" Content="Custom" AutomationProperties.Name="Consumer name" ToolTipService.ToolTip="Consumer tooltip"/>
            </ControlTemplate>
            """) };
        var boundCard = new IndustrialNotificationCard();
        var nullCard = new IndustrialNotificationCard { Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Button x:Name="PART_Dismiss" ToolTipService.ToolTip="{x:Null}"/>
            </ControlTemplate>
            """) };
        var styledCard = new IndustrialNotificationCard { Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Button x:Name="PART_Dismiss"><Button.Style><Style TargetType="Button">
                <Setter Property="AutomationProperties.Name" Value="Styled name"/>
                <Setter Property="ToolTipService.ToolTip" Value="Styled tooltip"/>
              </Style></Button.Style></Button>
            </ControlTemplate>
            """) };
        var overriddenCard = new IndustrialNotificationCard();
        var customTasks = new IndustrialTaskPanel();
        var taskService = _lifecycle.GetRequiredService<IDfuiTaskService>();
        var execution = taskService.Enqueue("activity.localization");
        await execution.Completion.WaitAsync(token);
        var taskCard = new IndustrialTaskCard { Snapshot = taskService.GetSnapshots().Single(s => s.ExecutionId == execution.ExecutionId) };
        AutomationProperties.SetName(customTasks, "Consumer task queue");
        var controls = new Control[] { center, tasks, card, explicitCard, boundCard, customTasks, taskCard, nullCard, styledCard, overriddenCard };
        var source = new TextBlock { Text = "Bound consumer name" };
        Button? boundDismiss = null;
        var checks = new List<string>();
        foreach (bool chinese in new[] { false, true, false, true })
        {
            ApplicationLanguages.PrimaryLanguageOverride = chinese ? "zh-CN" : "en-US";
            foreach (var control in controls) root.Children.Add(control);
            await WaitForCondition(() => controls.All(c => c.IsLoaded)
                && Part<ListView>(center, "PART_List") is not null && Part<ListView>(tasks, "PART_List") is not null
                && Part<Button>(card, "PART_Dismiss") is not null && Part<Button>(boundCard, "PART_Dismiss") is not null
                && Part<Button>(taskCard, "PART_Cancel") is not null
                && Part<Button>(nullCard, "PART_Dismiss") is not null && Part<Button>(styledCard, "PART_Dismiss") is not null
                && Part<Button>(overriddenCard, "PART_Dismiss") is not null, token);
            var dismiss = Part<Button>(card, "PART_Dismiss")!;
            Require(AutomationProperties.GetName(dismiss) == (chinese ? "关闭通知" : "Dismiss notification")
                && ToolTipService.GetToolTip(dismiss) as string == (chinese ? "关闭通知" : "Dismiss notification"), "Dismiss name/tooltip did not follow the language on reattach.");
            Require(AutomationProperties.GetName(Part<ListView>(center, "PART_List")!) == (chinese ? "通知中心" : "Notification center")
                && AutomationProperties.GetName(Part<ListView>(tasks, "PART_List")!) == (chinese ? "运行任务" : "Runtime tasks"), "List names did not follow the language on reattach.");
            Require(card.StatusText == (chinese ? "显示中" : "Active") && card.Notification!.Title == "Application title", "Framework status or application-supplied content changed incorrectly.");
            Require(taskCard.StatusText == (chinese ? "已完成" : "Succeeded")
                && Part<Button>(taskCard, "PART_Cancel")?.Content as string == (chinese ? "取消" : "Cancel")
                && Part<Button>(taskCard, "PART_Retry")?.Content as string == (chinese ? "重试" : "Retry"), "Cached task status or buttons did not relocalize.");
            var customDismiss = Part<Button>(explicitCard, "PART_Dismiss")!;
            Require(AutomationProperties.GetName(customDismiss) == "Consumer name" && ToolTipService.GetToolTip(customDismiss) as string == "Consumer tooltip", "Consumer template defaults were overwritten.");
            Require(AutomationProperties.GetName(Part<ListView>(customTasks, "PART_List")!) == "Consumer task queue", "Consumer owner name was not used.");
            Require(ToolTipService.GetToolTip(Part<Button>(nullCard, "PART_Dismiss")!) is null, "Explicit null tooltip was overwritten.");
            var styledDismiss = Part<Button>(styledCard, "PART_Dismiss")!;
            Require(AutomationProperties.GetName(styledDismiss) == "Styled name" && ToolTipService.GetToolTip(styledDismiss) as string == "Styled tooltip", "Preset consumer style was overwritten.");
            if (boundDismiss is null)
            {
                boundDismiss = Part<Button>(boundCard, "PART_Dismiss")!;
                boundDismiss.SetBinding(AutomationProperties.NameProperty, new Binding { Source = source, Path = new PropertyPath("Text") });
                var overriddenDismiss = Part<Button>(overriddenCard, "PART_Dismiss")!;
                AutomationProperties.SetName(overriddenDismiss, "Local name after template");
                ToolTipService.SetToolTip(overriddenDismiss, "Local tooltip after template");
            }
            var overridden = Part<Button>(overriddenCard, "PART_Dismiss")!;
            Require(AutomationProperties.GetName(overridden) == "Local name after template" && ToolTipService.GetToolTip(overridden) as string == "Local tooltip after template", "Local values set after templating were overwritten.");
            source.Text += "!";
            await WaitForCondition(() => AutomationProperties.GetName(boundDismiss) == source.Text, token);
            checks.Add((chinese ? "zh-CN" : "en-US") + ": cached controls, status, lists, dismiss tooltip, custom template, explicit null, preset style, later local values and live consumer binding");
            foreach (var control in controls) root.Children.Remove(control);
            await WaitForCondition(() => controls.All(c => !c.IsLoaded), token);
        }
        tasks.Dispose(); customTasks.Dispose();
        context.Dismiss(snapshot.Id);
        return checks.ToArray();
    }
}

internal sealed class ActivityLocalizationTask : IDfuiTask
{
    public ActivityLocalizationTask() { }
    public Task ExecuteAsync(DfuiTaskContext context) => Task.CompletedTask;
}
#endif
