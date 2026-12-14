using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Demo;

/// <summary>
/// Simulated industrial MES credential authenticator for the DFUI Demo.
/// Supports Password (OP-01 / ENG-02 / ADM-01, password 123456), Verification Code (202688), and QR Scan.
/// </summary>
public sealed class DemoAuthenticator : IDfuiAuthenticator
{
    private static readonly Dictionary<string, (string Name, DfuiRole Role, string Shift)> Directory =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["OP-01"] = (DemoText.Get("DemoOperatorName"), DfuiRole.Operator, DemoText.Get("DemoOperatorShift")),
            ["ENG-02"] = (DemoText.Get("DemoEngineerName"), DfuiRole.Engineer, DemoText.Get("DemoEngineerShift")),
            ["ADM-01"] = (DemoText.Get("DemoAdminName"), DfuiRole.Administrator, DemoText.Get("DemoAdminShift"))
        };

    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Kind == DfuiLoginKind.QrScan)
        {
            if (request.Identifier != "SCAN-TERMINAL" || request.SecretOrCode != "OK")
                return Task.FromResult(DfuiLoginResult.Failure(DemoText.Get("DemoQrInvalid")));
            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                "ADM-01", DemoText.Get("DemoAdminName"), DfuiRole.Administrator, DemoText.Get("DemoAdminQrShift"), DateTimeOffset.Now)));
        }

        string id = request.Identifier.Trim();
        if (request.Kind == DfuiLoginKind.VerificationCode)
        {
            if (request.SecretOrCode.Trim() != "202688")
                return Task.FromResult(DfuiLoginResult.Failure(DemoText.Get("DemoCodeInvalid")));

            if (Directory.TryGetValue(id, out var known))
                return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(id.ToUpperInvariant(), known.Name, known.Role, known.Shift, DateTimeOffset.Now)));

            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                id, DemoText.Get("DemoEngineerName"), DfuiRole.Engineer, DemoText.Get("DemoEngineerCodeShift"), DateTimeOffset.Now)));
        }

        if (Directory.TryGetValue(id, out var user) && request.SecretOrCode == "123456")
        {
            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                id.ToUpperInvariant(), user.Name, user.Role, user.Shift, DateTimeOffset.Now)));
        }

        return Task.FromResult(DfuiLoginResult.Failure(DemoText.Get("DemoPasswordInvalid")));
    }

    public static string RoleLabel(DfuiRole role) => role switch
    {
        DfuiRole.Administrator => DemoText.Get("ShellRoleAdmin"),
        DfuiRole.Engineer => DemoText.Get("ShellRoleEngineer"),
        DfuiRole.Operator => DemoText.Get("ShellRoleOperator"),
        _ => DemoText.Get("ShellSignedOut")
    };
}
