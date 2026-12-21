// ============================================================================
// 文件名称 / File Name   : NativeDialogPresenter.WindowInteractions.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 NativeWindowInteractions.cs / Renamed from NativeWindowInteractions.cs to identify the partial type
// 功能说明 / Description : 将文件选择器和可取消的忙碌提示绑定到当前窗口。
//                          Binds file pickers and cancellable busy dialogs to the current window.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NativeDialogPresenter。
//                          Map view data and interaction results to NativeDialogPresenter.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">窗口句柄无效或 XamlRoot 尚未加载。 / The window handle is invalid or the XamlRoot has not loaded.</exception>
    /// <exception cref="OperationCanceledException">调用方已请求取消。 / The caller requested cancellation.</exception>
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

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">忙碌提示所在窗口尚未加载 XamlRoot。 / The host window has no loaded XamlRoot.</exception>
    /// <exception cref="OperationCanceledException">调用方已请求取消。 / The caller requested cancellation.</exception>
    public async Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (root.XamlRoot is null) throw new InvalidOperationException("The busy dialog window is unavailable.");
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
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
