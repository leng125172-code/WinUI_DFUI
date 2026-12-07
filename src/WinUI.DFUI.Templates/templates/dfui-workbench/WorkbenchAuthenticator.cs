using WinUI.DFUI.Security;

namespace DFUI_APP_NAMESPACE;

// Replace this adapter with your application's identity provider.
// No sample password is accepted by an industrial workbench by default.
public sealed class WorkbenchAuthenticator : IDfuiAuthenticator
{
    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DfuiLoginResult.Failure(WorkbenchText.Get("ConnectIdentityProvider")));
    }
}
