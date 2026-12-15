using System.Diagnostics;
using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Security;
using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

/// <summary>Templated industrial sign-in surface for password, verification code and badge credentials.</summary>
[TemplatePart(Name = "PART_QrModeToggle", Type = typeof(Button))]
[TemplatePart(Name = "PART_CodeTabButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_PasswordTabButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SendCodeButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SimulateScanButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_SubmitButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_AccountBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_PasswordBox", Type = typeof(PasswordBox))]
[TemplatePart(Name = "PART_CodeAccountBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_VerifyCodeBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_HeroImageControl", Type = typeof(Image))]
[TemplatePart(Name = "PART_AgreementCheck", Type = typeof(CheckBox))]
[TemplatePart(Name = "PART_CenterCardCol", Type = typeof(ColumnDefinition))]
[TemplateVisualState(GroupName = "LoginModeStates", Name = "PasswordLogin")]
[TemplateVisualState(GroupName = "LoginModeStates", Name = "VerificationCodeLogin")]
[TemplateVisualState(GroupName = "LoginModeStates", Name = "ScanLogin")]
public class IndustrialLoginView : Control
{
    private const int CodeCooldownSeconds = 60;
    private readonly DispatcherQueueTimer _countdownTimer;
    private IDfuiAuthService? _authService;
    private DfuiLoginRequest? _demoScanRequest;
    private DfuiLoginKind _lastFormKind;
    private long? _countdownStarted;
    private bool _submitting;
    private Image? _hero;
    private BitmapImage? _heroBitmap;
    private CheckBox? _agreement;
    private ColumnDefinition? _cardColumn;
    private string _account = "", _password = "", _codeAccount = "", _code = "";
    private bool _acceptedAgreement;
    private Button? _qrToggle;
    private Button? _codeTab;
    private Button? _passwordTab;
    private Button? _sendCode;
    private Button? _simulateScan;
    private Button? _submit;
    private TextBox? _accountBox;
    private PasswordBox? _passwordBox;
    private TextBox? _codeAccountBox;
    private TextBox? _codeBox;

    public static readonly DependencyProperty BrandContentProperty = DependencyProperty.Register(
        nameof(BrandContent), typeof(UIElement), typeof(IndustrialLoginView), new PropertyMetadata(null, OnBrandChanged));

    public static readonly DependencyProperty ExtraActionsProperty = DependencyProperty.Register(
        nameof(ExtraActions), typeof(UIElement), typeof(IndustrialLoginView), new PropertyMetadata(null));

    public static readonly DependencyProperty BrandTitleProperty = DependencyProperty.Register(
        nameof(BrandTitle), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginBrandTitle")));

    public static readonly DependencyProperty BrandSubtitleProperty = DependencyProperty.Register(
        nameof(BrandSubtitle), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginBrandSubtitle")));

    public static readonly DependencyProperty HeroFooterTextProperty = DependencyProperty.Register(
        nameof(HeroFooterText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginHeroFooter")));

    public static readonly DependencyProperty FormFooterTextProperty = DependencyProperty.Register(
        nameof(FormFooterText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginFormFooter")));

    public static readonly DependencyProperty SupportTextProperty = DependencyProperty.Register(
        nameof(SupportText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginSupport")));

    public static readonly DependencyProperty AgreementTextProperty = DependencyProperty.Register(
        nameof(AgreementText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginAgreement")));

    public static readonly DependencyProperty AgreementRequiredMessageProperty = DependencyProperty.Register(
        nameof(AgreementRequiredMessage), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginAgreementRequired")));

    public static readonly DependencyProperty HeroImageSourceProperty = DependencyProperty.Register(
        nameof(HeroImageSource), typeof(Uri), typeof(IndustrialLoginView), new PropertyMetadata(null, OnHeroSourceChanged));

    public static readonly DependencyProperty LoginModeProperty = DependencyProperty.Register(
        nameof(LoginMode), typeof(DfuiLoginKind), typeof(IndustrialLoginView), new PropertyMetadata(DfuiLoginKind.Password));

    public static readonly DependencyProperty VerificationSecondsRemainingProperty = DependencyProperty.Register(
        nameof(VerificationSecondsRemaining), typeof(int), typeof(IndustrialLoginView), new PropertyMetadata(0));

    public static readonly DependencyProperty CodeRequestTextProperty = DependencyProperty.Register(
        nameof(CodeRequestText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginGetCode")));

    public static readonly DependencyProperty SubmitTextProperty = DependencyProperty.Register(
        nameof(SubmitText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginSubmit")));

    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    public static readonly DependencyProperty LockNoticeProperty = DependencyProperty.Register(
        nameof(LockNotice), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    public static readonly DependencyProperty CodeHintProperty = DependencyProperty.Register(
        nameof(CodeHint), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    public IndustrialLoginView()
    {
        DefaultStyleKey = typeof(IndustrialLoginView);
        AutomationProperties.SetName(this, ControlsText.Get("LoginName"));
        _countdownTimer = DispatcherQueue.CreateTimer();
        _countdownTimer.Interval = TimeSpan.FromSeconds(1);
        _countdownTimer.Tick += (sender, _) => RefreshCountdown();
        Loaded += (_, _) => RefreshCountdown();
        Unloaded += (_, _) => { if (!IsLoaded) _countdownTimer.Stop(); };
        ActualThemeChanged += (_, _) => UpdateHeroState();
        SizeChanged += (_, _) => UpdateLayoutState();
    }

    public UIElement? BrandContent
    {
        get => (UIElement?)GetValue(BrandContentProperty);
        set => SetValue(BrandContentProperty, value);
    }

    public UIElement? ExtraActions
    {
        get => (UIElement?)GetValue(ExtraActionsProperty);
        set => SetValue(ExtraActionsProperty, value);
    }

    public string BrandTitle
    {
        get => (string?)GetValue(BrandTitleProperty) ?? "";
        set => SetValue(BrandTitleProperty, value);
    }

    public string BrandSubtitle
    {
        get => (string?)GetValue(BrandSubtitleProperty) ?? "";
        set => SetValue(BrandSubtitleProperty, value);
    }

    public string HeroFooterText
    {
        get => (string?)GetValue(HeroFooterTextProperty) ?? "";
        set => SetValue(HeroFooterTextProperty, value);
    }

    public string FormFooterText
    {
        get => (string?)GetValue(FormFooterTextProperty) ?? "";
        set => SetValue(FormFooterTextProperty, value);
    }

    public string SupportText
    {
        get => (string?)GetValue(SupportTextProperty) ?? "";
        set => SetValue(SupportTextProperty, value);
    }

    public string AgreementText
    {
        get => (string?)GetValue(AgreementTextProperty) ?? "";
        set => SetValue(AgreementTextProperty, value);
    }

    public string AgreementRequiredMessage
    {
        get => (string?)GetValue(AgreementRequiredMessageProperty) ?? "";
        set => SetValue(AgreementRequiredMessageProperty, value);
    }

    public Uri? HeroImageSource
    {
        get => (Uri?)GetValue(HeroImageSourceProperty);
        set => SetValue(HeroImageSourceProperty, value);
    }

    public DfuiLoginKind LoginMode => (DfuiLoginKind)GetValue(LoginModeProperty);
    public int VerificationSecondsRemaining => (int)GetValue(VerificationSecondsRemainingProperty);
    public string CodeRequestText => (string?)GetValue(CodeRequestTextProperty) ?? "";
    public string SubmitText => (string?)GetValue(SubmitTextProperty) ?? "";
    public string ErrorMessage => (string?)GetValue(ErrorMessageProperty) ?? "";
    public string LockNotice => (string?)GetValue(LockNoticeProperty) ?? "";
    public string CodeHint => (string?)GetValue(CodeHintProperty) ?? "";

    public string? DemoVerificationCodeHint { get; set; }

    /// <summary>Optional sample credentials for a test environment. A production scanner supplies its own credentials.</summary>
    public DfuiLoginRequest? DemoScanRequest
    {
        get => _demoScanRequest;
        set
        {
            if (value is not null && value.Kind != DfuiLoginKind.QrScan)
                throw new ArgumentException("Demo scan credentials require the QR login mode.", nameof(value));
            _demoScanRequest = value;
            UpdateScanDemoState();
        }
    }

    public event EventHandler<DfuiUserSession>? Authenticated;
    public event EventHandler<string>? VerificationCodeRequested;

    protected override void OnApplyTemplate()
    {
        CaptureFields();
        ClearFieldParts();
        base.OnApplyTemplate();

        ConnectButton(ref _qrToggle, "PART_QrModeToggle", OnToggleQrMode);
        ConnectButton(ref _codeTab, "PART_CodeTabButton", OnSelectCodeTab);
        ConnectButton(ref _passwordTab, "PART_PasswordTabButton", OnSelectPasswordTab);
        ConnectButton(ref _sendCode, "PART_SendCodeButton", OnSendCodeClick);
        ConnectButton(ref _simulateScan, "PART_SimulateScanButton", OnSimulateScanClick);
        ConnectButton(ref _submit, "PART_SubmitButton", OnSubmitClick);
        _accountBox = ConnectField<TextBox>("PART_AccountBox");
        _passwordBox = ConnectField<PasswordBox>("PART_PasswordBox");
        _codeAccountBox = ConnectField<TextBox>("PART_CodeAccountBox");
        _codeBox = ConnectField<TextBox>("PART_VerifyCodeBox");
        _agreement = GetTemplateChild("PART_AgreementCheck") as CheckBox;
        _hero = GetTemplateChild("PART_HeroImageControl") as Image;
        _cardColumn = GetTemplateChild("PART_CenterCardCol") as ColumnDefinition;
        if (_hero is not null)
            _hero.Source = _heroBitmap;

        RestoreFields();
        UpdateMode();
        UpdateHeroState();
        UpdateBrand();
        UpdateScanDemoState();
        UpdateSubmission();
        UpdateFieldFocus();
        UpdateLayoutState();
        RefreshCountdown();
    }

    private void ConnectButton(ref Button? button, string name, RoutedEventHandler handler)
    {
        if (button is not null)
            button.Click -= handler;
        button = GetTemplateChild(name) as Button;
        if (button is not null)
            button.Click += handler;
    }

    private T? ConnectField<T>(string name) where T : Control
    {
        if (GetTemplateChild(name) is not T field)
            return null;
        field.KeyDown += OnFieldKeyDown;
        field.GotFocus += OnFieldFocusChanged;
        field.LostFocus += OnFieldFocusChanged;
        return field;
    }

    private void ClearFieldParts()
    {
        foreach (var field in new Control?[] { _accountBox, _passwordBox, _codeAccountBox, _codeBox })
        {
            if (field is null)
                continue;
            field.KeyDown -= OnFieldKeyDown;
            field.GotFocus -= OnFieldFocusChanged;
            field.LostFocus -= OnFieldFocusChanged;
        }
        if (_passwordBox is not null)
            _passwordBox.Password = "";
        if (_codeBox is not null)
            _codeBox.Text = "";
    }

    private void CaptureFields()
    {
        _account = _accountBox?.Text ?? _account;
        _password = _passwordBox?.Password ?? _password;
        _codeAccount = _codeAccountBox?.Text ?? _codeAccount;
        _code = _codeBox?.Text ?? _code;
        _acceptedAgreement = _agreement?.IsChecked ?? _acceptedAgreement;
    }

    private void RestoreFields()
    {
        if (_accountBox is not null) _accountBox.Text = _account;
        if (_passwordBox is not null) _passwordBox.Password = _password;
        if (_codeAccountBox is not null) _codeAccountBox.Text = _codeAccount;
        if (_codeBox is not null) _codeBox.Text = _code;
        if (_agreement is not null) _agreement.IsChecked = _acceptedAgreement;
        // A realized native input owns its current secret; only retain a value while no input exists.
        if (_passwordBox is not null) _password = "";
        if (_codeBox is not null) _code = "";
    }

    public void BindAuthService(IDfuiAuthService authService)
    {
        ArgumentNullException.ThrowIfNull(authService);
        _authService = authService;
    }

    public void PrepareForSignIn(string? lockNotice = null)
    {
        ShowError(null);
        SetValue(LockNoticeProperty, lockNotice ?? "");
    }

    public void FillCredentials(string account, string secret, DfuiLoginKind kind = DfuiLoginKind.Password, bool acceptAgreement = true)
    {
        CaptureFields();
        SetMode(kind);
        if (kind == DfuiLoginKind.Password)
        {
            _account = account;
            _password = secret;
        }
        else if (kind == DfuiLoginKind.VerificationCode)
        {
            _codeAccount = account;
            _code = secret;
        }
        _acceptedAgreement = acceptAgreement;
        RestoreFields();
    }

    public void SetMode(DfuiLoginKind kind)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        SetValue(LoginModeProperty, kind);
        if (kind != DfuiLoginKind.QrScan)
            _lastFormKind = kind;
        ShowError(null);
        UpdateMode();
    }

    private void UpdateMode()
    {
        var mode = LoginMode;
        SetValue(SubmitTextProperty, ControlsText.Get(mode == DfuiLoginKind.VerificationCode ? "LoginVerifyAndSubmit" : "LoginSubmit"));
        if (_qrToggle is not null)
        {
            string action = ControlsText.Get(mode == DfuiLoginKind.QrScan ? "LoginSwitchToAccount" : "LoginSwitchToScan");
            AutomationProperties.SetName(_qrToggle, action);
            ToolTipService.SetToolTip(_qrToggle, action);
        }
        VisualStateManager.GoToState(this, mode switch
        {
            DfuiLoginKind.VerificationCode => "VerificationCodeLogin",
            DfuiLoginKind.QrScan => "ScanLogin",
            _ => "PasswordLogin"
        }, false);
    }

    private static void OnBrandChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialLoginView)sender).UpdateBrand();

    private void UpdateBrand() =>
        VisualStateManager.GoToState(this, BrandContent is null ? "DefaultLoginBrand" : "CustomLoginBrand", false);

    private static void OnHeroSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (IndustrialLoginView)sender;
        view._heroBitmap = view.HeroImageSource is { } uri ? new BitmapImage(uri) : null;
        if (view._hero is not null)
            view._hero.Source = view._heroBitmap;
        view.UpdateHeroState();
    }

    private void UpdateHeroState() =>
        VisualStateManager.GoToState(this, ActualTheme != ElementTheme.Dark && _heroBitmap is not null ? "ImageHero" : "DrawnHero", false);

    private void UpdateScanDemoState() =>
        VisualStateManager.GoToState(this, DemoScanRequest is null ? "ScanDemoHidden" : "ScanDemoAvailable", false);

    private void UpdateSubmission() =>
        VisualStateManager.GoToState(this, _submitting ? "LoginSubmitting" : "LoginReady", false);

    private void OnFieldFocusChanged(object sender, RoutedEventArgs args) => UpdateFieldFocus();

    private void UpdateFieldFocus()
    {
        UpdateFocusState(_accountBox, "Account");
        UpdateFocusState(_passwordBox, "Password");
        UpdateFocusState(_codeAccountBox, "CodeAccount");
        UpdateFocusState(_codeBox, "CodeInput");
    }

    private void UpdateFocusState(Control? field, string statePrefix) =>
        VisualStateManager.GoToState(this, statePrefix + (field is { FocusState: not FocusState.Unfocused } ? "Focused" : "Unfocused"), false);

    private void UpdateLayoutState()
    {
        double width = ActualWidth;
        bool showHero = width >= 880;
        VisualStateManager.GoToState(this, showHero ? "WideLogin" : "NarrowLogin", false);
        if (_cardColumn is { } column)
            column.Width = new GridLength(Math.Clamp((showHero ? width / 2 : width) - 32, 320, 468));
    }

    private void OnToggleQrMode(object sender, RoutedEventArgs args) =>
        SetMode(LoginMode == DfuiLoginKind.QrScan ? _lastFormKind : DfuiLoginKind.QrScan);

    private void OnSelectCodeTab(object sender, RoutedEventArgs args) => SetMode(DfuiLoginKind.VerificationCode);
    private void OnSelectPasswordTab(object sender, RoutedEventArgs args) => SetMode(DfuiLoginKind.Password);

    private void OnSendCodeClick(object sender, RoutedEventArgs args)
    {
        RefreshCountdown();
        if (VerificationSecondsRemaining > 0)
            return;
        string identifier = (_codeAccountBox?.Text ?? _codeAccount).Trim();
        if (identifier.Length == 0)
        {
            ShowError(ControlsText.Get("LoginCodeAccountRequired"));
            return;
        }
        ShowError(null);
        _countdownStarted = Stopwatch.GetTimestamp();
        RefreshCountdown();
        SetValue(CodeHintProperty, DemoVerificationCodeHint ?? "");
        VerificationCodeRequested?.Invoke(this, identifier);
    }

    private void RefreshCountdown()
    {
        int remaining = _countdownStarted is { } start
            ? Math.Max(0, (int)Math.Ceiling(CodeCooldownSeconds - Stopwatch.GetElapsedTime(start).TotalSeconds))
            : 0;
        if (VerificationSecondsRemaining != remaining)
        {
            SetValue(VerificationSecondsRemainingProperty, remaining);
            SetValue(CodeRequestTextProperty, remaining == 0 ? ControlsText.Get("LoginGetCode")
                : string.Format(CultureInfo.CurrentCulture, ControlsText.Get("LoginCodeCooldown"), remaining));
        }
        if (remaining == 0)
        {
            _countdownStarted = null;
            _countdownTimer.Stop();
        }
        else if (IsLoaded && !_countdownTimer.IsRunning)
        {
            _countdownTimer.Start();
        }
        VisualStateManager.GoToState(this, remaining == 0 ? "CodeReady" : "CodeWaiting", false);
    }

    private async void OnSubmitClick(object sender, RoutedEventArgs args) => await SubmitFormAsync().ConfigureAwait(true);

    private async void OnSimulateScanClick(object sender, RoutedEventArgs args)
    {
        if (DemoScanRequest is { } request)
            await SubmitScanAsync(request.Identifier, request.SecretOrCode).ConfigureAwait(true);
    }

    private async void OnFieldKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            await SubmitFormAsync().ConfigureAwait(true);
        }
    }

    /// <summary>Submits a QR or badge credential supplied by a scanner. Call on the UI thread.</summary>
    public Task SubmitScanAsync(string identifier, string credential)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(credential);
        return _submitting
            ? Task.CompletedTask
            : ExecuteAuthAsync(new DfuiLoginRequest(DfuiLoginKind.QrScan, identifier, credential));
    }

    private async Task SubmitFormAsync()
    {
        var mode = LoginMode;
        if (_submitting || mode == DfuiLoginKind.QrScan)
            return;
        if (!(_agreement?.IsChecked ?? _acceptedAgreement))
        {
            ShowError(AgreementRequiredMessage);
            return;
        }

        bool passwordMode = mode == DfuiLoginKind.Password;
        string identifier = (passwordMode ? _accountBox?.Text ?? _account : _codeAccountBox?.Text ?? _codeAccount).Trim();
        string secret = passwordMode ? _passwordBox?.Password ?? _password : (_codeBox?.Text ?? _code).Trim();
        if (string.IsNullOrWhiteSpace(identifier))
        {
            ShowError(ControlsText.Get(passwordMode ? "LoginAccountRequired" : "LoginMobileRequired"));
            return;
        }
        if (string.IsNullOrWhiteSpace(secret))
        {
            ShowError(ControlsText.Get(passwordMode ? "LoginPasswordRequired" : "LoginCodeRequired"));
            return;
        }
        await ExecuteAuthAsync(new DfuiLoginRequest(mode, identifier, secret)).ConfigureAwait(true);
    }

    private async Task ExecuteAuthAsync(DfuiLoginRequest request)
    {
        if (_authService is null)
        {
            ShowError(DfuiStringCatalog.Core.Get("AuthNotConfigured"));
            return;
        }

        _submitting = true;
        UpdateSubmission();
        ShowError(null);
        try
        {
            DfuiLoginResult result = await _authService.SignInAsync(request).ConfigureAwait(true);
            if (!result.Succeeded || result.Session is null)
            {
                ShowError(result.ErrorMessage ?? ControlsText.Get("LoginAuthFailed"));
                return;
            }

            _password = _code = "";
            if (_passwordBox is not null) _passwordBox.Password = "";
            if (_codeBox is not null) _codeBox.Text = "";
            Authenticated?.Invoke(this, result.Session);
        }
        catch (Exception error)
        {
            Trace.TraceError("DFUI login request failed ({0}).", error.GetType().Name);
            ShowError(DfuiStringCatalog.Core.Get("AuthUnavailable"));
        }
        finally
        {
            _submitting = false;
            UpdateSubmission();
        }
    }

    private void ShowError(string? message) => SetValue(ErrorMessageProperty, message ?? "");
}
