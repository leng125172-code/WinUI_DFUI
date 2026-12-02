using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

internal sealed partial class NativeDialogPresenter : IDfuiReAuthPresenter
{
    public async Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (root.XamlRoot is null) throw new InvalidOperationException("The review window has no loaded XamlRoot.");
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
