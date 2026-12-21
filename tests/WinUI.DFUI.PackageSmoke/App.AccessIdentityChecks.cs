// ============================================================================
// 文件名称 / File Name   : App.AccessIdentityChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 AccessIdentityChecks.cs / Renamed from AccessIdentityChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查身份切换后的访问权限。
//                          Checks access after an identity change in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对控件访问权限。
//                          Checks control access policy using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 AccessIdentity 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for AccessIdentity.</para>
/// </summary>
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
