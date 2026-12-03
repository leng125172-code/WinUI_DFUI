using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace DFUI_APP_NAMESPACE;

public sealed partial class MainWindow : Window
{
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<MainWindow> _logger;
    private readonly IDfuiStartupRunner _startup;
    private bool _ready;

    public MainWindow(IDfuiNavigationServiceFactory navigation, IDfuiAuthService auth, ILogger<MainWindow> logger, IDfuiStartupRunner startup)
    {
        _auth = auth;
        _logger = logger;
        _startup = startup;
        InitializeComponent();
        Title = "DfuiStarter";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (display is not null)
        {
            var area = display.WorkArea;
            int width = Math.Min(1100, area.Width), height = Math.Min(760, area.Height);
            AppWindow.MoveAndResize(new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height));
        }
        else AppWindow.Resize(new(800, 600));
        HomeItem.Content = AppText.Get("Home");
        ActivityItem.Content = AppText.Get("Activity");
        // #if (with-hmi)
        HmiItem.Content = AppText.Get("Hmi");
        // #endif
        Login.BrandTitle = "DfuiStarter";
        Login.BindAuthService(auth);
        _navigation = navigation.Create(PageFrame);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        Closed += OnClosed;
    }

    public async Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        await _startup.RunAsync((_, _) => { }, token);
        if (!await _navigation.NavigateAsync("home")) throw new InvalidOperationException("Home route unavailable.");
        _ready = true;
        StartupProgress.IsActive = false;
        StartupProgress.Visibility = Visibility.Collapsed;
        Login.IsEnabled = true;
        Navigation.SelectedItem = HomeItem;
        UpdateSession();
    }

    public void ShowStartupFailure()
    {
        StartupFailure.Title = AppText.Get("StartupFailure");
        StartupFailure.IsOpen = true;
        StartupProgress.IsActive = false;
    }

    private async void OnNavigate(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (!_ready || !_auth.IsAuthenticated || _auth.IsLocked || args.InvokedItemContainer is not NavigationViewItem { Tag: string route }) return;
        try { await _navigation.NavigateAsync(route); }
        catch (Exception error) { _logger.LogError(error, "Navigation failed for {Route}", route); ShowStartupFailure(); }
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) => UpdateSession();
    private void OnLockChanged(object? sender, bool locked) => UpdateSession();
    private void UpdateSession()
    {
        bool signedIn = _ready && _auth.IsAuthenticated && !_auth.IsLocked;
        Navigation.IsEnabled = signedIn;
        Login.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        if (!signedIn) Login.PrepareForSignIn();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
        _navigation.Dispose();
        Closed -= OnClosed;
    }
}
