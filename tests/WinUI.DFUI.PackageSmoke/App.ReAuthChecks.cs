// ============================================================================
// 文件名称 / File Name   : App.ReAuthChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 ReAuthChecks.cs / Renamed from ReAuthChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查操作前的身份复核。
//                          Checks reauthentication before an action in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对身份验证和会话权限。
//                          Checks identity and session permissions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 ReAuthChecks 中隔离 App 的身份验证和会话权限。
/// <para>Isolates identity and session permissions for App within ReAuthChecks.</para>
/// </summary>
public partial class App
{
    private async Task VerifyReAuthService(StackPanel root, IDfuiDialogWindow context, List<string> checks, CancellationToken token)
    {
        void Mark(string step) => File.AppendAllText(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "reauth-progress.jsonl"),
            System.Text.Json.JsonSerializer.Serialize(new { step, utc = DateTimeOffset.UtcNow }) + Environment.NewLine);
        var auth = _lifecycle.GetRequiredService<IDfuiAuthService>();
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "ReviewOperator", "fixture"), token)).Succeeded, "Review operator sign-in failed");
        var original = auth.CurrentSession;
        var service = _lifecycle.GetRequiredService<IDfuiReAuthService>();
        var audit = _lifecycle.GetRequiredService<SmokeReviewAudit>();
        ContentDialog? previous = null;
        DfuiReAuthRequest Request() => new() { Title = "Review fixture", Message = "Review the simulated recipe action.", Action = "Recipe.Apply", Target = "ST-01", RequiredPermission = "Recipe.Edit" };
        async Task<ContentDialog> Visible()
        {
            ContentDialog? Find() => OwnPopupElements(root).OfType<ContentDialog>().FirstOrDefault(dialog => dialog.IsLoaded && !ReferenceEquals(dialog, previous) && AutomationProperties.GetAutomationId(dialog) == "Dfui.ReAuth");
            await WaitForCondition(() => Find() is not null, token); return previous = Find()!;
        }
        async Task Invoke(ContentDialog dialog, string part)
        {
            var getPart = typeof(Control).GetMethod("GetTemplateChild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            Button? Button() => getPart.Invoke(dialog, [part]) as Button;
            await WaitForCondition(() => Button() is { IsLoaded: true, IsEnabled: true }, token);
            var button = Button()!;
            Require(button.Content as string == (part == "CloseButton" ? dialog.CloseButtonText : dialog.PrimaryButtonText), "The action must belong to the ContentDialog template, not a nested InfoBar.");
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
        }
        static void Fill(ContentDialog dialog, string account, string password)
        {
            Descendants(dialog).OfType<TextBox>().Single(box => AutomationProperties.GetAutomationId(box) == "Dfui.ReAuth.Account").Text = account;
            Descendants(dialog).OfType<PasswordBox>().Single().Password = password;
        }
        var pending = service.VerifyAsync(context.WindowId, Request(), token);
        var dialog = await Visible();
        var secret = Descendants(dialog).OfType<PasswordBox>().Single();
        Require(dialog.DefaultButton == ContentDialogButton.Close && !dialog.IsPrimaryButtonEnabled
            && secret.PasswordRevealMode == PasswordRevealMode.Hidden && new PasswordBoxAutomationPeer(secret).IsPassword(), "Review did not preserve masked password and safe default");
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        theme.SetTheme(DfuiThemeMode.Dark); await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Dark, token);
        await CaptureA1Dialog(dialog, "a1-review-dark", token);
        theme.SetTheme(DfuiThemeMode.Light); await WaitForCondition(() => dialog.RequestedTheme == ElementTheme.Light, token);
        await CaptureA1Dialog(dialog, "a1-review-light", token);
        checks.Add("review uses a native masked PasswordBox, cancel default and live window theme");
        Fill(dialog, "Reviewer", "fixture"); await WaitForCondition(() => dialog.IsPrimaryButtonEnabled, token);
        await Invoke(dialog, "PrimaryButton"); var approved = await pending;
        Require(approved.Status == DfuiReAuthStatus.Approved && ReferenceEquals(auth.CurrentSession, original)
            && approved.Reviewer?.Account == "Reviewer" && secret.Password.Length == 0, "Review changed operator or lost verified identity/password cleanup");
        Require(audit.Records.Any(record => record.Status == DfuiReAuthStatus.Approved && record.Operator?.Account == "ReviewOperator" && record.Reviewer?.Account == "Reviewer"), "Dual identity review audit missing");
        checks.Add("native review approves a different authorized reviewer without changing the operator and confirms dual identity audit");

        pending = service.VerifyAsync(context.WindowId, Request(), token); dialog = await Visible(); Fill(dialog, "Reviewer", "wrong");
        await Invoke(dialog, "PrimaryButton"); Require((await pending).Status == DfuiReAuthStatus.Denied, "Invalid reviewer password approved");
        pending = service.VerifyAsync(context.WindowId, Request(), token); dialog = await Visible(); Fill(dialog, "ReviewOperator", "fixture");
        await Invoke(dialog, "PrimaryButton"); Require((await pending).Status == DfuiReAuthStatus.Denied, "Same-operator review approved");
        checks.Add("native review rejects invalid credentials and same-operator approval");

        Mark("cancel-start");
        pending = service.VerifyAsync(context.WindowId, Request(), token); dialog = await Visible();
        Mark("cancel-visible");
        var following = context.ShowAsync(new() { Title = "After review" }, token);
        Mark("following-enqueued");
        Require(!following.IsCompleted, "Review released modal queue early"); await Invoke(dialog, "CloseButton"); Mark("cancel-invoked");
        Require((await pending).Status == DfuiReAuthStatus.Dismissed, "Review cancel was not dismissed");
        Mark("cancel-completed");
        await WaitForCondition(() => OwnPopupElements(root).OfType<ContentDialog>().Any(d => d.IsLoaded && d.Title as string == "After review"), token);
        OwnPopupElements(root).OfType<ContentDialog>().Single(d => d.IsLoaded && d.Title as string == "After review").Hide();
        await following;
        checks.Add("native review cancellation waits for dismissal then releases the shared confirmation queue");

        Mark("wait-start");
        pending = service.VerifyAsync(context.WindowId, Request(), token); dialog = await Visible(); Fill(dialog, "ReviewWait", "fixture");
        await Invoke(dialog, "PrimaryButton");
        await WaitForCondition(() => Descendants(dialog).OfType<ProgressRing>().Any(progress => progress.IsActive), token);
        Mark("wait-running"); await Invoke(dialog, "CloseButton"); Mark("wait-cancel-invoked"); Require((await pending).Status == DfuiReAuthStatus.Dismissed, "Cancel during reviewer verification did not stop validation");
        Require(ReferenceEquals(auth.CurrentSession, original), "Canceled review changed active operator");
        checks.Add("native cancel during asynchronous reviewer validation stops work before closing the modal");
    }
}
#endif
