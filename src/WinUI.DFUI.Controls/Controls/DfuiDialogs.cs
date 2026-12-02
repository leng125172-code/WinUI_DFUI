using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

/// <summary>Resolves the dialog queue attached to a managed window's original root.</summary>
public static class DfuiDialogs
{
    internal static readonly DependencyProperty ContextProperty = DependencyProperty.RegisterAttached(
        "Context", typeof(object), typeof(DfuiDialogs), new PropertyMetadata(null));

    public static IDfuiDialogWindow? FindWindowContext(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current.GetValue(ContextProperty) is IDfuiDialogWindow context) return context;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}

internal sealed class DialogWindowContribution(IDfuiDialogService dialogs, ILogger<DialogWindowContribution> logger) : IDfuiWindowContribution
{
    public void Attach(Window window, FrameworkElement root)
    {
        var dispatcher = new DfuiDispatcher();
        dispatcher.Attach(window.DispatcherQueue);
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var context = dialogs.AttachWindow(Guid.NewGuid().ToString("N"), dispatcher, new NativeDialogPresenter(root, dispatcher, logger, hwnd));
        root.SetValue(DfuiDialogs.ContextProperty, context);
    }

    public void Detach(Window window, FrameworkElement root)
    {
        var context = root.GetValue(DfuiDialogs.ContextProperty) as IDfuiDialogWindow;
        root.ClearValue(DfuiDialogs.ContextProperty);
        context?.Dispose();
    }
}

internal sealed partial class NativeDialogPresenter(FrameworkElement root, IDfuiDispatcher dispatcher, ILogger logger, nint hwnd) : IDfuiInteractionPresenter
{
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
