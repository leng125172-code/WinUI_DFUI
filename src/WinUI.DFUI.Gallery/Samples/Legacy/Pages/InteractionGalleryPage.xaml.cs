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
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _page?.Cancel(); _page?.Dispose(); _page = new(); _navigation = context.Navigation;
        SetWorking(false); BackButton.IsEnabled = _navigation.CanGoBack;
    }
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
