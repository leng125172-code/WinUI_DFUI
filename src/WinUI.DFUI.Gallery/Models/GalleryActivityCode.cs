using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;

namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryActivityCode
{
    internal static readonly IReadOnlyList<string> NotificationStatuses = Array.AsReadOnly<string>(
        ["Accepted", "NoActiveWindow", "WindowUnavailable", "QueueFull", "Stopped"]);
    internal const int TaskStepMilliseconds = 500;

    internal static string Xaml(string markup, string entry, bool history, int maximum)
    {
        if (maximum is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(maximum));
        var root = XElement.Parse(markup);
        if (entry == "notifications") root.SetAttributeValue("IncludeHistory", history ? "True" : "False");
        else if (entry == "tasks") root.SetAttributeValue("MaximumItems", maximum.ToString(CultureInfo.InvariantCulture));
        else throw new ArgumentException("Not an activity preview.", nameof(entry));
        return root.ToString();
    }

    internal static string CSharp(string markup, string entry, string title, string message)
    {
        string type = entry switch { "notifications" => "IndustrialNotificationCenter", "tasks" => "IndustrialTaskPanel", _ => throw new ArgumentException("Not an activity preview.", nameof(entry)) };
        string code = "using System;\nusing Microsoft.Extensions.DependencyInjection;\nusing Microsoft.UI.Xaml.Markup;\nusing WinUI.DFUI.Controls;\n\nvar sample = (" + type + ")XamlReader.Load(\n    \"\"\"\n" + markup + "\n\"\"\");\n";
        if (entry == "tasks") return code + "// Before building the host, register your IDfuiTask with definition id gallery.task.\n" +
            "var tasks = services.GetRequiredService<WinUI.DFUI.Tasks.IDfuiTaskService>();\nsample.TaskService = tasks;\nsample.MessageBus = services.GetRequiredService<WinUI.DFUI.Messaging.IDfuiMessageBus>();\n" +
            "// Invoke from an explicit user action. Admission is separate from completion.\nvar execution = tasks.Enqueue(\"gallery.task\");\n// execution.ExecutionId identifies this run; execution.Completion provides its final state.\n";
        return code + "var context = DfuiNotifications.FindWindowContext(this)\n    ?? throw new InvalidOperationException(\"Attach a DFUI window before running this sample.\");\nsample.WindowContext = context;\n" +
            "// Invoke from an explicit user action. Dismiss the persistent sample manually.\nvar result = services.GetRequiredService<WinUI.DFUI.Notifications.IDfuiNotificationService>().Show(\n    new() { Title = " + JsonSerializer.Serialize(title) + ", Message = " + JsonSerializer.Serialize(message) + ", Duration = null }, context.WindowId);\n// Check result.Status before treating the request as accepted.\n";
    }
}
