// ============================================================================
// 文件名称 / File Name   : ControlLabPreview.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.ControlLab
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 ControlLab 中组织 ControlLabPreview 的界面状态和数据绑定。
//                          Coordinates view state and data binding for ControlLabPreview in ControlLab.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ControlLabPreview。
//                          Map view data and interaction results to ControlLabPreview.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Security;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples;
using WinUI.DFUI.Gallery.Samples.Parameters;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Gallery.Samples.ControlLab;

/// <summary>A Gallery-owned preview lease. Never obtains a registered Gallery page.</summary>
internal sealed class ControlLabPreview : IDisposable
{
    private readonly List<IDisposable> _owned = [];
    private DfuiParameterEditSession? _parameters;
    private bool _disposed;
    private ControlLabPreview(FrameworkElement view, string xaml, string setup = "")
    {
        View = view;
        Xaml = xaml;
        // The XAML shown to the user is the same markup that constructs this preview.
        CSharp = "using System;\nusing System.Linq;\nusing Microsoft.Extensions.DependencyInjection;\nusing Microsoft.UI.Xaml.Markup;\nusing WinUI.DFUI.Controls;\n\nvar sample = (" + view.GetType().Name + ")XamlReader.Load(\n    \"\"\"\n" + xaml + "\n\"\"\");\n" + setup;
    }
    /// <summary>
    /// 供 ControlLabPreview 处理组件调用与数据传递时使用的 View，按 FrameworkElement 契约传递。
    /// <para>Carries view as FrameworkElement for component calls and data flow in ControlLabPreview.</para>
    /// </summary>
    public FrameworkElement View { get; }
    /// <summary>
    /// 供 ControlLabPreview 处理组件调用与数据传递时使用的 Xaml，按 string 契约传递。
    /// <para>Carries xaml as string for component calls and data flow in ControlLabPreview.</para>
    /// </summary>
    public string Xaml { get; }
    /// <summary>
    /// 供 ControlLabPreview 处理组件调用与数据传递时使用的 CSharp，按 string 契约传递。
    /// <para>Carries csharp as string for component calls and data flow in ControlLabPreview.</para>
    /// </summary>
    public string CSharp { get; }
    /// <summary>
    /// 在 ControlLabPreview 中执行 Initialize，等待 ReadAsync 返回后再继续后续处理。
    /// <para>Coordinates initialize in ControlLabPreview, awaiting ReadAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_parameters is not null)
        {
            _parameters.SetActive(true);
            await _parameters.ReadAsync().WaitAsync(cancellationToken);
        }
    }
    /// <summary>
    /// 为 ControlLabPreview 约定 Refresh Access 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the refresh access operation for component calls and data flow within ControlLabPreview.</para>
    /// </summary>
    public void RefreshAccess() => _parameters?.RefreshAccess();
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var item in _owned.AsEnumerable().Reverse()) item.Dispose();
        _owned.Clear();
    }
    private static string T(string key) => GallerySampleText.Get(key);
    private static string Escape(string text) => SecurityElement.Escape(text) ?? "";
    private static ControlLabPreview Load(string type, string attributes = "", string content = "", string setup = "")
    {
        string xaml = $"<c:{type} xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\" x:Name=\"Sample\"{attributes}>\n{content}\n</c:{type}>";
        return new((FrameworkElement)XamlReader.Load(xaml), xaml, setup);
    }
    private static string Q(string value) => System.Text.Json.JsonSerializer.Serialize(value);
    /// <summary>
    /// ControlLabPreview 处理 Create 时使用 Supports，结果受本次调用上下文约束。
    /// <para>Uses Supports in the ControlLabPreview path for create.</para>
    /// </summary>
    /// <param name="example">传给 Load 的 ControlLabExample 输入。 / ControlLabExample input to Load.</param>
    /// <param name="state">传给 Supports 的 string 输入。 / string input to Supports.</param>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="confirmed">本次调用使用的 confirmed 委托，由调用方提供。 / Caller-provided delegate for confirmed.</param>
    /// <returns>供调用方继续处理的 ControlLabPreview 结果。 / ControlLabPreview result for the caller of create.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!example.Supports(state)</c>。 / Rejected when a guard holds, including <c>!example.Supports(state)</c>.</exception>
    public static ControlLabPreview Create(ControlLabExample example, string state, IServiceProvider services, Action confirmed)
    {
        if (!example.Supports(state)) throw new ArgumentOutOfRangeException(nameof(state));
        string disabled = state == "Disabled" ? " IsEnabled=\"False\"" : "";
        string viewState = state is "Empty" or "Busy" or "Error" ? state : "Content";
        string stateAttributes = $" Height=\"280\" State=\"{viewState}\" Description=\"{Escape(T("LabSampleDescription"))}\"";
        ControlLabPreview? result = null;
        try
        {
        switch (example.Id)
        {
            case "shell":
                result = Load(example.PrimaryType, disabled,
                    $"<c:IndustrialPageLayout.Header><c:IndustrialSectionHeader Title=\"{Escape(T("LabSampleTitle"))}\" Code=\"DFUI\" /></c:IndustrialPageLayout.Header>\n<StackPanel Spacing=\"12\"><c:IndustrialMetricCard Title=\"{Escape(T("LabSampleTitle"))}\" Value=\"35\" Unit=\"MPa\" Status=\"Ready\"/><c:IndustrialStatusBadge Label=\"{Escape(T("LabStateDefault"))}\" Status=\"Ready\" /></StackPanel>");
                break;
            case "rail":
                result = Load(example.PrimaryType, disabled + " Height=\"300\"",
                    $"<c:IndustrialNavigationRail.MenuItems><c:IndustrialNavigationRailItem Content=\"{Escape(T("LabSampleTitle"))}\" IconData=\"M2,2 H22 V22 H2 Z\"/><c:IndustrialNavigationRailItem Content=\"{Escape(T("LabTopicTable"))}\" IconData=\"M2,2 H22 V22 H2 Z\"/></c:IndustrialNavigationRail.MenuItems>");
                break;
            case "carousel":
                result = Load(example.PrimaryType, disabled, setup: "sample.ItemsSource = new[] { new FeatureItem(\"A\", " + Q(T("LabSampleTitle")) + ", \"DFUI\", " + Q(T("LabSampleDescription")) + "), new FeatureItem(\"B\", " + Q(T("LabTopicWorkspace")) + ", \"DFUI\", " + Q(T("LabSampleDescription")) + ") };\n");
                ((FeatureCarousel)result.View).ItemsSource = [new("A", T("LabSampleTitle"), "DFUI", T("LabSampleDescription")), new("B", T("LabTopicWorkspace"), "DFUI", T("LabSampleDescription"))];
                break;
            case "startup":
                result = Load(example.PrimaryType, disabled + " Height=\"320\"", setup: "sample.Begin(" + Q(T("LabSampleDescription")) + ");\nsample.Report(0.4, " + Q(T("LabSampleDescription")) + ");\n");
                ((StartupOverlay)result.View).Begin(T("LabSampleDescription"));
                ((StartupOverlay)result.View).Report(.4, T("LabSampleDescription"));
                break;
            case "login":
                result = Load(example.PrimaryType, disabled + " Height=\"520\"");
                break;
            case "list":
                result = Load(example.PrimaryType, disabled + stateAttributes, setup: "sample.ItemsSource = new[] { \"LINE-A / 35 MPa\", \"LINE-B / 42 MPa\", \"LINE-C / 28 MPa\" };\n");
                ((IndustrialDataList)result.View).ItemsSource = new[] { "LINE-A / 35 MPa", "LINE-B / 42 MPa", "LINE-C / 28 MPa" };
                break;
            case "table":
                result = Load(example.PrimaryType, disabled + stateAttributes,
                    "<c:IndustrialDataTable.Columns><c:IndustrialTableColumn Key=\"Id\" Header=\"ID\" Width=\"160\" CanSort=\"False\"><c:IndustrialTableColumn.CellTemplate><DataTemplate><TextBlock Text=\"{Binding}\"/></DataTemplate></c:IndustrialTableColumn.CellTemplate></c:IndustrialTableColumn></c:IndustrialDataTable.Columns>",
                    "sample.ItemsSource = new[] { \"LINE-A / 35 MPa\", \"LINE-B / 42 MPa\", \"LINE-C / 28 MPa\" };\n");
                ((IndustrialDataTable)result.View).ItemsSource = new[] { "LINE-A / 35 MPa", "LINE-B / 42 MPa", "LINE-C / 28 MPa" };
                break;
            case "pagination":
                result = Load(example.PrimaryType, disabled + $" PageIndex=\"1\" PageCount=\"5\" IsBusy=\"{(state == "Busy" ? "True" : "False")}\"", setup: "sample.PageRequested += (_, page) => sample.PageIndex = page;\n");
                ((IndustrialPagination)result.View).PageRequested += (_, page) => ((IndustrialPagination)result.View).PageIndex = page;
                break;
            case "tree":
                result = Load(example.PrimaryType, disabled + stateAttributes,
                    $"<c:IndustrialTreeDetails.ItemTemplate><DataTemplate><TreeViewItem Content=\"{{Binding Content}}\" ItemsSource=\"{{Binding Children}}\"/></DataTemplate></c:IndustrialTreeDetails.ItemTemplate><c:IndustrialTreeDetails.Detail><TextBlock Text=\"{Escape(T("LabSampleDescription"))}\" TextWrapping=\"Wrap\" /></c:IndustrialTreeDetails.Detail>",
                    "sample.ItemsSource = new[] { new Microsoft.UI.Xaml.Controls.TreeViewNode { Content = \"LINE-A\" }, new Microsoft.UI.Xaml.Controls.TreeViewNode { Content = \"LINE-B\" } };\n");
                ((IndustrialTreeDetails)result.View).ItemsSource = new[] { new TreeViewNode { Content = "LINE-A" }, new TreeViewNode { Content = "LINE-B" } };
                break;
            case "form":
                result = Load("IndustrialStateView", disabled + " State=\"Content\"",
                    $"<StackPanel Spacing=\"12\"><c:IndustrialFormField Label=\"{Escape(T("LabSampleTitle"))}\" IsRequired=\"True\" Error=\"{(state == "Error" ? Escape(T("LabSampleError")) : "")}\"><TextBox Text=\"LINE-A\" Style=\"{{StaticResource DfTextBox}}\"/></c:IndustrialFormField><c:IndustrialValidationSummary x:Name=\"Errors\"/></StackPanel>",
                    "((IndustrialValidationSummary)sample.FindName(\"Errors\")).ItemsSource = " + (state == "Error" ? "new[] { " + Q(T("LabSampleError")) + " }" : "Array.Empty<string>()") + ";\n");
                ((IndustrialValidationSummary)result.View.FindName("Errors")).ItemsSource = state == "Error" ? new[] { T("LabSampleError") } : Array.Empty<string>();
                break;
            case "state":
                result = Load(example.PrimaryType, disabled + stateAttributes,
                    $"<TextBlock Text=\"{Escape(T("LabSampleDescription"))}\" TextWrapping=\"Wrap\" />");
                break;
            case "confirm":
                result = Load(example.PrimaryType, disabled + $" Label=\"{Escape(T("LabConfirmLabel"))}\" Mode=\"{(state == "Slide" ? "Slide" : "Hold")}\"", setup: "sample.Command = new CommunityToolkit.Mvvm.Input.RelayCommand(() => System.Diagnostics.Debug.WriteLine(\"Confirmed\"));\n");
                ((IndustrialConfirmAction)result.View).Command = new RelayCommand(confirmed);
                break;
            case "numpad": result = Load(example.PrimaryType, disabled + " Value=\"25\" Minimum=\"0\" Maximum=\"100\""); break;
            case "gauge":
                result = Load(example.PrimaryType, disabled + $" Value=\"{(state == "NoValue" ? "NaN" : state == "Fault" ? "90" : state == "Warning" ? "65" : "35")}\" Minimum=\"0\" Maximum=\"100\" WarningThreshold=\"60\" FaultThreshold=\"80\" Unit=\"MPa\"");
                break;
            case "leds":
                result = Load(example.PrimaryType, disabled + " Height=\"260\"", setup: "sample.ItemsSource = System.Enum.GetValues<IndustrialIoState>().Select((s, i) => new IndustrialIoPoint($\"IO-{i:D2}\", s.ToString(), s)).ToArray();\n");
                ((IndustrialLedMatrix)result.View).ItemsSource = Enum.GetValues<IndustrialIoState>().Select((s, i) => new IndustrialIoPoint($"IO-{i:D2}", s.ToString(), s)).ToArray();
                break;
            case "steps":
                result = Load(example.PrimaryType, disabled, setup: $"sample.ItemsSource = new[] {{ new IndustrialProcessStep(\"A\", {Q(T("StepLoad"))}, IndustrialStepState.Completed), new IndustrialProcessStep(\"B\", {Q(T("StepProcess"))}, IndustrialStepState.{(state == "Fault" ? "Fault" : "Running")}), new IndustrialProcessStep(\"C\", {Q(T("StepInspect"))}) }};\n");
                ((IndustrialStepIndicator)result.View).ItemsSource = new[] { new IndustrialProcessStep("A", T("StepLoad"), IndustrialStepState.Completed), new IndustrialProcessStep("B", T("StepProcess"), state == "Fault" ? IndustrialStepState.Fault : IndustrialStepState.Running), new IndustrialProcessStep("C", T("StepInspect")) };
                break;
            case "workspace":
                result = Load(example.PrimaryType, disabled + " Height=\"520\"", setup: "var model = new IndustrialWorkspaceModel();\nmodel.Open(new IndustrialWorkspaceDocument(\"A\", \"LINE-A\", new Microsoft.UI.Xaml.Controls.TextBox { Text = \"LINE-A\" }));\nmodel.Open(new IndustrialWorkspaceDocument(\"B\", \"LINE-B\", new Microsoft.UI.Xaml.Controls.TextBox { Text = \"LINE-B\" }), IndustrialWorkspacePane.Secondary);\nmodel.SetSplit(true);\nsample.Model = model;\n");
                var model = new IndustrialWorkspaceModel();
                model.Open(new("A", "LINE-A", new TextBox { Text = "LINE-A" }));
                model.Open(new("B", "LINE-B", new TextBox { Text = "LINE-B" }), IndustrialWorkspacePane.Secondary);
                model.SetSplit(true); ((IndustrialWorkspaceTabs)result.View).Model = model;
                break;
            case "parameters":
                result = Load(example.PrimaryType, disabled + " Height=\"480\"", setup: "// Simulated adapter supplied by the Gallery example sources.\nvar auth = services.GetRequiredService<WinUI.DFUI.Security.IDfuiAuthService>();\nvar authorization = services.GetRequiredService<WinUI.DFUI.Security.IDfuiAuthorizationService>();\nvar session = new WinUI.DFUI.Parameters.DfuiParameterEditSession(\n    new WinUI.DFUI.Gallery.Samples.Parameters.DemoParameterAdapter(authorization, auth),\n    \"SIM-LINE-A\", () => authorization.IsAuthorized(WinUI.DFUI.Security.DfuiRole.Engineer, \"Parameters.Write\"),\n    () => auth.CurrentSession?.Account ?? \"\");\nsample.Session = session;\nsession.SetActive(true);\nawait session.ReadAsync();\n// Dispose session when removing the preview.\n");
                var auth = services.GetRequiredService<IDfuiAuthService>();
                var authorization = services.GetRequiredService<IDfuiAuthorizationService>();
                var session = new DfuiParameterEditSession(new DemoParameterAdapter(authorization, auth, T), "SIM-LINE-A", () => authorization.IsAuthorized(DfuiRole.Engineer, "Parameters.Write"), () => auth.CurrentSession?.Account ?? "");
                result._parameters = session; result._owned.Add(session);
                ((IndustrialParameterEditor)result.View).Session = session;
                break;
            case "trend":
                result = Load(example.PrimaryType, disabled + " Height=\"300\" State=\"Content\"", setup: "// Register AddDfuiTrends(o => o.Definitions.Add(new(\"lab\", \"DFUI\", \"MPa\"))).\nvar store = services.GetRequiredService<WinUI.DFUI.Trends.IDfuiTrendStore>();\nvar now = DateTimeOffset.UtcNow;\nfor (int i = 0; i < 30; i++) store.Write(\"lab\", now.AddSeconds(i - 30), 35 + 5 * Math.Sin(i / 3.0));\nsample.Snapshot = store.ReadRecent(\"lab\", TimeSpan.FromMinutes(5));\n");
                var trendServices = new ServiceCollection();
                trendServices.AddDfuiTrends(o => o.Definitions.Add(new("lab", "DFUI", "MPa")));
                var trendProvider = trendServices.BuildServiceProvider(); result._owned.Add(trendProvider);
                var store = trendProvider.GetRequiredService<IDfuiTrendStore>(); var now = DateTimeOffset.UtcNow;
                for (int i = 0; i < 30; i++) store.Write("lab", now.AddSeconds(i - 30), 35 + 5 * Math.Sin(i / 3.0));
                ((IndustrialTrendView)result.View).Snapshot = store.ReadRecent("lab", TimeSpan.FromMinutes(5));
                break;
            case "alarms":
            case "alarm-banner":
                result = Load(example.PrimaryType, disabled + (example.Id == "alarms" ? stateAttributes : ""), setup: "// Register AddDfuiAlarms(o => o.Definitions.Add(new(\"lab\", \"DFUI\", \"LAB\"))).\nvar alarms = services.GetRequiredService<WinUI.DFUI.Alarms.IDfuiAlarmService>();\nalarms.SetActive(\"lab\", true, 1);\n" + (example.Id == "alarms" ? "sample.ItemsSource = alarms.Read().Entries;\n" : "sample.AlarmService = alarms;\n"));
                var alarmServices = new ServiceCollection();
                alarmServices.AddDfuiAlarms(o => o.Definitions.Add(new("lab", T("LabSampleTitle"), "LAB")));
                var alarmProvider = alarmServices.BuildServiceProvider(); result._owned.Add(alarmProvider);
                var alarms = alarmProvider.GetRequiredService<IDfuiAlarmService>(); alarms.SetActive("lab", true, 1);
                if (result.View is IndustrialAlarmList list) list.ItemsSource = alarms.Read().Entries;
                else ((IndustrialAlarmBanner)result.View).AlarmService = alarms;
                break;
            case "logs":
                result = Load(example.PrimaryType, disabled + stateAttributes, setup: "sample.ItemsSource = services.GetRequiredService<WinUI.DFUI.Logging.IDfuiLogBuffer>().Read().Entries;\n");
                ((IndustrialLogView)result.View).ItemsSource = services.GetRequiredService<IDfuiLogBuffer>().Read().Entries;
                break;
            case "tasks":
                result = Load(example.PrimaryType, disabled + " Height=\"300\" MaximumItems=\"3\"", setup: "sample.TaskService = services.GetRequiredService<WinUI.DFUI.Tasks.IDfuiTaskService>();\nsample.MessageBus = services.GetRequiredService<WinUI.DFUI.Messaging.IDfuiMessageBus>();\n// Start tasks from an explicit user action; the panel does not own task execution.\n");
                var panel = (IndustrialTaskPanel)result.View;
                panel.TaskService = services.GetRequiredService<IDfuiTaskService>(); panel.MessageBus = services.GetRequiredService<IDfuiMessageBus>(); result._owned.Add(panel);
                break;
            case "notifications":
                result = Load(example.PrimaryType, disabled + " Height=\"300\"", setup: "// Use the existing window context; never attach a second context for the same window.\nsample.WindowContext = DfuiNotifications.FindWindowContext(windowRoot);\n// Show a notification only after an explicit user action.\n");
                break;
            default: throw new ArgumentOutOfRangeException(nameof(example));
        }
        return result;
        }
        catch { result?.Dispose(); throw; }
    }
}
