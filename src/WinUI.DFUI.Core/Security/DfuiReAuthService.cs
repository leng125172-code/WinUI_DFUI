// ============================================================================
// 文件名称 / File Name   : DfuiReAuthService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ReAuthService 中的身份验证和会话权限。
//                          Handles identity and session permissions in ReAuthService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthService 的数据边界。
//                          Coordinates data exchanged with ReAuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

internal sealed class DfuiReAuthService(IDfuiDialogService dialogs, IDfuiAuthService auth,
    IDfuiAuthenticator authenticator, IDfuiAuthorizationPolicy policy, IEnumerable<IDfuiReAuthAuditSink> auditSinks,
    TimeProvider clock, IOptions<DfuiReAuthOptions> options, ILogger<DfuiReAuthService> logger) : IDfuiReAuthService
{
    private readonly IDfuiReAuthAuditSink[] _audit = auditSinks.ToArray();
    private readonly SemaphoreSlim _validationGate = new(1, 1);
    private readonly DfuiReAuthOptions _options = options.Value;
    private int _failures;
    private long? _lockedAt;

    /// <summary>
    /// 在 DfuiReAuthService 中执行 Verify，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates verify in DfuiReAuthService, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 VerifyAsync 的处理结果。 / Await for the result of verify.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Exchange(ref started, 1) != 0</c>。 / Rejected when a guard holds, including <c>Interlocked.Exchange(ref started, 1) != 0</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task<DfuiReAuthResult> VerifyAsync(string windowId, DfuiReAuthRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        using var guard = new SessionGuard(auth);
        var ownerWindow = dialogs.FindWindow(windowId);
        var operatorSession = guard.Operator;
        var attempt = Guid.NewGuid();
        string claimed = "";
        DfuiReAuthResult? verified = null;
        int started = 0;

        Task<DfuiReAuthResult> Verify(DfuiLoginRequest credentials, CancellationToken presenterToken)
        {
            if (Interlocked.Exchange(ref started, 1) != 0)
                throw new InvalidOperationException("A reauthentication dialog can submit credentials only once.");
            return VerifyCredentialsAsync(credentials, presenterToken);
        }

        async Task<DfuiReAuthResult> VerifyCredentialsAsync(DfuiLoginRequest credentials, CancellationToken presenterToken)
        {
            // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
            // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, presenterToken);
            var token = linked.Token;
            token.ThrowIfCancellationRequested();
            if (credentials is null || credentials.Kind != DfuiLoginKind.Password ||
                string.IsNullOrWhiteSpace(credentials.Identifier) || credentials.Identifier.Length > 128 ||
                credentials.Identifier.Any(char.IsControl) || string.IsNullOrEmpty(credentials.SecretOrCode) || credentials.SecretOrCode.Length > 4096)
                return verified = new(DfuiReAuthStatus.Denied, operatorSession);
            claimed = credentials.Identifier.Trim();
            if (!guard.IsCurrent) return verified = new(DfuiReAuthStatus.SessionChanged, operatorSession);
            await _validationGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (!guard.IsCurrent) return verified = new(DfuiReAuthStatus.SessionChanged, operatorSession);
                if (_lockedAt is { } lockedAt && clock.GetElapsedTime(lockedAt) < _options.LockoutDuration)
                    return verified = new(DfuiReAuthStatus.LockedOut, operatorSession);
                _lockedAt = null;
                // The authenticator may perform synchronous work before its first await.
                // Never execute that work on the presenter's UI dispatcher.
                var login = await Task.Run(() => authenticator.AuthenticateAsync(credentials, token), token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (!guard.IsCurrent) return verified = new(DfuiReAuthStatus.SessionChanged, operatorSession);
                var reviewer = login?.Succeeded == true ? login.Session : null;
                if (reviewer is null || !Enum.IsDefined(reviewer.Role) || string.IsNullOrWhiteSpace(reviewer.Account))
                    return Denied(null);
                bool allowed = !string.Equals(reviewer.Account.Trim(), operatorSession!.Account.Trim(), StringComparison.OrdinalIgnoreCase)
                    && reviewer.Role >= request.RequiredRole
                    && (request.RequiredPermission is null || policy.Allows(reviewer, request.RequiredPermission));
                if (!guard.IsCurrent) return verified = new(DfuiReAuthStatus.SessionChanged, operatorSession, reviewer);
                if (!allowed) return Denied(reviewer);
                _failures = 0;
                return verified = new(DfuiReAuthStatus.Approved, operatorSession, reviewer);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception error)
            {
                // Custom validators may put submitted secrets in exception messages.
                logger.LogWarning("DFUI review validation unavailable ({ExceptionType})", error.GetType().Name);
                return verified = new(DfuiReAuthStatus.Unavailable, operatorSession);
            }
            finally { _validationGate.Release(); }

            DfuiReAuthResult Denied(DfuiUserSession? reviewer)
            {
                if (++_failures >= _options.MaxFailedAttempts) { _lockedAt = clock.GetTimestamp(); _failures = 0; }
                return verified = new(DfuiReAuthStatus.Denied, operatorSession, reviewer);
            }
        }

        DfuiReAuthResult result;
        if (!guard.IsCurrent) result = new(DfuiReAuthStatus.SessionChanged, operatorSession);
        else if (ownerWindow is not IDfuiReAuthQueue queue)
            result = new(DfuiReAuthStatus.WindowClosed, operatorSession);
        else
        {
            try
            {
                var presented = await queue.EnqueueReAuthAsync(request, Verify, cancellationToken).ConfigureAwait(false);
                // Only the result produced by this attempt's validator can approve an action.
                result = presented.Status == DfuiReAuthStatus.Approved
                    ? verified?.Status == DfuiReAuthStatus.Approved && presented == verified
                        ? verified : new(DfuiReAuthStatus.Unavailable, operatorSession)
                    : new(Enum.IsDefined(presented.Status) ? presented.Status : DfuiReAuthStatus.Unavailable,
                        operatorSession, verified?.Reviewer);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                if (verified is not null)
                    await RecordAsync(verified.Status == DfuiReAuthStatus.Approved
                        ? verified with { Status = DfuiReAuthStatus.Dismissed } : verified).ConfigureAwait(false);
                throw;
            }
            catch (Exception error)
            {
                logger.LogWarning("DFUI review presentation unavailable ({ExceptionType})", error.GetType().Name);
                result = new(DfuiReAuthStatus.Unavailable, operatorSession, verified?.Reviewer);
            }
        }
        if (result.Status == DfuiReAuthStatus.Approved && Invalidated() is { } beforeAudit)
            result = result with { Status = beforeAudit };
        if (!await RecordAsync(result).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            return result with { Status = DfuiReAuthStatus.AuditFailed };
        }
        // Recheck after IO as well: a lock/sign-out while the audit commits invalidates approval.
        if (result.Status == DfuiReAuthStatus.Approved && Invalidated() is { } afterAudit)
        {
            result = result with { Status = afterAudit };
            if (!await RecordAsync(result).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                return result with { Status = DfuiReAuthStatus.AuditFailed };
            }
        }
        cancellationToken.ThrowIfCancellationRequested();
        return result;

        DfuiReAuthStatus? Invalidated() => cancellationToken.IsCancellationRequested ? DfuiReAuthStatus.Dismissed
            : !ReferenceEquals(ownerWindow, dialogs.FindWindow(windowId))
            ? DfuiReAuthStatus.WindowClosed : !guard.IsCurrent ? DfuiReAuthStatus.SessionChanged : null;

        async Task<bool> RecordAsync(DfuiReAuthResult decision)
        {
            var record = new DfuiReAuthAuditRecord(attempt, clock.GetUtcNow(), operatorSession, decision.Reviewer,
                claimed, request.Action, request.Target, decision.Status);
            using var deadline = new CancellationTokenSource(_options.AuditTimeout, clock);
            try
            {
                return await Task.Run(async () =>
                {
                    logger.LogInformation("DFUI review {AttemptId}: operator {Operator} ({OperatorRole}), reviewer {Reviewer} ({ReviewerRole}), claimed account {ClaimedReviewer}, action {Action}, target {Target}, decision {Status}",
                        record.AttemptId, record.Operator?.Account, record.Operator?.Role, record.Reviewer?.Account, record.Reviewer?.Role,
                        record.ClaimedReviewer, record.Action, record.Target, record.Status);
                    // Logging alone is not evidence of a durable commit. An application must
                    // register a confirming audit sink, or enable the optional SQLite audit module.
                    if (_audit.Length == 0)
                    {
                        logger.LogError("DFUI review audit has no confirming sink for attempt {AttemptId}", attempt);
                        return false;
                    }
                    foreach (var sink in _audit) await sink.RecordAsync(record, deadline.Token).ConfigureAwait(false);
                    return true;
                }, deadline.Token).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                logger.LogError("DFUI review audit failed for attempt {AttemptId} ({ExceptionType})", attempt, error.GetType().Name);
                return false;
            }
        }
    }

    private sealed class SessionGuard : IDisposable
    {
        private readonly IDfuiAuthService _auth;
        private readonly long? _revision;
        private int _changed;
        /// <summary>
        /// 供 SessionGuard 处理身份验证和会话权限时使用的 Operator，按 DfuiUserSession? 契约传递。
        /// <para>Carries operator as DfuiUserSession? for identity and session permissions in SessionGuard.</para>
        /// </summary>
        public DfuiUserSession? Operator { get; }

        /// <summary>
        /// 为 SessionGuard 绑定本次使用的依赖与初始条件（auth）。
        /// <para>Initializes SessionGuard with the supplied auth context.</para>
        /// </summary>
        /// <param name="auth">用于初始化 Operator 的 IDfuiAuthService 值。 / IDfuiAuthService value used to initialize Operator.</param>
        public SessionGuard(IDfuiAuthService auth)
        {
            _auth = auth;
            auth.SessionChanged += OnSession;
            auth.LockStateChanged += OnLock;
            _revision = (auth as IDfuiSessionRevision)?.Revision;
            Operator = auth.CurrentSession;
        }
        /// <summary>
        /// 供 SessionGuard 核对 Is Current 的当前观测值，并发更新后应重新读取。
        /// <para>Observed is current in SessionGuard. Read again after concurrent updates.</para>
        /// </summary>
        public bool IsCurrent => Volatile.Read(ref _changed) == 0 && Operator is not null && !_auth.IsLocked
            && ReferenceEquals(Operator, _auth.CurrentSession)
            && (_revision is null || (_auth as IDfuiSessionRevision)?.Revision == _revision);
        private void OnSession(object? sender, DfuiUserSession? session) => Interlocked.Exchange(ref _changed, 1);
        private void OnLock(object? sender, bool locked) { if (locked) Interlocked.Exchange(ref _changed, 1); }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            _auth.SessionChanged -= OnSession;
            _auth.LockStateChanged -= OnLock;
        }
    }
}
