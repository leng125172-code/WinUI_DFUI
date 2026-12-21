// ============================================================================
// 文件名称 / File Name   : DfuiAuditSessionTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteStartupTasks.cs 拆分 / Extracted from DfuiSqliteStartupTasks.cs
// 功能说明 / Description : 为 DfuiSqliteStartupTasks 提供 ExecuteAsync, OnTransition, AuditTransition 操作，调用范围由 DfuiAuditSessionTask 限定。
//                          Provides ExecuteAsync, OnTransition, AuditTransition operations for DfuiSqliteStartupTasks through DfuiAuditSessionTask.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStartupTasks 的数据边界。
//                          Coordinates data exchanged with SqliteStartupTasks in Storage.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiAuditSessionTask(IDfuiAuditStore audit, IDfuiAuthService auth, ILogger<DfuiAuditSessionTask> logger)
    : IDfuiStartupTask, IDisposable
{
    private int _attached;
    private DfuiUserSession? _legacySession;

    /// <summary>
    /// 供 DfuiAuditSessionTask 处理启动过程时使用的 Name，按 string 契约传递。
    /// <para>Carries name as string for startup sequencing in DfuiAuditSessionTask.</para>
    /// </summary>
    public string Name => "DfuiAudit";
    /// <summary>
    /// 由当前实例的 <c>.25</c> 计算，读取时以 DfuiAuditSessionTask 的状态为准。
    /// <para>Derived from <c>.25</c> in the current DfuiAuditSessionTask context.</para>
    /// </summary>
    public double Weight => .25;
    /// <summary>
    /// 由当前实例的 <c>[DfuiSqliteStartupTask.StageName]</c> 计算，读取时以 DfuiAuditSessionTask 的状态为准。
    /// <para>Derived from <c>[DfuiSqliteStartupTask.StageName]</c> in the current DfuiAuditSessionTask context.</para>
    /// </summary>
    public IReadOnlyList<string> DependsOn => [DfuiSqliteStartupTask.StageName];

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiAuditSessionTask 中调度 Execute，调用方需要观察异步结果及异常。
    /// <para>Coordinates execute in DfuiAuditSessionTask. Observe completion and failures through the returned operation.</para>
    /// </remarks>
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

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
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
