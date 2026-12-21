// ============================================================================
// 文件名称 / File Name   : App.BusyInteractionChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 BusyInteractionChecks.cs / Renamed from BusyInteractionChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查忙碌提示与任务取消。
//                          Checks busy indicators and task cancellation in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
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
/// 验证 BusyInteraction 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for BusyInteraction.</para>
/// </summary>
public partial class App
{
    private async Task VerifyBusyService(StackPanel root, IDfuiDialogWindow context, List<string> checks, CancellationToken token)
    {
        ContentDialog? Current() => OwnPopupElements(root).OfType<ContentDialog>()
            .FirstOrDefault(dialog => dialog.IsLoaded && AutomationProperties.GetAutomationId(dialog) == "Dfui.BusyDialog");
        async Task<ContentDialog> BusyVisible()
        {
            await WaitForCondition(() => Current() is { } dialog && Descendants(dialog).OfType<IndustrialStateView>().Any(state => state.IsBusy), token);
            return Current()!;
        }
        var queue = root.DispatcherQueue;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool offUi = false;
        var work = context.RunBusyAsync(new() { Title = "Native busy", Message = "Read station" }, async cancellation =>
        {
            offUi = !queue.HasThreadAccess; started.TrySetResult(); await finish.Task.ConfigureAwait(false); cancellation.ThrowIfCancellationRequested();
        }, token);
        var dialog = await BusyVisible(); await started.Task;
        Require(offUi && string.IsNullOrEmpty(dialog.PrimaryButtonText), "Busy work ran on UI or exposed an accept button");
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        theme.SetTheme(DfuiThemeMode.Dark); await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Dark, token);
        await CaptureA1Dialog(dialog, "a1-busy-dark", token);
        theme.SetTheme(DfuiThemeMode.Light); await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Light, token);
        await CaptureA1Dialog(dialog, "a1-busy-light", token);
        checks.Add("busy modal reuses the state control, runs work off UI and follows live themes");
        var following = context.ShowAsync(new() { Title = "After busy" }, token);
        Require(!following.IsCompleted && !OwnPopupElements(root).OfType<ContentDialog>().Any(item => item.Title as string == "After busy"), "Busy released its FIFO early");
        finish.TrySetResult(); Require(await work == DfuiDialogStatus.Accepted, "Busy success lost");
        await WaitForCondition(() => OwnPopupElements(root).OfType<ContentDialog>().Any(item => item.IsLoaded && item.Title as string == "After busy"), token);
        OwnPopupElements(root).OfType<ContentDialog>().First(item => item.Title as string == "After busy").Hide();
        Require((await following).Status == DfuiDialogStatus.Dismissed, "Following confirmation was lost");
        checks.Add("busy work and confirmation share the modal FIFO until native close");

        bool failed = false;
        try { await context.RunBusyAsync(new() { Title = "Busy failure" }, _ => throw new InvalidOperationException("Expected busy failure"), token); }
        catch (InvalidOperationException error) when (error.Message == "Expected busy failure") { failed = true; }
        Require(failed, "Busy exception became success");
        checks.Add("busy operation failure propagates after the native surface closes");

        int stopped = 0;
        var userStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var canceled = context.RunBusyAsync(new() { Title = "User busy cancel" }, async cancellation =>
        { userStarted.TrySetResult(); try { await Task.Delay(Timeout.Infinite, cancellation).ConfigureAwait(false); } finally { Interlocked.Increment(ref stopped); } }, token);
        dialog = await BusyVisible(); await userStarted.Task;
        await WaitForCondition(() => Part<Button>(dialog, "CloseButton") is not null, token);
        var close = Part<Button>(dialog, "CloseButton")!;
        ((IInvokeProvider)new ButtonAutomationPeer(close).GetPattern(PatternInterface.Invoke)).Invoke();
        Require(await canceled == DfuiDialogStatus.Dismissed, "User cancel did not dismiss busy");
        Require(stopped == 1, "User cancel completed before work stopped");
        checks.Add("native busy cancel waits for work termination before returning Dismissed");

        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var source = CancellationTokenSource.CreateLinkedTokenSource(token);
        var externalStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var external = context.RunBusyAsync(new() { Title = "External busy cancel" }, async cancellation =>
        { externalStarted.TrySetResult(); await Task.Delay(Timeout.Infinite, cancellation).ConfigureAwait(false); }, source.Token);
        await BusyVisible(); await externalStarted.Task;
        await Task.Run(source.Cancel, token);
        bool canceledByCaller = false;
        try { await external; } catch (OperationCanceledException) when (source.IsCancellationRequested) { canceledByCaller = true; }
        Require(canceledByCaller, "Caller cancellation became success");
        checks.Add("background caller cancellation closes the busy modal without poisoning the queue");
    }
}
#endif
