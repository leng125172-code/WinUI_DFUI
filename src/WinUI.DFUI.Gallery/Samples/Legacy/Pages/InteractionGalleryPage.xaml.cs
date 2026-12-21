// ============================================================================
// 文件名称 / File Name   : InteractionGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 InteractionGalleryPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for InteractionGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 InteractionGalleryPage。
//                          Map view data and interaction results to InteractionGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Shortcuts;
using Windows.System;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 InteractionGalleryPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for InteractionGalleryPage in Pages.</para>
/// </summary>
public sealed partial class InteractionGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private CancellationTokenSource? _page;
    private bool _working;
    private IDfuiShortcutScope? _shortcuts;
    private void SetWorking(bool working)
    {
        _working = working;
        foreach (var button in Actions.Children.OfType<Button>()) button.IsEnabled = !working;
    }
    private readonly IDfuiReAuthService _reAuth;
    /// <summary>
    /// 载入 InteractionGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for InteractionGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="reAuth">传给 InteractionGalleryPage 的 IDfuiReAuthService 输入。 / IDfuiReAuthService input to InteractionGalleryPage.</param>
    public InteractionGalleryPage(IDfuiReAuthService reAuth)
    {
        _reAuth = reAuth; InitializeComponent(); Outcome.Text = LegacyText.Get("InteractionReady");
        Loaded += (_, _) =>
        {
            _shortcuts?.Dispose(); _shortcuts = DfuiShortcuts.CreatePageScope(this);
            _shortcuts.Register(new(VirtualKey.F8, VirtualKeyModifiers.Control), _ => RunActionAsync(ConfirmButton),
                () => !_working && _page is { IsCancellationRequested: false });
        };
        Unloaded += (_, _) => { _shortcuts?.Dispose(); _shortcuts = null; };
    }
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _page?.Cancel(); _page?.Dispose(); _page = new(); _navigation = context.Navigation;
        SetWorking(false); BackButton.IsEnabled = _navigation.CanGoBack;
    }
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context)
    {
        _shortcuts?.Dispose(); _shortcuts = null;
        _navigation = null; var previous = _page; _page = null; previous?.Cancel(); previous?.Dispose();
    }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private static string Status(DfuiDialogStatus status) => LegacyText.Get("Interaction" + status);
#if DFUI_DEMO_ACCEPTANCE
    internal Task? AcceptancePendingAction { get; private set; }
#endif
    private async void OnAction(object sender, RoutedEventArgs args)
    {
        var operation = RunActionAsync(sender);
#if DFUI_DEMO_ACCEPTANCE
        AcceptancePendingAction = operation;
#endif
        try { await operation; }
        finally
        {
#if DFUI_DEMO_ACCEPTANCE
            if (ReferenceEquals(AcceptancePendingAction, operation)) AcceptancePendingAction = null;
#endif
        }
    }
    private async Task RunActionAsync(object sender)
    {
        var page = _page;
        if (page is null || page.IsCancellationRequested || _working) return;
        if (sender is not Button { Tag: string action }) return;
        var context = DfuiDialogs.FindWindowContext(this);
        if (context is null) { Outcome.Text = LegacyText.Get("InteractionNoWindow"); return; }
        SetWorking(true);
        try
        {
            string result;
            if (action == "review")
            {
                var response = await _reAuth.VerifyAsync(context.WindowId, new()
                {
                    Title = LegacyText.Get("ReAuthTitle"), Message = LegacyText.Get("ReAuthMessage"),
                    Action = "Recipe.Apply", Target = "ST-01", RequiredRole = DfuiRole.Engineer, RequiredPermission = "Recipe.Edit"
                }, page.Token);
                result = string.Format(System.Globalization.CultureInfo.CurrentCulture, LegacyText.Get("ReAuthOutcome"),
                    LegacyText.Get("ReAuth" + response.Status), response.Operator?.Account ?? "—", response.Reviewer?.Account ?? "—");
            }
            else if (action is "confirm" or "text" or "number")
            {
                var response = await context.ShowAsync(new() { Kind = action == "text" ? DfuiDialogKind.TextInput : action == "number" ? DfuiDialogKind.NumberInput : DfuiDialogKind.Confirmation,
                    Title = LegacyText.Get("InteractionInputTitle"), Message = LegacyText.Get("InteractionInputMessage"), IsDangerous = action == "confirm",
                    InitialText = "ST-01", InitialNumber = 12.5, Minimum = 0, Maximum = 100 }, page.Token);
                result = Status(response.Status) + (response.Text is not null ? ": " + response.Text : response.Number is { } number ? ": " + number.ToString(System.Globalization.CultureInfo.CurrentCulture) : "");
            }
            else if (action is "open" or "save" or "folder")
            {
                var response = await context.PickAsync(new() { Kind = action == "save" ? DfuiFilePickerKind.SaveFile : action == "folder" ? DfuiFilePickerKind.Folder : DfuiFilePickerKind.OpenFile,
                    Extensions = action == "folder" ? ["*"] : [".txt", ".json"], SuggestedFileName = action == "save" ? "dfui-demo.txt" : "" }, page.Token);
                result = Status(response.Status) + (response.Paths.Count == 0 ? "" : ": " + string.Join(Environment.NewLine, response.Paths));
            }
            else if (action == "mixed")
            {
                var confirm = context.ShowAsync(new() { Title = LegacyText.Get("InteractionInputTitle"), Message = LegacyText.Get("InteractionMixedMessage") }, page.Token);
                var folder = context.PickAsync(new() { Kind = DfuiFilePickerKind.Folder }, page.Token);
                var work = context.RunBusyAsync(new() { Title = LegacyText.Get("InteractionBusyTitle"), Message = LegacyText.Get("InteractionBusyMessage") }, token => Task.Delay(900, token), page.Token);
                // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
                // [AI-Note] Observe all pending tasks rather than just the first completion.
                await Task.WhenAll(confirm, folder, work);
                result = string.Join(" / ", Status((await confirm).Status), Status((await folder).Status), Status(await work));
            }
            else
            {
                var status = await context.RunBusyAsync(new() { Title = LegacyText.Get("InteractionBusyTitle"), Message = LegacyText.Get("InteractionBusyMessage") }, async token =>
                {
                    await Task.Delay(action == "cancel" ? Timeout.Infinite : 1200, token).ConfigureAwait(false);
                    if (action == "failure") throw new InvalidOperationException(LegacyText.Get("InteractionSimulatedFailure"));
                }, page.Token);
                result = Status(status);
            }
            if (ReferenceEquals(_page, page)) Outcome.Text = result;
        }
        catch (OperationCanceledException) { if (ReferenceEquals(_page, page)) Outcome.Text = LegacyText.Get("InteractionDismissed"); }
        catch (Exception error) { if (ReferenceEquals(_page, page)) Outcome.Text = LegacyText.Get("InteractionFailed") + ": " + error.Message; }
        finally { if (ReferenceEquals(_page, page)) SetWorking(false); }
    }
}
