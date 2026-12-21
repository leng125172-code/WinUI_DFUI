// ============================================================================
// 文件名称 / File Name   : NativeReAuth.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NativeReAuth 的身份验证和会话权限。
//                          Coordinates identity and session permissions for NativeReAuth in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NativeReAuth。
//                          Map view data and interaction results to NativeReAuth.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

internal sealed partial class NativeDialogPresenter : IDfuiReAuthPresenter
{
    /// <summary>
    /// 在 NativeDialogPresenter 中执行 Show Re Auth，等待 Yield 返回后再继续后续处理。
    /// <para>Coordinates show re auth in NativeDialogPresenter, awaiting Yield before continuing.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="verify">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 ShowReAuthAsync 的处理结果。 / Await for the result of show re auth.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>root.XamlRoot is null</c>。 / Rejected when a guard holds, including <c>root.XamlRoot is null</c>.</exception>
    public async Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (root.XamlRoot is null) throw new InvalidOperationException("The review window has no loaded XamlRoot.");
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var submissionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var account = new TextBox { Header = ControlsText.Get("ReAuthAccount"), MaxLength = 128 };
        var secret = new PasswordBox { Header = ControlsText.Get("ReAuthSecret"), MaxLength = 4096,
            PasswordRevealMode = PasswordRevealMode.Hidden };
        ApplyStyle(account, "DfTextBox");
        ApplyStyle(secret, "DfPasswordBox");
        AutomationProperties.SetAutomationId(account, "Dfui.ReAuth.Account");
        AutomationProperties.SetAutomationId(secret, "Dfui.ReAuth.Secret");
        var progress = new ProgressRing { IsActive = false, Width = 24, Height = 24,
            Visibility = Visibility.Collapsed };
        AutomationProperties.SetName(progress, ControlsText.Get("ReAuthVerifying"));
        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(new InfoBar { IsOpen = true, IsClosable = false, Severity = InfoBarSeverity.Warning,
            Title = ControlsText.Get("ReAuthWarning") });
        if (request.Message.Length != 0)
            content.Children.Add(new TextBlock { Text = request.Message, TextWrapping = TextWrapping.Wrap });
        content.Children.Add(account);
        content.Children.Add(secret);
        content.Children.Add(progress);
        var dialog = new ContentDialog { XamlRoot = root.XamlRoot, RequestedTheme = root.ActualTheme,
            Title = request.Title, Content = content, PrimaryButtonText = ControlsText.Get("ReAuthVerify"),
            CloseButtonText = ControlsText.Get("DialogCancel"), DefaultButton = ContentDialogButton.Close,
            IsPrimaryButtonEnabled = false };
        ApplyStyle(dialog, "DfContentDialog");
        AutomationProperties.SetAutomationId(dialog, "Dfui.ReAuth");
        DfuiReAuthResult result = new(DfuiReAuthStatus.Dismissed);
        Task? submission = null;
        bool submitting = false;
        void Validate() => dialog.IsPrimaryButtonEnabled = !submitting && !string.IsNullOrWhiteSpace(account.Text) && secret.Password.Length != 0;
        account.TextChanged += (_, _) => Validate();
        secret.PasswordChanged += (_, _) => Validate();
        void CancelSubmission()
        {
            try { submissionCancellation.Cancel(); }
            catch (AggregateException error) { logger.LogWarning("A review cancellation callback failed ({ExceptionType})", error.GetType().Name); }
        }
        async Task SubmitAsync()
        {
            submitting = true;
            account.IsEnabled = secret.IsEnabled = false;
            dialog.IsPrimaryButtonEnabled = false;
            progress.IsActive = true;
            progress.Visibility = Visibility.Visible;
            string submittedSecret = secret.Password;
            secret.Password = "";
            try
            {
                // Leave the native button event before calling asynchronous application code.
                // A ContentDialog button deferral disables its close button, preventing cancellation.
                await Task.Yield();
                result = await verify(new(DfuiLoginKind.Password, account.Text, submittedSecret), submissionCancellation.Token).ConfigureAwait(true);
            }
            catch (OperationCanceledException) when (submissionCancellation.IsCancellationRequested)
            { result = new(DfuiReAuthStatus.Dismissed); }
            catch (Exception error)
            {
                logger.LogWarning("The review presenter failed ({ExceptionType})", error.GetType().Name);
                result = new(DfuiReAuthStatus.Unavailable);
            }
            finally
            {
                submittedSecret = "";
                submitting = false;
                progress.IsActive = false;
                dialog.Hide();
            }
        }
        dialog.PrimaryButtonClick += (_, args) =>
        {
            args.Cancel = true;
            if (submitting) return;
            submission = SubmitAsync();
        };
        dialog.Closing += (_, args) =>
        {
            if (!submitting) return;
            args.Cancel = true;
            CancelSubmission();
        };
        void UpdateTheme(FrameworkElement sender, object args) => dialog.RequestedTheme = root.ActualTheme;
        root.ActualThemeChanged += UpdateTheme;
        try
        {
            var shown = dialog.ShowAsync().AsTask();
            using var registration = cancellationToken.Register(() => Dispatch(() =>
            {
                CancelSubmission();
                if (!submitting) dialog.Hide();
            }));
            await shown.ConfigureAwait(true);
            if (submission is not null) await submission.ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return result;
        }
        finally
        {
            secret.Password = "";
            root.ActualThemeChanged -= UpdateTheme;
        }
    }
}
