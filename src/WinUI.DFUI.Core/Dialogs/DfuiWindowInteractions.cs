using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Dialogs;

public enum DfuiFilePickerKind { OpenFile, SaveFile, Folder, SaveFilePath }

public sealed class DfuiFilePickerRequest
{
    public DfuiFilePickerKind Kind { get; init; }
    public IReadOnlyList<string> Extensions { get; init; } = ["*"];
    public bool AllowMultiple { get; init; }
    public string SuggestedFileName { get; init; } = "";
    public string FileTypeDescription { get; init; } = "";
    public string CommitButtonText { get; init; } = "";

    internal DfuiFilePickerRequest Capture()
    {
        ArgumentNullException.ThrowIfNull(Extensions);
        var extensions = Extensions.ToArray();
        if (!Enum.IsDefined(Kind) || extensions.Length is < 1 or > 32 ||
            extensions.Distinct(StringComparer.OrdinalIgnoreCase).Count() != extensions.Length ||
            extensions.Any(extension => !ValidExtension(extension)) ||
            Kind is DfuiFilePickerKind.SaveFile or DfuiFilePickerKind.SaveFilePath && extensions.Contains("*") ||
            Kind != DfuiFilePickerKind.OpenFile && AllowMultiple ||
            SuggestedFileName is null || FileTypeDescription is null || CommitButtonText is null ||
            SuggestedFileName.Length > 240 || SuggestedFileName.Any(character => char.IsControl(character) || "\\/:*?\"<>|".Contains(character)))
            throw new ArgumentException("The file picker request is invalid.");
        return new() { Kind = Kind, Extensions = Array.AsReadOnly(extensions), AllowMultiple = AllowMultiple,
            SuggestedFileName = SuggestedFileName, FileTypeDescription = FileTypeDescription, CommitButtonText = CommitButtonText };
    }

    private static bool ValidExtension(string? extension) => extension == "*" || extension is { Length: > 1 and <= 32 }
        && extension[0] == '.' && extension[^1] != '.'
        && extension.Skip(1).All(character => char.IsLetterOrDigit(character) || character is '.' or '_' or '-');
}

public sealed class DfuiFilePickerResult
{
    public DfuiFilePickerResult(DfuiDialogStatus status, IReadOnlyList<string>? paths = null)
    {
        var captured = paths?.ToArray() ?? [];
        if (!Enum.IsDefined(status) || captured.Any(string.IsNullOrWhiteSpace) ||
            status == DfuiDialogStatus.Accepted && captured.Length == 0 ||
            status != DfuiDialogStatus.Accepted && captured.Length != 0)
            throw new ArgumentException("The file picker result is invalid.");
        Status = status;
        Paths = Array.AsReadOnly(captured);
    }
    public DfuiDialogStatus Status { get; }
    public IReadOnlyList<string> Paths { get; }
}

public sealed class DfuiBusyRequest
{
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public bool AllowCancellation { get; init; } = true;
}

/// <summary>Optional presenter capability for pickers and busy dialogs. All methods run on
/// the owning dispatcher and must wait for native dismissal before completing.</summary>
public interface IDfuiInteractionPresenter : IDfuiDialogPresenter
{
    Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken);
    /// <summary>Invoke operation after the modal surface is open, then await it before dismissal.
    /// The supplied delegate already schedules user work off the UI thread.</summary>
    Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}

internal static class DfuiBusyOperation
{
    public static async Task<DfuiDialogStatus> PresentAsync(IDfuiDialogPresenter presenter, DfuiBusyRequest request,
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken, ILogger logger)
    {
        if (presenter is not IDfuiInteractionPresenter interactions)
            throw new NotSupportedException("The window presenter does not support busy operations.");
        Task? work = null;
        using var presentationFailed = new CancellationTokenSource();
        int started = 0;
        async Task Run(CancellationToken userCancellation)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, userCancellation, presentationFailed.Token);
            await Task.Run(() => operation(linked.Token), linked.Token).ConfigureAwait(false);
        }
        Task Start(CancellationToken userCancellation)
        {
            if (Interlocked.Exchange(ref started, 1) != 0)
                throw new InvalidOperationException("A busy operation can only be started once.");
            return work = Run(userCancellation);
        }
        DfuiDialogStatus status = DfuiDialogStatus.Dismissed;
        Exception? presentationError = null;
        try { status = await interactions.RunBusyAsync(request, Start, cancellationToken).ConfigureAwait(true); }
        catch (Exception error)
        {
            presentationError = error;
            try { presentationFailed.Cancel(); }
            catch (AggregateException failure) { logger.LogWarning(failure, "A busy operation cancellation callback failed after presentation failure"); }
        }
        if (work is not null)
        {
            try { await work.ConfigureAwait(true); }
            catch (OperationCanceledException) when (presentationError is not null) { }
            catch (OperationCanceledException) when (presentationError is null && status == DfuiDialogStatus.Dismissed && !cancellationToken.IsCancellationRequested) { }
        }
        if (presentationError is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(presentationError).Throw();
        if (status == DfuiDialogStatus.Accepted && work is null)
            throw new InvalidOperationException("The presenter accepted a busy operation without starting it.");
        return status;
    }
}
