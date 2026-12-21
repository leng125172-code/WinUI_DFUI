// ============================================================================
// 文件名称 / File Name   : IndustrialLoginView.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 LoginView 的登录与账号切换。
//                          Coordinates sign-in and account switching for LoginView in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 LoginView。
//                          Map view data and interaction results to LoginView.
// 关键约束 / Constraints : 凭据只交给认证服务，界面提示不得回显敏感输入。
//                          Keep credentials inside the authentication flow and out of display messages.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Controls 中组织 LoginView 的登录与账号切换。
/// <para>Templated industrial sign-in surface for password, verification code and badge credentials.</para>
/// </summary>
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

    /// <summary>
    /// BrandContent 的元数据默认值为 <c>null</c>，有效值变化时调用 OnBrandChanged。
    /// <para>BrandContent defaults to <c>null</c> in metadata. Effective changes invoke OnBrandChanged.</para>
    /// </summary>
    public static readonly DependencyProperty BrandContentProperty = DependencyProperty.Register(
        nameof(BrandContent), typeof(UIElement), typeof(IndustrialLoginView), new PropertyMetadata(null, OnBrandChanged));

    /// <summary>
    /// ExtraActions 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ExtraActions uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ExtraActionsProperty = DependencyProperty.Register(
        nameof(ExtraActions), typeof(UIElement), typeof(IndustrialLoginView), new PropertyMetadata(null));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 BrandTitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.BrandTitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty BrandTitleProperty = DependencyProperty.Register(
        nameof(BrandTitle), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginBrandTitle")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 BrandSubtitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.BrandSubtitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty BrandSubtitleProperty = DependencyProperty.Register(
        nameof(BrandSubtitle), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginBrandSubtitle")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 HeroFooterText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.HeroFooterText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty HeroFooterTextProperty = DependencyProperty.Register(
        nameof(HeroFooterText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginHeroFooter")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 FormFooterText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.FormFooterText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty FormFooterTextProperty = DependencyProperty.Register(
        nameof(FormFooterText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginFormFooter")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 SupportText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.SupportText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SupportTextProperty = DependencyProperty.Register(
        nameof(SupportText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginSupport")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 AgreementText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.AgreementText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AgreementTextProperty = DependencyProperty.Register(
        nameof(AgreementText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginAgreement")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 AgreementRequiredMessage 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.AgreementRequiredMessage. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AgreementRequiredMessageProperty = DependencyProperty.Register(
        nameof(AgreementRequiredMessage), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginAgreementRequired")));

    /// <summary>
    /// HeroImageSource 的元数据默认值为 <c>null</c>，有效值变化时调用 OnHeroSourceChanged。
    /// <para>HeroImageSource defaults to <c>null</c> in metadata. Effective changes invoke OnHeroSourceChanged.</para>
    /// </summary>
    public static readonly DependencyProperty HeroImageSourceProperty = DependencyProperty.Register(
        nameof(HeroImageSource), typeof(Uri), typeof(IndustrialLoginView), new PropertyMetadata(null, OnHeroSourceChanged));

    /// <summary>
    /// LoginMode 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>DfuiLoginKind.Password</c>。
    /// <para>LoginMode uses the metadata default <c>DfuiLoginKind.Password</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty LoginModeProperty = DependencyProperty.Register(
        nameof(LoginMode), typeof(DfuiLoginKind), typeof(IndustrialLoginView), new PropertyMetadata(DfuiLoginKind.Password));

    /// <summary>
    /// VerificationSecondsRemaining 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>VerificationSecondsRemaining uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty VerificationSecondsRemainingProperty = DependencyProperty.Register(
        nameof(VerificationSecondsRemaining), typeof(int), typeof(IndustrialLoginView), new PropertyMetadata(0));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 CodeRequestText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.CodeRequestText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CodeRequestTextProperty = DependencyProperty.Register(
        nameof(CodeRequestText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginGetCode")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 SubmitText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.SubmitText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SubmitTextProperty = DependencyProperty.Register(
        nameof(SubmitText), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(ControlsText.Get("LoginSubmit")));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 ErrorMessage 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.ErrorMessage. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 LockNotice 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.LockNotice. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LockNoticeProperty = DependencyProperty.Register(
        nameof(LockNotice), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    /// <summary>
    /// 供 IndustrialLoginView 的绑定和样式定位 CodeHint 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLoginView.CodeHint. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CodeHintProperty = DependencyProperty.Register(
        nameof(CodeHint), typeof(string), typeof(IndustrialLoginView), new PropertyMetadata(""));

    /// <summary>
    /// 建立 IndustrialLoginView 的初始状态，供登录与账号切换使用。
    /// <para>Prepares the initial IndustrialLoginView state for sign-in and account switching.</para>
    /// </summary>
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

    /// <summary>
    /// 品牌区的自定义内容，尺寸由实际布局决定。
    /// <para>Custom brand content sized by the layout pass.</para>
    /// </summary>
    public UIElement? BrandContent
    {
        get => (UIElement?)GetValue(BrandContentProperty);
        set => SetValue(BrandContentProperty, value);
    }

    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 ExtraActions，本地赋值时注意依赖属性优先级。
    /// <para>Controls extra actions on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? ExtraActions
    {
        get => (UIElement?)GetValue(ExtraActionsProperty);
        set => SetValue(ExtraActionsProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialLoginView 的 Brand Title，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView brand title.</para>
    /// </summary>
    public string BrandTitle
    {
        get => (string?)GetValue(BrandTitleProperty) ?? "";
        set => SetValue(BrandTitleProperty, value);
    }

    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 BrandSubtitle，本地赋值时注意依赖属性优先级。
    /// <para>Controls brand subtitle on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public string BrandSubtitle
    {
        get => (string?)GetValue(BrandSubtitleProperty) ?? "";
        set => SetValue(BrandSubtitleProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialLoginView 的 Hero Footer Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView hero footer text.</para>
    /// </summary>
    public string HeroFooterText
    {
        get => (string?)GetValue(HeroFooterTextProperty) ?? "";
        set => SetValue(HeroFooterTextProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialLoginView 的 Form Footer Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView form footer text.</para>
    /// </summary>
    public string FormFooterText
    {
        get => (string?)GetValue(FormFooterTextProperty) ?? "";
        set => SetValue(FormFooterTextProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialLoginView 的 Support Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView support text.</para>
    /// </summary>
    public string SupportText
    {
        get => (string?)GetValue(SupportTextProperty) ?? "";
        set => SetValue(SupportTextProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialLoginView 的 Agreement Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView agreement text.</para>
    /// </summary>
    public string AgreementText
    {
        get => (string?)GetValue(AgreementTextProperty) ?? "";
        set => SetValue(AgreementTextProperty, value);
    }

    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 AgreementRequiredMessage，本地赋值时注意依赖属性优先级。
    /// <para>Controls agreement required message on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public string AgreementRequiredMessage
    {
        get => (string?)GetValue(AgreementRequiredMessageProperty) ?? "";
        set => SetValue(AgreementRequiredMessageProperty, value);
    }

    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 HeroImageSource，本地赋值时注意依赖属性优先级。
    /// <para>Controls hero image source on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public Uri? HeroImageSource
    {
        get => (Uri?)GetValue(HeroImageSourceProperty);
        set => SetValue(HeroImageSourceProperty, value);
    }

    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 LoginMode，本地赋值时注意依赖属性优先级。
    /// <para>Controls login mode on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public DfuiLoginKind LoginMode => (DfuiLoginKind)GetValue(LoginModeProperty);
    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 VerificationSecondsRemaining，本地赋值时注意依赖属性优先级。
    /// <para>Controls verification seconds remaining on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public int VerificationSecondsRemaining => (int)GetValue(VerificationSecondsRemainingProperty);
    /// <summary>
    /// 呈现 IndustrialLoginView 的 Code Request Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView code request text.</para>
    /// </summary>
    public string CodeRequestText => (string?)GetValue(CodeRequestTextProperty) ?? "";
    /// <summary>
    /// 呈现 IndustrialLoginView 的 Submit Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView submit text.</para>
    /// </summary>
    public string SubmitText => (string?)GetValue(SubmitTextProperty) ?? "";
    /// <summary>
    /// 供用户排查输入或执行问题的说明，避免包含敏感数据。
    /// <para>User-facing error detail without sensitive information.</para>
    /// </summary>
    public string ErrorMessage => (string?)GetValue(ErrorMessageProperty) ?? "";
    /// <summary>
    /// 由 IndustrialLoginView 的绑定或样式提供 LockNotice，本地赋值时注意依赖属性优先级。
    /// <para>Controls lock notice on IndustrialLoginView. Local values take precedence over styles.</para>
    /// </summary>
    public string LockNotice => (string?)GetValue(LockNoticeProperty) ?? "";
    /// <summary>
    /// 呈现 IndustrialLoginView 的 Code Hint，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLoginView code hint.</para>
    /// </summary>
    public string CodeHint => (string?)GetValue(CodeHintProperty) ?? "";

    /// <summary>
    /// 供 IndustrialLoginView 呈现 Demo Verification Code Hint，不作为持久化标识。
    /// <para>Presentation text for IndustrialLoginView demo verification code hint. Do not use it as a persisted key.</para>
    /// </summary>
    public string? DemoVerificationCodeHint { get; set; }

    /// <summary>
    /// 供 IndustrialLoginView 处理登录与账号切换时使用的 DemoScanRequest，按 DfuiLoginRequest? 契约传递。
    /// <para>Optional sample credentials for a test environment. A production scanner supplies its own credentials.</para>
    /// </summary>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>value is not null &amp;&amp; value.Kind != DfuiLoginKind.QrScan</c>。 / Rejected when a guard holds, including <c>value is not null &amp;&amp; value.Kind != DfuiLoginKind.QrScan</c>.</exception>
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

    /// <summary>
    /// 在 IndustrialLoginView 的 Authenticated 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialLoginView subscribers of Authenticated. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<DfuiUserSession>? Authenticated;
    /// <summary>
    /// 在 IndustrialLoginView 的 Verification Code Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialLoginView subscribers of Verification Code Requested. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<string>? VerificationCodeRequested;

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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

    /// <summary>
    /// 为 IndustrialLoginView 约定 Bind Auth Service 的调用边界，依据登录与账号切换的当前状态处理。
    /// <para>Defines the bind auth service operation for sign-in and account switching within IndustrialLoginView.</para>
    /// </summary>
    /// <param name="authService">读取当前登录会话并执行身份校验，权限判定以最新会话为准。不可为空。 / Resolves and authenticates the current session. Recheck permissions when the session changes. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void BindAuthService(IDfuiAuthService authService)
    {
        ArgumentNullException.ThrowIfNull(authService);
        _authService = authService;
    }

    /// <summary>
    /// IndustrialLoginView 处理 Prepare For Sign In 时使用 ShowError，结果受本次调用上下文约束。
    /// <para>Uses ShowError in the IndustrialLoginView path for prepare for sign in.</para>
    /// </summary>
    /// <param name="lockNotice">传给 SetValue 的 string? 输入。省略时为 <c>null</c>。 / string? input to SetValue. Defaults to <c>null</c>.</param>
    public void PrepareForSignIn(string? lockNotice = null)
    {
        ShowError(null);
        SetValue(LockNoticeProperty, lockNotice ?? "");
    }

    /// <summary>
    /// IndustrialLoginView 处理 Fill Credentials 时使用 CaptureFields，结果受本次调用上下文约束。
    /// <para>Uses CaptureFields in the IndustrialLoginView path for fill credentials.</para>
    /// </summary>
    /// <param name="account">传给 FillCredentials 的 string 输入。 / string input to FillCredentials.</param>
    /// <param name="secret">传给 FillCredentials 的 string 输入。 / string input to FillCredentials.</param>
    /// <param name="kind">传给 SetMode 的 DfuiLoginKind 输入。省略时为 <c>DfuiLoginKind.Password</c>。 / DfuiLoginKind input to SetMode. Defaults to <c>DfuiLoginKind.Password</c>.</param>
    /// <param name="acceptAgreement">用户是否已确认操作协议，不能由账号预填状态推断。省略时为 <c>true</c>。 / Explicit consent to the operating terms, independent of prefilled credentials. Defaults to <c>true</c>.</param>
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

    /// <summary>
    /// IndustrialLoginView 处理 Set Mode 时使用 IsDefined，结果受本次调用上下文约束。
    /// <para>Uses IsDefined in the IndustrialLoginView path for set mode.</para>
    /// </summary>
    /// <param name="kind">传给 SetValue 的 DfuiLoginKind 输入。 / DfuiLoginKind input to SetValue.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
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

    /// <summary>
    /// 在 IndustrialLoginView 中调度 Submit Scan，调用方需要观察异步结果及异常。
    /// <para>Submits a QR or badge credential supplied by a scanner. Call on the UI thread.</para>
    /// </summary>
    /// <param name="identifier">传给 DfuiLoginRequest 的 string 输入。不可为空。 / string input to DfuiLoginRequest. Required.</param>
    /// <param name="credential">传给 DfuiLoginRequest 的 string 输入。不可为空。 / string input to DfuiLoginRequest. Required.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
