using Microsoft.Extensions.Logging;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

internal static class DfuiReAuthOperation
{
    public static async Task<DfuiReAuthResult> PresentAsync(IDfuiDialogPresenter presenter, DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken, ILogger logger)
    {
        if (presenter is not IDfuiReAuthPresenter review) return new(DfuiReAuthStatus.Unavailable);
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var gate = new object();
        bool ended = false;
        Task<DfuiReAuthResult>? pending = null;
        Task<DfuiReAuthResult> Start(DfuiLoginRequest credentials, CancellationToken token)
        {
            lock (gate)
            {
                if (ended || pending is not null) throw new InvalidOperationException("The reauthentication submission is no longer available.");
                async Task<DfuiReAuthResult> Run()
                {
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(closing.Token, token);
                    return await verify(credentials, linked.Token).ConfigureAwait(false);
                }
                return pending = Run();
            }
        }
        try { return await review.ShowReAuthAsync(request, Start, cancellationToken).ConfigureAwait(true); }
        finally
        {
            Task<DfuiReAuthResult>? active;
            lock (gate) { ended = true; active = pending; }
            try { closing.Cancel(); }
            catch (AggregateException error) { logger.LogWarning("A review cancellation callback failed ({ExceptionType})", error.GetType().Name); }
            if (active is not null)
            {
                try { await active.ConfigureAwait(true); }
                catch (OperationCanceledException) when (closing.IsCancellationRequested) { }
            }
        }
    }
}
