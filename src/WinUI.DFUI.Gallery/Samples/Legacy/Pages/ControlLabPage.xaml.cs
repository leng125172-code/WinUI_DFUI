// ============================================================================
// 文件名称 / File Name   : ControlLabPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 ControlLabPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for ControlLabPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ControlLabPage。
//                          Map view data and interaction results to ControlLabPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.ControlLab;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 ControlLabPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for ControlLabPage in Pages.</para>
/// </summary>
public sealed partial class ControlLabPage : Page, IDfuiNavigationAware
{
    private readonly IServiceProvider _services;
    private readonly IDfuiThemeService _themes;
    private readonly IDfuiAuthService _auth;
    private readonly IDfuiAuthorizationService _authorization;
    private readonly ILogger<ControlLabPage> _logger;
    private IDfuiNavigationService? _navigation;
    private CancellationTokenSource? _lifetime;
    private CancellationTokenSource? _selection;
    private ControlLabPreview? _preview;
    private bool _syncing = true;
    private bool? _compact;
    private static readonly Color[] Accents = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange, DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
    private static string T(string key) => LegacyText.Get(key);
    private ControlLabExample? SelectedExample => (Example.SelectedItem as ComboBoxItem)?.Tag as ControlLabExample;
    /// <summary>
    /// 载入 ControlLabPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for ControlLabPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="themes">传给 ControlLabPage 的 IDfuiThemeService 输入。 / IDfuiThemeService input to ControlLabPage.</param>
    /// <param name="auth">传给 ControlLabPage 的 IDfuiAuthService 输入。 / IDfuiAuthService input to ControlLabPage.</param>
    /// <param name="authorization">决定当前身份是否获准执行操作，不能从按钮可见性推断。 / Determines whether the current identity may act independently of UI visibility.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public ControlLabPage(IServiceProvider services, IDfuiThemeService themes, IDfuiAuthService auth, IDfuiAuthorizationService authorization, ILogger<ControlLabPage> logger)
    {
        _services = services; _themes = themes; _auth = auth; _authorization = authorization; _logger = logger;
        InitializeComponent();
        Heading.Code = T("LabCode"); XamlTab.Header = T("LabXamlTab"); CSharpTab.Header = T("LabCSharpTab");
        Heading.Title = T("LabTitle"); Heading.Subtitle = T("LabSubtitle");
        Search.Header = T("LabSearch"); Search.PlaceholderText = T("LabSearchHint");
        Category.Header = T("LabCategory"); Example.Header = T("LabExample"); State.Header = T("LabState");
        Theme.Header = T("LabTheme"); Accent.Header = T("LabAccent"); Role.Header = T("LabRole");
        RoleHint.Text = T("LabRoleHint"); ProtectedAction.Content = T("LabProtectedAction");
        Access.SetRequiredRole(ProtectedAction, DfuiRole.Engineer); Access.SetRequiredPermission(ProtectedAction, "Parameters.Write");
        OpenTopic.Content = T("LabOpenTopic"); CopyXaml.Content = T("LabCopyXaml"); CopyCSharp.Content = T("LabCopyCSharp");
        Category.Items.Add(Item(T("LabCategoryAll"), ""));
        foreach (string category in ControlLabCatalog.Categories) Category.Items.Add(Item(T("LabCategory" + category), category));
        foreach (string mode in new[] { "System", "Light", "Dark" }) Theme.Items.Add(Item(T("LabTheme" + mode), mode));
        foreach (string accent in new[] { "Yellow", "Orange", "Cyan", "Green", "Blue" }) Accent.Items.Add(Item(T("LabAccent" + accent), accent));
        foreach (DfuiRole role in new[] { DfuiRole.Operator, DfuiRole.Engineer, DfuiRole.Administrator }) Role.Items.Add(Item(T("LabRole" + role), role));
        Category.SelectedIndex = 0; FilterExamples();
        Loaded += OnLoaded; Unloaded += OnUnloaded;
        _syncing = false;
    }
    private static ComboBoxItem Item(string label, object tag) => new() { Content = label, Tag = tag };
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_lifetime is not null) return;
        _lifetime = new(); Role.IsEnabled = true; _themes.ThemeChanged += OnThemeChanged; _themes.AccentColorChanged += OnAccentChanged; _auth.SessionChanged += OnSessionChanged;
        SynchronizeOptions(); RebuildStates(preserveSelection: true);
        var lifetime = _lifetime;
        // Native TabView may bring its initially selected tab into view after layout.
        // Entry focus belongs to the lab's search, rather than a code tab below the fold.
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (IsLoaded && ReferenceEquals(_lifetime, lifetime))
            { Search.Focus(FocusState.Programmatic); LabScroll.ChangeView(null, 0, null, true); }
        });
    }
    private void OnUnloaded(object sender, RoutedEventArgs args) => Deactivate();
    private void Deactivate()
    {
        _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null;
        _themes.ThemeChanged -= OnThemeChanged; _themes.AccentColorChanged -= OnAccentChanged; _auth.SessionChanged -= OnSessionChanged;
        ReleasePreview();
    }
    private void ReleasePreview()
    {
        _selection?.Cancel(); _selection?.Dispose(); _selection = null;
        PreviewHost.Content = null; _preview?.Dispose(); _preview = null;
    }
    private void OnThemeChanged(object? sender, ElementTheme value) => SynchronizeOptions();
    private void OnAccentChanged(object? sender, Color value) => SynchronizeOptions();
    private void OnSessionChanged(object? sender, DfuiUserSession? value) { SynchronizeOptions(); _preview?.RefreshAccess(); }
    private void SynchronizeOptions()
    {
        bool previous = _syncing; _syncing = true;
        Theme.SelectedIndex = _themes.CurrentMode == DfuiThemeMode.System ? 0 : _themes.CurrentMode == DfuiThemeMode.Light ? 1 : 2;
        Accent.SelectedIndex = Array.IndexOf(Accents, _themes.AccentColor);
        Role.SelectedIndex = _auth.CurrentSession?.Role switch { DfuiRole.Operator => 0, DfuiRole.Engineer => 1, DfuiRole.Administrator => 2, _ => -1 };
        _syncing = previous;
    }
    private void FilterExamples()
    {
        string? selected = SelectedExample?.Id;
        bool previous = _syncing; _syncing = true;
        string? category = (Category.SelectedItem as ComboBoxItem)?.Tag as string;
        string query = Search.Text.Trim();
        var examples = ControlLabCatalog.Examples.Where(x => (string.IsNullOrEmpty(category) || category == x.Category) && (query.Length == 0 || T(x.TitleKey).Contains(query, StringComparison.OrdinalIgnoreCase) || x.ControlTypes.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)) || x.Id.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        Example.Items.Clear();
        foreach (var example in examples) Example.Items.Add(Item(T(example.TitleKey), example));
        int index = Array.FindIndex(examples, e => e.Id == selected);
        Example.SelectedIndex = index >= 0 ? index : examples.Length > 0 ? 0 : -1;
        _syncing = previous;
        if (!previous) RebuildStates();
    }
    private void RebuildStates(bool preserveSelection = false)
    {
        string? selected = preserveSelection ? (State.SelectedItem as ComboBoxItem)?.Tag as string : null;
        bool previous = _syncing; _syncing = true;
        State.Items.Clear();
        if (SelectedExample is { } example)
            foreach (string state in example.States) State.Items.Add(Item(T("LabState" + state), state));
        int index = State.Items.Cast<ComboBoxItem>().ToList().FindIndex(item => (string)item.Tag == selected);
        State.SelectedIndex = index >= 0 ? index : State.Items.Count > 0 ? 0 : -1;
        _syncing = previous;
        ShowPreview();
    }
    private async void ShowPreview()
    {
        ReleasePreview(); XamlCode.Text = CSharpCode.Text = ""; Operation.Text = "";
        PreviewAction.Visibility = Visibility.Collapsed;
        OpenTopic.IsEnabled = SelectedExample is not null;
        CopyXaml.IsEnabled = CopyCSharp.IsEnabled = false;
        if (_lifetime is null) return;
        if (SelectedExample is not { } example || (State.SelectedItem as ComboBoxItem)?.Tag is not string state)
        { Coverage.Text = T("LabNoResults"); return; }
        Coverage.Text = string.Join(" · ", example.ControlTypes);
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        var selection = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token); _selection = selection;
        try
        {
            var preview = ControlLabPreview.Create(example, state, _services, () => Operation.Text = T("LabConfirmed"));
            _preview = preview; PreviewHost.Content = preview.View;
            if (preview.View is IndustrialNotificationCenter center) center.WindowContext = DfuiNotifications.FindWindowContext(this);
            XamlCode.Text = preview.Xaml; CSharpCode.Text = preview.CSharp;
            CopyXaml.IsEnabled = CopyCSharp.IsEnabled = true;
            PreviewAction.Visibility = example.Id is "notifications" or "tasks" ? Visibility.Visible : Visibility.Collapsed;
            PreviewAction.IsEnabled = state != "Disabled";
            PreviewAction.Content = T(example.Id == "tasks" ? "LabStartTask" : "LabShowNotification");
            await preview.InitializeAsync(selection.Token);
        }
        catch (OperationCanceledException) when (selection.IsCancellationRequested) { }
        catch (Exception error)
        {
            _logger.LogError(error, "Control lab preview {Example} failed", example.Id);
            if (ReferenceEquals(_selection, selection)) { ReleasePreview(); Operation.Text = T("LabPreviewFailed"); CopyXaml.IsEnabled = CopyCSharp.IsEnabled = false; }
        }
    }
    private void OnSearch(object sender, TextChangedEventArgs args) { if (!_syncing) FilterExamples(); }
    private void OnCategory(object sender, SelectionChangedEventArgs args) { if (!_syncing) FilterExamples(); }
    private void OnExample(object sender, SelectionChangedEventArgs args) { if (!_syncing) RebuildStates(); }
    private void OnState(object sender, SelectionChangedEventArgs args) { if (!_syncing) ShowPreview(); }
    private void OnTheme(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && Theme.SelectedIndex >= 0) _themes.SetTheme(Theme.SelectedIndex == 0 ? DfuiThemeMode.System : Theme.SelectedIndex == 1 ? DfuiThemeMode.Light : DfuiThemeMode.Dark); }
    private void OnAccent(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && Accent.SelectedIndex >= 0) _themes.SetAccentColor(Accents[Accent.SelectedIndex]); }
    private async void OnRole(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || _lifetime is null || Role.SelectedIndex < 0) return;
        if ((Role.SelectedItem as ComboBoxItem)?.Tag is DfuiRole selectedRole && _auth.CurrentSession?.Role == selectedRole) return;
        var lifetime = _lifetime;
        string identifier = Role.SelectedIndex == 0 ? "OP-01" : Role.SelectedIndex == 1 ? "ENG-02" : "ADM-01";
        Role.IsEnabled = false;
        try
        {
            var result = await _auth.SignInAsync(new(DfuiLoginKind.Password, identifier, "123456"), lifetime.Token);
            if (!lifetime.IsCancellationRequested) Operation.Text = T(result.Succeeded ? "LabRoleChanged" : "LabRoleFailed");
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception error) { _logger.LogError(error, "Control lab role switch failed"); if (!lifetime.IsCancellationRequested) Operation.Text = T("LabRoleFailed"); }
        finally { if (!lifetime.IsCancellationRequested) { Role.IsEnabled = true; SynchronizeOptions(); Role.Focus(FocusState.Programmatic); } }
    }
    private void OnProtected(object sender, RoutedEventArgs args)
    { Operation.Text = T(_authorization.IsAuthorized(DfuiRole.Engineer, "Parameters.Write") ? "LabPermissionGranted" : "LabPermissionDenied"); }
    private void OnPreviewAction(object sender, RoutedEventArgs args)
    {
        if (SelectedExample?.Id == "tasks")
        {
            try { _services.GetRequiredService<IDfuiTaskService>().Enqueue("demo.export"); Operation.Text = T("LabTaskStarted"); }
            catch (Exception error) { _logger.LogWarning(error, "Control lab task enqueue failed"); Operation.Text = T("LabPreviewFailed"); }
            return;
        }
        if (SelectedExample?.Id != "notifications" || DfuiNotifications.FindWindowContext(this) is not { } context) return;
        var result = _services.GetRequiredService<IDfuiNotificationService>().Show(new() { Title = T("LabSampleTitle"), Message = T("LabSampleDescription"), Duration = TimeSpan.FromSeconds(8) }, context.WindowId);
        Operation.Text = T(result.Status == DfuiNotificationStatus.Accepted ? "LabNotificationShown" : "LabPreviewFailed");
    }
    private async void OnOpenTopic(object sender, RoutedEventArgs args)
    {
        if (SelectedExample is not { } example || _navigation is null) return;
        try { await _navigation.NavigateAsync(example.Route, options: new(SelectionKey: WorkbenchRoutes.ControlLab)); }
        catch (Exception error) { _logger.LogError(error, "Control lab topic navigation failed"); if (IsLoaded) Operation.Text = T("LabPreviewFailed"); }
    }
    private void OnCopyXaml(object sender, RoutedEventArgs args) { FocusCopyAction(CopyXaml); Copy(XamlCode.Text); }
    private void OnCopyCSharp(object sender, RoutedEventArgs args) { FocusCopyAction(CopyCSharp); Copy(CSharpCode.Text); }
    private static void FocusCopyAction(Button button)
    {
        // UI Automation Invoke does not move keyboard focus as a pointer click does.
        // Keep subsequent live-region layout updates anchored to the invoked action.
        if (button.FocusState == FocusState.Unfocused) button.Focus(FocusState.Programmatic);
    }
    private void Copy(string text)
    {
        if (_preview is null || string.IsNullOrEmpty(text)) return;
        try { var data = new DataPackage(); data.SetText(text); Clipboard.SetContent(data); Operation.Text = T("LabCopied"); }
        catch (Exception error) { _logger.LogWarning(error, "Control lab clipboard failed"); Operation.Text = T("LabCopyFailed"); }
    }
    private void OnCodeTabSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!IsLoaded || _lifetime is not { } lifetime) return;
        double offset = LabScroll.VerticalOffset;
        if (CodeTabs.SelectedItem is TabViewItem tab) tab.Focus(FocusState.Programmatic);
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (IsLoaded && ReferenceEquals(_lifetime, lifetime)) LabScroll.ChangeView(null, offset, null, true);
        });
    }
    private void OnCodeTabBringIntoViewRequested(UIElement sender, BringIntoViewRequestedEventArgs args)
    {
        // The native tab strip keeps its selected header visible itself. Do not let
        // that horizontal request reposition the surrounding vertical page.
        for (DependencyObject? element = args.TargetElement; element is not null && !ReferenceEquals(element, CodeTabs);
             element = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(element))
            if (element is TabViewItem or ListViewBase) { args.Handled = true; break; }
    }
    private void OnSelectorsSizeChanged(object sender, SizeChangedEventArgs args)
    {
        bool compact = args.NewSize.Width < 650;
        if (_compact == compact) return;
        _compact = compact;
        Selectors.RowDefinitions.Clear();
        for (int row = 0; row < (compact ? 6 : 2); row++) Selectors.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        FrameworkElement[] selectors = [Category, Example, State, Theme, Accent, Role];
        for (int i = 0; i < selectors.Length; i++)
        { Grid.SetRow(selectors[i], compact ? i : i / 3); Grid.SetColumn(selectors[i], compact ? 0 : i % 3); Grid.SetColumnSpan(selectors[i], compact ? 3 : 1); }
    }
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; Deactivate(); }
}
