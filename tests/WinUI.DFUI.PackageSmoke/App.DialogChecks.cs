// ============================================================================
// 文件名称 / File Name   : App.DialogChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 DialogChecks.cs / Renamed from DialogChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查窗口对话框的交互结果。
//                          Checks window dialog results in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口对话框队列。
//                          Checks window dialog queues using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 Dialog 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Dialog.</para>
/// </summary>
public partial class App
{
    private async Task VerifyDialogService(StackPanel root, List<string> checks, CancellationToken token)
    {
        var context = DfuiDialogs.FindWindowContext(root);
        Require(context is not null, "Managed window has no dialog queue");
        var service = _lifecycle.GetRequiredService<IDfuiDialogService>();
        Require(ReferenceEquals(service.FindWindow(context!.WindowId), context), "Dialog context belongs to a different host");
        checks.Add("managed window resolves its host-local dialog queue");
        ContentDialog? Current() => OwnPopupElements(root).OfType<ContentDialog>()
            .FirstOrDefault(dialog => dialog.IsLoaded && AutomationProperties.GetAutomationId(dialog) == "Dfui.Dialog");
        async Task<ContentDialog> Visible(string title)
        {
            await WaitForCondition(() => Current()?.Title as string == title, token);
            return Current()!;
        }
        static void Accept(ContentDialog dialog)
        {
            var primary = Part<Button>(dialog, "PrimaryButton") ?? throw new InvalidOperationException("Missing native dialog button");
            ((IInvokeProvider)new ButtonAutomationPeer(primary).GetPattern(PatternInterface.Invoke)).Invoke();
        }

        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        try
        {
            var first = context.ShowAsync(new() { Title = "Service danger", Message = "Confirm the target device.", IsDangerous = true }, stop.Token);
            var dialog = await Visible("Service danger");
            var second = context.ShowAsync(new() { Kind = DfuiDialogKind.TextInput, Title = "Service text", InitialText = "ST-01", MaxLength = 12 }, stop.Token);
            var third = context.ShowAsync(new() { Kind = DfuiDialogKind.NumberInput, Title = "Service number", InitialNumber = 5, Minimum = 1, Maximum = 10 }, stop.Token);
            Require(!second.IsCompleted && !third.IsCompleted && dialog.DefaultButton == ContentDialogButton.Close
                && Descendants(dialog).OfType<InfoBar>().Any(info => info.IsOpen && info.Severity == InfoBarSeverity.Warning), "Danger review or dialog serialization failed");
            checks.Add("danger confirmation defaults to cancel and queues subsequent dialogs");
            var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
            theme.SetTheme(DfuiThemeMode.Dark);
            await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Dark, token);
            await CaptureA1Dialog(dialog, "a1-danger-dark", token);
            theme.SetTheme(DfuiThemeMode.Light);
            await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Light, token);
            await CaptureA1Dialog(dialog, "a1-danger-light", token);
            checks.Add("open service dialog follows live Light and Dark theme changes");
            Accept(dialog);
            Require((await first).Status == DfuiDialogStatus.Accepted, "Confirmation result lost");
            dialog = await Visible("Service text");
            var text = Descendants(dialog).OfType<TextBox>().First(box => AutomationProperties.GetAutomationId(box) == "Dfui.Dialog.Text");
            Require(text.Text == "ST-01" && text.MaxLength == 12, "Text request was not applied");
            await CaptureA1Dialog(dialog, "a1-text", token);
            text.Text = "ST-02";
            Accept(dialog);
            var textResult = await second;
            Require(textResult.Status == DfuiDialogStatus.Accepted && textResult.Text == "ST-02", "Text result lost");
            checks.Add("queued text input retains its initial value, bound and edited result");
            dialog = await Visible("Service number");
            var number = Descendants(dialog).OfType<NumberBox>().Single();
            number.Text = "12";
            await WaitForCondition(() => !dialog.IsPrimaryButtonEnabled, token);
            number.Text = "invalid";
            Require(!dialog.IsPrimaryButtonEnabled, "Invalid number was accepted");
            await CaptureA1Dialog(dialog, "a1-number-invalid", token);
            number.Text = "7";
            await WaitForCondition(() => dialog.IsPrimaryButtonEnabled, token);
            Accept(dialog);
            var numberResult = await third;
            Require(numberResult.Status == DfuiDialogStatus.Accepted && numberResult.Number == 7, "Numeric result/range lost");
            checks.Add("queued numeric input rejects invalid and out-of-range text before confirmation");

            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            var canceled = context.ShowAsync(new() { Title = "Service cancel" }, cancel.Token);
            dialog = await Visible("Service cancel");
            var following = context.ShowAsync(new() { Title = "Service after cancel" }, stop.Token);
            cancel.Cancel();
            try { await canceled; throw new InvalidOperationException("Expected caller cancellation"); }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
            dialog = await Visible("Service after cancel");
            dialog.Hide();
            Require((await following).Status == DfuiDialogStatus.Dismissed, "Canceled dialog did not release its queue after native close");
            checks.Add("active cancellation waits for native dismissal then opens the next request");

            using var backgroundCancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            var background = context.ShowAsync(new() { Title = "Service background cancel" }, backgroundCancel.Token);
            await Visible("Service background cancel");
            var afterBackground = context.ShowAsync(new() { Title = "Service after background cancel" }, stop.Token);
            await Task.Run(backgroundCancel.Cancel, token);
            try { await background; throw new InvalidOperationException("Expected background cancellation"); }
            catch (OperationCanceledException) when (backgroundCancel.IsCancellationRequested) { }
            dialog = await Visible("Service after background cancel");
            dialog.Hide();
            Require((await afterBackground).Status == DfuiDialogStatus.Dismissed, "Background cancellation blocked the following dialog");
            checks.Add("background cancellation dispatches native dismissal without a WinRT delegate cast or callback exception");
            await VerifyBusyService(root, context, checks, stop.Token);
            await VerifyReAuthService(root, context, checks, stop.Token);
        }
        finally { stop.Cancel(); }
    }
}
#endif
