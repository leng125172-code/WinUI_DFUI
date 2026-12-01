using WinUI.DFUI.Localization;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Storage;

internal static class SqliteText
{
    private static readonly DfuiStringCatalog Strings = new(typeof(SqliteText).Assembly);

    public static string Get(string key) => Strings.Get(key);
}

internal sealed class DfuiSqliteStartupTask(IDfuiSqliteStore sqlite) : IDfuiStartupTask
{
    public const string StageName = "DfuiSqlite";
    public string Name => StageName;
    public IReadOnlyList<string> DependsOn => ["DfuiStorage"];

    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new(0, SqliteText.Get("SqliteLoading")));
        await sqlite.InitializeAsync(cancellationToken).ConfigureAwait(false);
        progress.Report(new(1, SqliteText.Get("SqliteReady")));
    }
}

internal sealed class DfuiAuditSessionTask(IDfuiAuditStore audit, IDfuiAuthService auth, ILogger<DfuiAuditSessionTask> logger)
    : IDfuiStartupTask, IDisposable
{
    private int _attached;
    private DfuiUserSession? _legacySession;

    public string Name => "DfuiAudit";
    public double Weight => .25;
    public IReadOnlyList<string> DependsOn => [DfuiSqliteStartupTask.StageName];

    public Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Interlocked.Exchange(ref _attached, 1) != 0)
            return Task.CompletedTask;

        if (auth is IDfuiSessionTransitions transitions)
            transitions.SessionTransitioned += OnTransition;
        else
        {
            _legacySession = auth.CurrentSession;
            auth.SessionChanged += OnLegacySession;
        }
        auth.LockStateChanged += OnLock;
        progress.Report(new(1, SqliteText.Get("AuditReady")));
        return Task.CompletedTask;
    }

    private void OnTransition(object? sender, DfuiSessionChangedEventArgs transition) =>
        AuditTransition(transition.Previous, transition.Current, transition.Reason);

    private void OnLegacySession(object? sender, DfuiUserSession? session) =>
        AuditTransition(Interlocked.Exchange(ref _legacySession, session), session,
            session is null ? DfuiSessionChangeReason.SignOut : DfuiSessionChangeReason.SignIn);

    private void AuditTransition(DfuiUserSession? previous, DfuiUserSession? current, DfuiSessionChangeReason reason)
    {
        if (current is not null)
            Record(current, "SignIn", current.Shift);
        else if (previous is not null)
            Record(previous, "SignOut", reason == DfuiSessionChangeReason.Expired ? SqliteText.Get("AuditSessionExpired") : SqliteText.Get("AuditSignedOut"));
    }

    private void OnLock(object? sender, bool locked)
    {
        if (locked && auth.CurrentSession is { } current)
            Record(current, "Lock", SqliteText.Get("AuditWorkbenchLocked"));
    }

    private void Record(DfuiUserSession session, string action, string detail)
    {
        if (!audit.EnqueueAudit(session.Account, session.Role.ToString(), action, "Workbench", detail))
            logger.LogError("DFUI could not submit the {Action} session audit", action);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _attached, 0) == 0)
            return;
        if (auth is IDfuiSessionTransitions transitions)
            transitions.SessionTransitioned -= OnTransition;
        else
            auth.SessionChanged -= OnLegacySession;
        auth.LockStateChanged -= OnLock;
    }
}
