using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Dialogs;
using Windows.Foundation;
using Windows.Storage.Pickers;

namespace WinUI.DFUI.Controls;

internal sealed partial class NativeDialogPresenter
{
    public async Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (hwnd == 0 || root.XamlRoot is null) throw new InvalidOperationException("The picker owner window is unavailable.");
        if (request.Kind == DfuiFilePickerKind.SaveFilePath)
        {
            // Unlike the legacy StorageFile picker, this only selects a path. The export
            // can therefore publish atomically without a picker-created empty file.
            var picker = new Microsoft.Windows.Storage.Pickers.FileSavePicker(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd))
            { SuggestedFileName = request.SuggestedFileName, DefaultFileExtension = request.Extensions[0], ShowOverwritePrompt = true };
            picker.FileTypeChoices.Add(request.FileTypeDescription.Length == 0 ? ControlsText.Get("DialogFiles") : request.FileTypeDescription, request.Extensions.ToList());
            if (request.CommitButtonText.Length != 0) picker.CommitButtonText = request.CommitButtonText;
            var operation = picker.PickSaveFileAsync();
            using var cancel = cancellationToken.Register(() => Dispatch(() => operation.Cancel()));
            var result = await operation.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return result is null ? new(DfuiDialogStatus.Dismissed) : new(DfuiDialogStatus.Accepted, [result.Path]);
        }
        if (request.Kind == DfuiFilePickerKind.Folder)
        {
            var picker = new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            picker.FileTypeFilter.Add("*");
            if (request.CommitButtonText.Length != 0) picker.CommitButtonText = request.CommitButtonText;
            var operation = picker.PickSingleFolderAsync();
            using var cancel = cancellationToken.Register(() => Dispatch(() => operation.Cancel()));
            var folder = await operation.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return folder is null ? new(DfuiDialogStatus.Dismissed) : new(DfuiDialogStatus.Accepted, [folder.Path]);
        }
        if (request.Kind == DfuiFilePickerKind.SaveFile)
        {
            var picker = new FileSavePicker { SuggestedFileName = request.SuggestedFileName };
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            picker.FileTypeChoices.Add(request.FileTypeDescription.Length == 0 ? ControlsText.Get("DialogFiles") : request.FileTypeDescription,
                request.Extensions.ToList());
            if (request.CommitButtonText.Length != 0) picker.CommitButtonText = request.CommitButtonText;
            var operation = picker.PickSaveFileAsync();
            using var cancel = cancellationToken.Register(() => Dispatch(() => operation.Cancel()));
            var file = await operation.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return file is null ? new(DfuiDialogStatus.Dismissed) : new(DfuiDialogStatus.Accepted, [file.Path]);
        }
        var openPicker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(openPicker, hwnd);
        foreach (var extension in request.Extensions) openPicker.FileTypeFilter.Add(extension);
        if (request.CommitButtonText.Length != 0) openPicker.CommitButtonText = request.CommitButtonText;
        if (request.AllowMultiple)
        {
            var operation = openPicker.PickMultipleFilesAsync();
            using var cancel = cancellationToken.Register(() => Dispatch(() => operation.Cancel()));
            var files = await operation.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return files.Count == 0 ? new(DfuiDialogStatus.Dismissed) : new(DfuiDialogStatus.Accepted, files.Select(file => file.Path).ToArray());
        }
        else
        {
            var operation = openPicker.PickSingleFileAsync();
            using var cancel = cancellationToken.Register(() => Dispatch(() => operation.Cancel()));
            var file = await operation.AsTask().ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            return file is null ? new(DfuiDialogStatus.Dismissed) : new(DfuiDialogStatus.Accepted, [file.Path]);
        }
    }

    public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (root.XamlRoot is null) throw new InvalidOperationException("The busy dialog window is unavailable.");
        using var workCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var busy = new IndustrialStateView { State = IndustrialViewState.Busy,
            Description = request.Message, MinWidth = 240, MinHeight = 120 };
        AutomationProperties.SetAutomationId(busy, "Dfui.BusyState");
        var dialog = new ContentDialog { XamlRoot = root.XamlRoot, RequestedTheme = root.ActualTheme, Title = request.Title,
            Content = busy, CloseButtonText = request.AllowCancellation ? ControlsText.Get("DialogCancel") : "", DefaultButton = ContentDialogButton.None };
        ApplyStyle(dialog, "DfContentDialog");
        AutomationProperties.SetAutomationId(dialog, "Dfui.BusyDialog");
        bool canClose = false;
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void CancelWork()
        {
            try { workCancellation.Cancel(); }
            catch (AggregateException error) { logger.LogWarning(error, "A busy operation cancellation callback failed"); }
        }
        dialog.Opened += (_, _) => opened.TrySetResult();
        dialog.CloseButtonClick += (_, args) => { args.Cancel = true; CancelWork(); };
        dialog.Closing += (_, args) =>
        {
            if (canClose) return;
            args.Cancel = true;
            if (request.AllowCancellation) CancelWork();
        };
        void UpdateTheme(FrameworkElement sender, object args) => dialog.RequestedTheme = root.ActualTheme;
        root.ActualThemeChanged += UpdateTheme;
        Task<ContentDialogResult>? shown = null;
        try
        {
            shown = dialog.ShowAsync().AsTask();
            if (await Task.WhenAny(opened.Task, shown).ConfigureAwait(true) == shown)
            {
                await shown.ConfigureAwait(true);
                cancellationToken.ThrowIfCancellationRequested();
                return DfuiDialogStatus.Dismissed;
            }
            try
            {
                await operation(workCancellation.Token).ConfigureAwait(true);
                cancellationToken.ThrowIfCancellationRequested();
                return workCancellation.IsCancellationRequested ? DfuiDialogStatus.Dismissed : DfuiDialogStatus.Accepted;
            }
            catch (OperationCanceledException) when (workCancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            { return DfuiDialogStatus.Dismissed; }
        }
        finally
        {
            canClose = true;
            try
            {
                if (shown is not null)
                {
                    Dismiss(dialog);
                    await shown.ConfigureAwait(true);
                }
            }
            finally { root.ActualThemeChanged -= UpdateTheme; }
        }
    }
}
