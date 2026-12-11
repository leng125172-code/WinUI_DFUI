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
            ["OP-01"] = ("李明", DfuiRole.Operator, "甲班 · 装配操作员"),
            ["ENG-02"] = ("陈工", DfuiRole.Engineer, "工艺组 · 工艺工程师"),
            ["ADM-01"] = ("王主任", DfuiRole.Administrator, "产线主管 · 系统管理员")
        };

    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Kind == DfuiLoginKind.QrScan)
        {
            if (request.Identifier != "SCAN-TERMINAL" || request.SecretOrCode != "OK")
                return Task.FromResult(DfuiLoginResult.Failure("扫码凭证未匹配演示终端。"));
            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                "ADM-01", "王主任", DfuiRole.Administrator, "产线主管 · 终端扫码授权", DateTimeOffset.Now)));
        }

        string id = request.Identifier.Trim();
        if (request.Kind == DfuiLoginKind.VerificationCode)
        {
            if (request.SecretOrCode.Trim() != "202688")
                return Task.FromResult(DfuiLoginResult.Failure("动态验证码无效（演示验证码：202688）。"));

            if (Directory.TryGetValue(id, out var known))
                return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(id.ToUpperInvariant(), known.Name, known.Role, known.Shift, DateTimeOffset.Now)));

            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                id, "陈工", DfuiRole.Engineer, "工艺组 · 动态码登录", DateTimeOffset.Now)));
        }

        if (Directory.TryGetValue(id, out var user) && request.SecretOrCode == "123456")
        {
            return Task.FromResult(DfuiLoginResult.Success(new DfuiUserSession(
                id.ToUpperInvariant(), user.Name, user.Role, user.Shift, DateTimeOffset.Now)));
        }

        return Task.FromResult(DfuiLoginResult.Failure("工号或密码错误（演示工号：OP-01 / ENG-02 / ADM-01，密码：123456）。"));
    }

    public static string RoleLabel(DfuiRole role) => role switch
    {
        DfuiRole.Administrator => DemoText.Get("ShellRoleAdmin"),
        DfuiRole.Engineer => DemoText.Get("ShellRoleEngineer"),
        DfuiRole.Operator => DemoText.Get("ShellRoleOperator"),
        _ => DemoText.Get("ShellSignedOut")
    };
}
