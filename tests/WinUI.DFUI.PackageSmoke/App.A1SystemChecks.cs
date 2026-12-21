// ============================================================================
// 文件名称 / File Name   : App.A1SystemChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 A1SystemChecks.cs / Renamed from A1SystemChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查系统主题下操作按钮与图标的对比度。
//                          Checks action and icon contrast under system themes in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 A1System 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for A1System.</para>
/// </summary>
public partial class App
{
    private static readonly List<object> A1ActionContrasts = [];
    private static readonly List<object> A1IconContrasts = [];
    private async Task CaptureA1Dialog(ContentDialog dialog, string label, CancellationToken token)
    {
        if (!SystemAcceptance) return;
        await Task.Delay(250, token);
        var icons = Descendants(dialog).OfType<InfoBar>().Where(b => b.IsOpen && b.IsLoaded).Select(info =>
        {
            var background = Part<TextBlock>(info, "IconBackground") ?? throw new InvalidOperationException("Native InfoBar background glyph missing");
            var mark = Part<TextBlock>(info, "StandardIcon") ?? throw new InvalidOperationException("Native InfoBar foreground glyph missing");
            var back = BrushColor(background.Foreground, "InfoBar glyph background"); var ink = BrushColor(mark.Foreground, "InfoBar glyph mark");
            var a = background.TransformToVisual(dialog).TransformPoint(new()); var z = mark.TransformToVisual(dialog).TransformPoint(new());
            // TextFillColorInverseBrush deliberately uses alpha (for example E4 black).
            // Composite the foreground mark over its opaque sibling glyph first.
            double alpha = ink.A / 255d;
            byte Over(byte foreground, byte surface) => (byte)Math.Round(foreground * alpha + surface * (1-alpha));
            var painted = Windows.UI.Color.FromArgb(255, Over(ink.R, back.R), Over(ink.G, back.G), Over(ink.B, back.B));
            double contrast = FeedbackContrast(back, painted);
            Require(back.A == 255 && ink.A > 0 && background.Opacity == 1 && mark.Opacity == 1 && background.ActualWidth > 0 && mark.ActualWidth > 0
                && Math.Abs(a.X-z.X)<1 && Math.Abs(a.Y-z.Y)<1 && contrast >= 3, $"Native layered InfoBar symbol lost its actual shape contrast: {back}/{ink}, ratio={contrast}, origins={a}/{z}");
            return new { Contrast = contrast, Background = back.ToString(), Foreground = ink.ToString(), info.Title };
        }).ToArray();
        A1IconContrasts.Add(new { Label = label, Icons = icons });
        WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "a1-icon-contrast.json"), A1IconContrasts.ToArray());
        await CaptureIndustrialPresentation(dialog, label);
        var captions = Descendants(dialog).OfType<Button>().Where(b => b.IsLoaded && b.IsEnabled && b.ActualWidth > 0 && b.Content is string { Length: > 0 })
            .SelectMany(b => Descendants(b).OfType<TextBlock>().Where(t => t.IsLoaded && t.ActualWidth > 0 && t.Text == (string)b.Content)
                .Select(t => new { Caption = t.Text, Contrast = RenderedSystemContrast(t) })).ToArray();
        A1ActionContrasts.Add(new { Label = label, Scale = dialog.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast, Buttons = captions });
        WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "a1-action-contrast.json"), A1ActionContrasts.ToArray());
        Require(captions.Length > 0 && captions.All(x => x.Contrast >= 4.5), label + " native action caption is unreadable against its actual template background");
    }

    private void LaunchA1Dialogs(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12, Padding = new Thickness(20), MaxWidth = 900 };
        var title = new TextBlock { Text = "A1 service checks running", TextWrapping = TextWrapping.Wrap }; root.Children.Add(title);
        var window = new Window { Title = "DFUI A1 Services Package Smoke", Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = new List<string>();
                await WaitForCondition(() => root.IsLoaded && DfuiDialogs.FindWindowContext(root) is not null, token);
                await VerifyDialogService(root, checks, token);
                root.Children.Clear(); root.Children.Add(title); title.Text = "A1 SERVICES PASSED";
                AddA1NativeActions(root, token);
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "A1 SERVICES FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }

    private void AddA1NativeActions(StackPanel root, CancellationToken lifetime)
    {
        var context = DfuiDialogs.FindWindowContext(root)!;
        var outcome = new TextBlock { Text = "Ready", TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetAutomationId(outcome, "A1Outcome");
        var actions = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        actions.ColumnDefinitions.Add(new()); actions.ColumnDefinitions.Add(new());
        for (int i = 0; i < 4; i++) actions.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.Children.Add(actions); root.Children.Add(outcome);
        var buttons = new List<Button>();
        void Add(string id, string label, Func<Task<string>> action)
        {
            var button = new Button { Content = label, HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 38 };
            AutomationProperties.SetAutomationId(button, id); Grid.SetColumn(button, buttons.Count % 2); Grid.SetRow(button, buttons.Count / 2);
            buttons.Add(button); actions.Children.Add(button);
            button.Click += async (_, _) =>
            {
                foreach (var item in buttons) item.IsEnabled = false;
                outcome.Text = "Running";
                try { outcome.Text = await action(); }
                catch (Exception error) { outcome.Text = "Failed:" + error; }
                finally { foreach (var item in buttons) item.IsEnabled = true; }
            };
        }
        Add("A1Confirm", "Danger confirmation", async () => "Confirm:" + (await context.ShowAsync(new() { Title = "Native danger", Message = "Review the simulated target.", IsDangerous = true }, lifetime)).Status);
        Add("A1Text", "Text input", async () =>
        {
            var result = await context.ShowAsync(new() { Kind = DfuiDialogKind.TextInput, Title = "Native text", InitialText = "ST-01", MaxLength = 20 }, lifetime);
            return "Text:" + result.Status + ":" + result.Text;
        });
        Add("A1Number", "Number input", async () =>
        {
            var result = await context.ShowAsync(new() { Kind = DfuiDialogKind.NumberInput, Title = "Native number", InitialNumber = 5, Minimum = 1, Maximum = 10 }, lifetime);
            return "Number:" + result.Status + ":" + result.Number;
        });
        Add("A1Busy", "Cancellable background work", async () => "Busy:" + await context.RunBusyAsync(new() { Title = "Native cancellable busy", Message = "Cancel the harmless sample work." }, cancellation => Task.Delay(Timeout.Infinite, cancellation), lifetime));
        Add("A1Review", "Independent reviewer", async () =>
        {
            var result = await _lifecycle.GetRequiredService<IDfuiReAuthService>().VerifyAsync(context.WindowId,
                new() { Title = "Native reviewer", Action = "Recipe.Apply", Target = "ST-01", RequiredPermission = "Recipe.Edit" }, lifetime);
            var audit = _lifecycle.GetRequiredService<SmokeReviewAudit>().Records.Last();
            return $"Review:{result.Status}:operator={audit.Operator?.Account}:reviewer={audit.Reviewer?.Account}";
        });
        async Task<string> Pick(DfuiFilePickerKind kind)
        {
            var result = await context.PickAsync(new() { Kind = kind, Extensions = [".txt"], SuggestedFileName = "a1-owned.txt" }, lifetime);
            return "Picker:" + result.Status + ":" + string.Join('|', result.Paths);
        }
        Add("A1Open", "Open fixture file", () => Pick(DfuiFilePickerKind.OpenFile));
        Add("A1Save", "Choose save path", () => Pick(DfuiFilePickerKind.SaveFilePath));
        Add("A1Folder", "Choose fixture folder", () => Pick(DfuiFilePickerKind.Folder));
    }
}
#endif
