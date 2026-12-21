// ============================================================================
// 文件名称 / File Name   : NativeDialogPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiDialogs.cs 拆分 / Extracted from DfuiDialogs.cs
// 功能说明 / Description : 为 DfuiDialogs 提供 ShowAsync, ApplyStyle, ValidateNumber 操作，调用范围由 NativeDialogPresenter 限定。
//                          Provides ShowAsync, ApplyStyle, ValidateNumber operations for DfuiDialogs through NativeDialogPresenter.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Dialogs。
//                          Map view data and interaction results to Dialogs.
// 关键约束 / Constraints : 同一窗口按顺序显示对话框，关闭后不再接受请求。
//                          Serialize dialogs per window and stop admitting requests after close.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

internal sealed partial class NativeDialogPresenter(FrameworkElement root, IDfuiDispatcher dispatcher, ILogger logger, nint hwnd) : IDfuiInteractionPresenter
{
    /// <summary>
    /// 在 NativeDialogPresenter 中执行 Show，等待 AsTask 返回后再继续后续处理。
    /// <para>Coordinates show in NativeDialogPresenter, awaiting AsTask before continuing.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>root.XamlRoot is null</c>。 / Rejected when a guard holds, including <c>root.XamlRoot is null</c>.</exception>
    public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (root.XamlRoot is null) throw new InvalidOperationException("The dialog window has no loaded XamlRoot.");
        var content = new StackPanel { Spacing = 12 };
        if (request.IsDangerous)
            content.Children.Add(new InfoBar { IsOpen = true, IsClosable = false, Severity = InfoBarSeverity.Warning,
                Title = ControlsText.Get("DialogDangerWarning") });
        if (request.Message.Length != 0)
            content.Children.Add(new TextBlock { Text = request.Message, TextWrapping = TextWrapping.Wrap });
        var dialog = new ContentDialog
        {
            XamlRoot = root.XamlRoot,
            RequestedTheme = root.ActualTheme,
            Title = request.Title,
            Content = content,
            PrimaryButtonText = ControlsText.Get("DialogAccept"),
            CloseButtonText = ControlsText.Get("DialogCancel"),
            DefaultButton = request.IsDangerous ? ContentDialogButton.Close : ContentDialogButton.Primary
        };
        ApplyStyle(dialog, "DfContentDialog");
        AutomationProperties.SetAutomationId(dialog, "Dfui.Dialog");
        TextBox? text = null;
        NumberBox? number = null;
        double? acceptedNumber = null;
        if (request.Kind == DfuiDialogKind.TextInput)
        {
            text = new TextBox { Text = request.InitialText, MaxLength = request.MaxLength, Header = request.Title };
            ApplyStyle(text, "DfTextBox");
            AutomationProperties.SetAutomationId(text, "Dfui.Dialog.Text");
            content.Children.Add(text);
        }
        else if (request.Kind == DfuiDialogKind.NumberInput)
        {
            number = new NumberBox { Minimum = request.Minimum, Maximum = request.Maximum, Value = request.InitialNumber,
                Header = request.Title, ValidationMode = NumberBoxValidationMode.Disabled };
            ApplyStyle(number, "DfNumberBox");
            AutomationProperties.SetAutomationId(number, "Dfui.Dialog.Number");
            void ValidateNumber()
            {
                bool valid = double.TryParse(number.Text, NumberStyles.Float | NumberStyles.AllowThousands,
                    CultureInfo.CurrentCulture, out double value) && double.IsFinite(value)
                    && value >= request.Minimum && value <= request.Maximum;
                dialog.IsPrimaryButtonEnabled = valid;
                acceptedNumber = valid ? value : null;
            }
            number.ValueChanged += (_, _) => ValidateNumber();
            number.RegisterPropertyChangedCallback(NumberBox.TextProperty, (_, _) => ValidateNumber());
            dialog.PrimaryButtonClick += (_, args) =>
            {
                ValidateNumber();
                args.Cancel = !dialog.IsPrimaryButtonEnabled;
            };
            ValidateNumber();
            content.Children.Add(number);
        }
        void UpdateTheme(FrameworkElement sender, object args) => dialog.RequestedTheme = root.ActualTheme;
        root.ActualThemeChanged += UpdateTheme;
        try
        {
            var shown = dialog.ShowAsync();
            // Cancellation dismisses on the owning dispatcher, then awaits native Closed.
            using var registration = cancellationToken.Register(() => Dismiss(dialog));
            var result = await shown.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return result == ContentDialogResult.Primary
                ? new(DfuiDialogStatus.Accepted, text?.Text, acceptedNumber)
                : new(DfuiDialogStatus.Dismissed);
        }
        finally { root.ActualThemeChanged -= UpdateTheme; }
    }

    private void Dismiss(ContentDialog dialog)
        => Dispatch(() => dialog.Hide());

    private void Dispatch(Action action)
    {
        try
        {
            // Use the host bridge and a managed closure. Passing a WinRT instance method
            // directly as DispatcherQueueHandler can attempt to unwrap it as a COM delegate.
            var pending = dispatcher.EnqueueAsync(action);
            _ = pending.ContinueWith(task => logger.LogWarning(task.Exception, "The window dialog could not be dismissed"),
                CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
        catch (Exception error)
        {
            // Cancellation callbacks must not throw through CancellationTokenSource.Cancel
            // and prevent other window-owned operations from receiving shutdown.
            logger.LogWarning(error, "The window dispatcher is unavailable while dismissing a dialog");
        }
    }

    private void ApplyStyle(FrameworkElement element, string key)
    {
        if (root.Resources.TryGetValue(key, out var local) && local is Style localStyle) element.Style = localStyle;
        else if (Application.Current.Resources.TryGetValue(key, out var global) && global is Style globalStyle) element.Style = globalStyle;
    }
}
