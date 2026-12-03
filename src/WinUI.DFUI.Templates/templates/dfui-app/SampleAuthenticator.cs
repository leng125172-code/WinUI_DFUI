using WinUI.DFUI.Security;

namespace DFUI_APP_NAMESPACE;

// Included only when --demo-auth is explicitly selected. Replace before deployment.
public sealed class SampleAuthenticator : IDfuiAuthenticator
{
    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(request.Kind == DfuiLoginKind.Password && request.Identifier == "operator" && request.SecretOrCode == "dfui-demo"
            ? DfuiLoginResult.Success(new DfuiUserSession("operator", AppText.Get("SampleUser"), DfuiRole.Operator, AppText.Get("SampleSession"), DateTimeOffset.Now))
            : DfuiLoginResult.Failure(AppText.Get("SignInFailure")));
    }
}
