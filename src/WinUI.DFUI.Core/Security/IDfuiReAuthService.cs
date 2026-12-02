using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

public enum DfuiReAuthStatus { Approved, Denied, Dismissed, QueueFull, WindowClosed, SessionChanged, Unavailable, AuditFailed, LockedOut }

/// <summary>Host-wide protection for the separate reviewer credential endpoint.</summary>
public sealed class DfuiReAuthOptions
{
    public int MaxFailedAttempts { get; set; } = 5;
    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(1);
    /// <summary>Independent audit deadline; page cancellation must not erase a decision already made.</summary>
    public TimeSpan AuditTimeout { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>Captions and policy for one action. Credentials are collected only when the queued surface opens.</summary>
public sealed class DfuiReAuthRequest
{
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Action { get; init; } = "";
    public string Target { get; init; } = "";
    public DfuiRole RequiredRole { get; init; } = DfuiRole.Engineer;
    public string? RequiredPermission { get; init; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 256 || Message is null || Message.Length > 4096 ||
            !ValidName(Action) || !ValidName(Target) || !Enum.IsDefined(RequiredRole) ||
            RequiredPermission is not null && !ValidName(RequiredPermission) ||
            RequiredRole == DfuiRole.None && RequiredPermission is null)
            throw new ArgumentException("The reauthentication request is invalid.");
    }

    private static bool ValidName(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 256
        && value.AsSpan().Trim().Length == value.Length && !value.Any(char.IsControl);
}

/// <summary>A verification outcome, never a replacement operator session or a reusable authorization token.</summary>
public sealed record DfuiReAuthResult(DfuiReAuthStatus Status, DfuiUserSession? Operator = null, DfuiUserSession? Reviewer = null);

/// <summary>Credential-free decision audit. ClaimedReviewer is unverified input unless Reviewer is present.</summary>
public sealed record DfuiReAuthAuditRecord(Guid AttemptId, DateTimeOffset TimestampUtc, DfuiUserSession? Operator,
    DfuiUserSession? Reviewer, string ClaimedReviewer, string Action, string Target, DfuiReAuthStatus Status);

/// <summary>Every registered sink must confirm the decision before approval is returned. Do not retain credentials.</summary>
public interface IDfuiReAuthAuditSink
{
    Task RecordAsync(DfuiReAuthAuditRecord record, CancellationToken cancellationToken = default);
}

/// <summary>Optional capability for custom auth services. Increment on every session or lock invalidation,
/// including transitions whose UI events have not yet been dispatched.</summary>
public interface IDfuiSessionRevision
{
    long Revision { get; }
}

/// <summary>Verifies a different reviewer without signing out, navigating, or changing the active operator.</summary>
public interface IDfuiReAuthService
{
    Task<DfuiReAuthResult> VerifyAsync(string windowId, DfuiReAuthRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Optional window presenter capability. Invoke verify at most once, while the modal is open,
/// and await both verification and native closure. Cancellation must not abandon an active validator.</summary>
public interface IDfuiReAuthPresenter : IDfuiDialogPresenter
{
    Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken);
}

public static class DfuiReAuthRegistration
{
    public static IServiceCollection AddDfuiReAuth(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiDialogs();
        services.AddOptions<DfuiReAuthOptions>().Validate(options => options.MaxFailedAttempts > 0 && options.LockoutDuration > TimeSpan.Zero
            && options.AuditTimeout > TimeSpan.Zero && options.AuditTimeout.TotalMilliseconds < uint.MaxValue,
            "Reviewer authentication requires positive limits and a supported positive audit deadline.");
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDfuiReAuthService, DfuiReAuthService>();
        return services;
    }
}

internal interface IDfuiReAuthQueue
{
    Task<DfuiReAuthResult> EnqueueReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken);
}

