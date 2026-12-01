using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WinUI.DFUI.Security;

/// <summary>Checks the active, unlocked host session before a protected operation.</summary>
public interface IDfuiAuthorizationService
{
    bool IsAuthorized(DfuiRole requiredRole = DfuiRole.None, string? requiredPermission = null);
}

/// <summary>Maps an authenticated session to one named permission. Implementations should evaluate local state.</summary>
public interface IDfuiAuthorizationPolicy
{
    bool Allows(DfuiUserSession session, string permission);
}

/// <summary>Role grants used by the default policy. Permission names are ordinal and case-sensitive.</summary>
public sealed class DfuiAuthorizationOptions
{
    internal Dictionary<string, DfuiRole> MinimumRoles { get; } = new(StringComparer.Ordinal);

    /// <summary>Grants each permission to this role and higher roles. Repeated grants are additive.</summary>
    public void Grant(DfuiRole minimumRole, params string[] permissions)
    {
        if (!Enum.IsDefined(minimumRole) || minimumRole == DfuiRole.None)
            throw new ArgumentOutOfRangeException(nameof(minimumRole));
        ArgumentNullException.ThrowIfNull(permissions);
        foreach (var permission in permissions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(permission);
            if (permission.AsSpan().Trim().Length != permission.Length)
                throw new ArgumentException("Permission names cannot have surrounding whitespace.", nameof(permissions));
        }

        foreach (var permission in permissions)
        {
            if (!MinimumRoles.TryGetValue(permission, out var existing) || minimumRole < existing)
                MinimumRoles[permission] = minimumRole;
        }
    }
}

internal sealed class DfuiRoleAuthorizationPolicy(IOptions<DfuiAuthorizationOptions> options) : IDfuiAuthorizationPolicy
{
    private readonly FrozenDictionary<string, DfuiRole> _minimumRoles =
        options.Value.MinimumRoles.ToFrozenDictionary(StringComparer.Ordinal);

    public bool Allows(DfuiUserSession session, string permission) =>
        Enum.IsDefined(session.Role) && _minimumRoles.TryGetValue(permission, out var minimum) && session.Role >= minimum;
}

internal sealed class DfuiAuthorizationService(
    IDfuiAuthService auth,
    IDfuiAuthorizationPolicy policy,
    ILogger<DfuiAuthorizationService> logger) : IDfuiAuthorizationService
{
    public bool IsAuthorized(DfuiRole requiredRole = DfuiRole.None, string? requiredPermission = null)
    {
        if (requiredRole == DfuiRole.None && string.IsNullOrEmpty(requiredPermission))
            return true;
        if (!Enum.IsDefined(requiredRole) || auth.IsLocked || auth.CurrentSession is not { } session)
            return false;
        if (requiredRole != DfuiRole.None && !auth.HasRole(requiredRole))
            return false;
        if (string.IsNullOrEmpty(requiredPermission))
            return true;
        if (requiredPermission.AsSpan().Trim().Length != requiredPermission.Length)
            return false;

        try
        {
            return policy.Allows(session, requiredPermission) && !auth.IsLocked && Equals(auth.CurrentSession, session);
        }
        catch (Exception error)
        {
            logger.LogError(error, "DFUI authorization policy could not evaluate {Permission}", requiredPermission);
            return false;
        }
    }
}
