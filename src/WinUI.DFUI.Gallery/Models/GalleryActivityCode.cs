// ============================================================================
// 文件名称 / File Name   : GalleryActivityCode.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryActivityCode 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryActivityCode in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryActivityCode。
//                          Map view data and interaction results to GalleryActivityCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
