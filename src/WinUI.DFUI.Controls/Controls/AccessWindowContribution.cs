using Microsoft.UI.Xaml;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

internal sealed class AccessWindowContribution(IDfuiAuthService auth, IDfuiAuthorizationService authorization) : IDfuiWindowContribution
{
    public void Attach(Window window, FrameworkElement root) => Access.Attach(root, auth, authorization);

    public void Detach(Window window, FrameworkElement root) => Access.Detach(root);
}
