#if SMOKE_CONTROLS
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Grid CreateDynamicAccessSample()
    {
        var root = (Grid)XamlReader.Load("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel><Button x:Name="Action" Content="Dynamic action"/><Button x:Name="Secret" Content="Dynamic secret"/></StackPanel>
            </Grid>
            """);
        foreach (string name in new[] { "Action", "Secret" })
        {
            var button = (Button)root.FindName(name);
            Access.SetRequiredRole(button, DfuiRole.Engineer);
            Access.SetRequiredPermission(button, "Recipe.Edit");
            if (name == "Secret") Access.SetUnauthorizedMode(button, DfuiUnauthorizedMode.Collapse);
        }
        return root;
    }

    private async Task VerifyDynamicAccess(Panel parent, IDfuiAuthService auth, CancellationToken token)
    {
        auth.SignOut();
        var root = CreateDynamicAccessSample();
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        parent.Children.Add(root);
        await WaitForCondition(() => Ready(false), token);
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "First", "fixture"), token)).Succeeded, "Dynamic sign-in failed.");
        await WaitForCondition(() => Ready(true), token);
        auth.SignOut();
        await WaitForCondition(() => Ready(false), token);
        parent.Children.Remove(root);
        await WaitForCondition(() => !root.IsLoaded, token);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "First", "fixture"), token)).Succeeded, "Dynamic remount sign-in failed.");
        parent.Children.Add(root);
        await WaitForCondition(() => Ready(true), token);
        auth.SignOut();
        await WaitForCondition(() => Ready(false), token);
        parent.Children.Remove(root);
        await WaitForCondition(() => !root.IsLoaded, token);
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "First", "fixture"), token)).Succeeded, "Dynamic sample did not restore the fixture session.");

        bool Ready(bool allowed)
        {
            // Read through the native namescope each time; do not rely on one managed wrapper.
            var action = (Button)root.FindName("Action");
            var secret = (Button)root.FindName("Secret");
            return root.IsLoaded && action.IsLoaded && action.IsEnabled == allowed && action.IsHitTestVisible == allowed
                && Access.GetIsAuthorized(action) == allowed && Access.GetIsAuthorized(secret) == allowed
                && secret.Visibility == (allowed ? Visibility.Visible : Visibility.Collapsed)
                && Access.GetRequiredRole(action) == DfuiRole.Engineer && Access.GetRequiredPermission(action) == "Recipe.Edit";
        }
    }
}
#endif
