// ============================================================================
// 文件名称 / File Name   : DemoAuthenticator.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoAuthenticator 的身份验证和会话权限。
//                          Coordinates identity and session permissions for DemoAuthenticator in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoAuthenticator。
//                          Map view data and interaction results to DemoAuthenticator.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 DemoAuthenticator 的身份验证和会话权限。
/// <para>Simulated industrial MES credential authenticator for the DFUI Demo. Supports Password (OP-01 / ENG-02 / ADM-01, password 123456), Verification Code (202688), and QR Scan.</para>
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

    /// <summary>
    /// 根据本次身份验证输入判断会话能否建立，不得在诊断中记录凭据。
    /// <para>Evaluates sign-in for the current attempt without logging credentials.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 AuthenticateAsync 的处理结果。 / Await for the result of authenticate.</returns>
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

    /// <summary>
    /// DemoAuthenticator 处理 Role Label 时使用 Get，结果受本次调用上下文约束。
    /// <para>Uses Get in the DemoAuthenticator path for role label.</para>
    /// </summary>
    /// <param name="role">传给 RoleLabel 的 DfuiRole 输入。 / DfuiRole input to RoleLabel.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of role label.</returns>
    public static string RoleLabel(DfuiRole role) => role switch
    {
        DfuiRole.Administrator => DemoText.Get("ShellRoleAdmin"),
        DfuiRole.Engineer => DemoText.Get("ShellRoleEngineer"),
        DfuiRole.Operator => DemoText.Get("ShellRoleOperator"),
        _ => DemoText.Get("ShellSignedOut")
    };
}
