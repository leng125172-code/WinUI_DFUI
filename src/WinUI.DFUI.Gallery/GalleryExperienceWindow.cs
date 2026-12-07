using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery;

/// <summary>One cancellable, disposable experience; never gates the Gallery's primary window.</summary>
public sealed class GalleryExperienceWindow : Window
{
    private readonly GallerySession _session;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<GalleryExperienceWindow> _logger;
    private readonly CancellationTokenSource _closing = new();
    private readonly Grid _root;
    private readonly ContentControl _surface;
    private readonly TextBlock _title;
    private readonly Button _return;
    private readonly TextBlock _hint;
    private IndustrialLoginView? _login;
    private string? _sample;
    private DispatcherQueueTimer? _closeTimer;
    private bool _started, _closeRequested, _closed;
    public GalleryExperienceWindow(GallerySession session, IDfuiAuthService auth, ILogger<GalleryExperienceWindow> logger)
    {
        _session = session; _auth = auth; _logger = logger;
        _root = (Grid)XamlReader.Load("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="{ThemeResource DfCanvas}">
              <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/><RowDefinition/></Grid.RowDefinitions>
              <Grid Padding="24,8" ColumnSpacing="24">
                <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
                <TextBlock x:Name="Caption" Style="{StaticResource DfBody}" FontSize="18" VerticalAlignment="Center"/>
                <Button x:Name="Return" Grid.Column="1" Style="{StaticResource DfPlainButton}" AutomationProperties.AutomationId="GalleryReturn"/>
              </Grid>
              <TextBlock x:Name="Hint" Grid.Row="1" TextWrapping="Wrap" Margin="24,12" Style="{StaticResource DfSecondaryText}"/>
              <ContentControl x:Name="Surface" Grid.Row="2" HorizontalContentAlignment="Stretch" VerticalContentAlignment="Stretch"/>
            </Grid>
            """);
        Content = _root; _surface = (ContentControl)_root.FindName("Surface");
        _title = (TextBlock)_root.FindName("Caption"); _return = (Button)_root.FindName("Return"); _hint = (TextBlock)_root.FindName("Hint");
        // This window is always full screen. A normal in-content return toolbar
        // avoids creating a non-client input site that has no visible title bar.
        _return.Click += OnReturn; _root.Loaded += OnLoaded; Closed += OnClosed;
        _session.LanguageChanged += OnLanguage;
    }
    public void ShowSample(string sample)
    {
        if (_sample is not null || sample is not ("login" or "startup")) throw new ArgumentException("Invalid or already started experience.", nameof(sample));
        _sample = sample; AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen); Localize();
        if (_root.IsLoaded) Begin();
    }
    private void OnLoaded(object sender, RoutedEventArgs args) { if (_sample is not null) Begin(); }
    private void Localize()
    {
        if (_sample is null) return;
        Title = _title.Text = _session.Get("Sample_" + _sample);
        _return.Content = _session.Get("ReturnToGallery");
        _hint.Text = _session.Get(_sample == "login" ? "RoleHint" : "StartupHint");
    }
    private void OnLanguage(object? sender, EventArgs args) => Localize();
    private async void Begin()
    {
        if (_started) return;
        _started = true; var token = _closing.Token;
        try
        {
            if (_sample == "login")
            {
                _login = new IndustrialLoginView(); _login.BindAuthService(_auth); _login.PrepareForSignIn();
                _login.Authenticated += OnAuthenticated; _surface.Content = _login;
                return;
            }
            var overlay = new StartupOverlay(); _surface.Content = overlay;
            overlay.Begin(_session.Get("Working"));
            for (int step = 1; step <= 5; step++)
            {
                await Task.Delay(240, token); overlay.Report(step / 5d, _session.Get("Working"));
            }
            await overlay.RevealAsync(token);
            if (!token.IsCancellationRequested) _hint.Text = _session.Get("StartupComplete");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) { _logger.LogWarning(error, "Gallery experience failed"); if (!token.IsCancellationRequested) _hint.Text = _session.Get("Failed"); }
    }
    private void OnAuthenticated(object? sender, DfuiUserSession session) => RequestClose();
    private void OnReturn(object sender, RoutedEventArgs args) => RequestClose();
    private void RequestClose()
    {
        if (_closed || _closeRequested) return;
        _closeRequested = true;
        _closing.Cancel();
        _return.IsEnabled = false;
        // A queued callback can still run inside native input/presenter teardown.
        // Leave that dispatch frame before destroying this full-screen input site.
        _closeTimer = _root.DispatcherQueue.CreateTimer();
        _closeTimer.Interval = TimeSpan.FromMilliseconds(250);
        _closeTimer.IsRepeating = false;
        _closeTimer.Tick += OnCloseTimer;
        _closeTimer.Start();
    }
    private void OnCloseTimer(DispatcherQueueTimer timer, object args)
    {
        timer.Stop(); timer.Tick -= OnCloseTimer; _closeTimer = null;
        if (!_closed) Close();
    }
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _closed = true;
        if (_closeTimer is { } timer) { timer.Stop(); timer.Tick -= OnCloseTimer; _closeTimer = null; }
        _closing.Cancel(); _closing.Dispose();
        if (_login is not null) _login.Authenticated -= OnAuthenticated;
        // Closed is raised while WinUI tears down the content island. Changing its
        // visual tree here can re-enter Microsoft.UI.Input after the island closes.
        // Unsubscribe managed handlers and let the window release its own content.
        _login = null;
        _session.LanguageChanged -= OnLanguage; _root.Loaded -= OnLoaded; _return.Click -= OnReturn; Closed -= OnClosed;
    }
}
