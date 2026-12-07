using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
// #if (with-auth)
using WinUI.DFUI.Security;
// #endif

namespace DFUI_APP_NAMESPACE;

public sealed partial class MainWindow : Window
{
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiStartupRunner _startup;
    private bool _ready;
    private bool _closed;
    // #if (with-auth)
    private readonly IDfuiAuthService _auth;
    // #endif

    public MainWindow(IDfuiNavigationServiceFactory navigation,
        IDfuiStartupRunner startup, IDfuiConfigStore config
        // #if (with-auth)
        , IDfuiAuthService auth
        // #endif
        )
    {
        _startup = startup;
        var language = config.GetSection("workbench.language", WorkbenchText.Language);
        if (language is "zh-CN" or "en-US") WorkbenchText.SetLanguage(language);
        InitializeComponent();
        Title = "DfuiWorkbench";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Tall;
        var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (display is not null)
        {
            var area = display.WorkArea;
            int width = Math.Min(1200, area.Width), height = Math.Min(800, area.Height);
            AppWindow.MoveAndResize(new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height));
        }
        _navigation = navigation.Create(PageFrame);
        Rail.BindNavigation(_navigation);
        Rail.SetPinned(config.Snapshot.IsNavigationRailPinned);
        RailBrand.Visibility = Rail.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        // #if (with-auth)
        _auth = auth;
        Login.BrandTitle = "DfuiWorkbench";
        Login.BindAuthService(auth);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        // #endif
        WorkbenchText.Changed += Localize;
        Closed += OnClosed;
        Localize();
    }

    public async Task StartAsync(CancellationToken token)
    {
        Startup.Begin(WorkbenchText.Get("Starting"));
        await _startup.RunAsync(Startup.Report, token);
        if (!await _navigation.NavigateAsync("home")) throw new InvalidOperationException("Home route unavailable.");
        token.ThrowIfCancellationRequested();
        await Startup.RevealAsync(token);
        if (_closed) return;
        _ready = true;
        // #if (with-auth)
        Login.IsEnabled = true;
        // #endif
        UpdateSession();
    }

    public void ShowStartupFailure() => Startup.ShowError(WorkbenchText.Get("StartupFailure"), retryable: false);
    private void OnToggleRail(TitleBar sender, object args) { if (Rail.IsEnabled) Rail.TogglePinned(); }
    private void OnRailExpansion(object? sender, bool expanded) => RailBrand.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
    // #if (with-auth)
    private void OnLock(object sender, RoutedEventArgs args) => _auth.Lock();
    private void OnSessionChanged(object? sender, DfuiUserSession? session) => UpdateSession();
    private void OnLockChanged(object? sender, bool locked) => UpdateSession();
    // #endif
    private void UpdateSession()
    {
        bool signedIn = _ready;
        // #if (with-auth)
        signedIn = signedIn && _auth.IsAuthenticated && !_auth.IsLocked;
        Login.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        if (!signedIn) Login.PrepareForSignIn();
        // #endif
        Rail.IsEnabled = signedIn;
        Localize();
    }
    private void Localize()
    {
        HomeItem.Content = WorkbenchText.Get("Home");
        MonitorItem.Content = WorkbenchText.Get("Monitor");
        SettingsItem.Content = WorkbenchText.Get("Settings");
        SessionLabel.Text = WorkbenchText.Get("Simulation");
        // #if (with-auth)
        LockItem.Content = WorkbenchText.Get("Lock");
        SessionLabel.Text = _auth.CurrentSession?.DisplayName ?? WorkbenchText.Get("SignInRequired");
        // #endif
    }
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _closed = true;
        WorkbenchText.Changed -= Localize;
        // #if (with-auth)
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
        // #endif
        Rail.BindNavigation(null);
        _navigation.Dispose();
        Closed -= OnClosed;
    }
}
