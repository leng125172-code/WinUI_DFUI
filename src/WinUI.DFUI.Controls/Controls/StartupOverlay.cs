// ============================================================================
// 文件名称 / File Name   : StartupOverlay.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 StartupOverlay 的启动过程。
//                          Coordinates startup sequencing for StartupOverlay in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StartupOverlay。
//                          Map view data and interaction results to StartupOverlay.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StartupOverlay 的启动过程。
/// <para>Coordinates startup sequencing for StartupOverlay in Controls.</para>
/// </summary>
[TemplatePart(Name = "PART_Layer", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Sweep", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_ProgressFill", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_ProgressMarker", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_ProgressScale", Type = typeof(ScaleTransform))]
[TemplatePart(Name = "PART_MarkerOffset", Type = typeof(TranslateTransform))]
[TemplatePart(Name = "PART_ProgressLabel", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ProgressNumber", Type = typeof(Run))]
[TemplatePart(Name = "PART_StageLabel", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_FailureLabel", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_RetryButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_TitlePanel", Type = typeof(FrameworkElement))]
[TemplateVisualState(GroupName = "StartupStates", Name = "Loading")]
[TemplateVisualState(GroupName = "StartupStates", Name = "Failed")]
[TemplateVisualState(GroupName = "StartupStates", Name = "RetryableFailure")]
[TemplateVisualState(GroupName = "RevealStates", Name = "AwaitingReveal")]
[TemplateVisualState(GroupName = "RevealStates", Name = "Revealing")]
public class StartupOverlay : Control
{
    private enum StartupState
    {
        /// <summary>尚在准备或检查，不能提前视为完成。 / Preparation or validation is pending.</summary>
        Loading,
        /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
        Failed,
        /// <summary>可按策略重新尝试，不能据此自动重放写入。 / Eligible for retry without implicit replay of writes.</summary>
        RetryableFailure
    }

    private readonly UISettings _uiSettings = new();
    private FrameworkElement? _layer;
    private FrameworkElement? _sweep;
    private FrameworkElement? _titlePanel;
    private FrameworkElement? _stageLabel;
    private FrameworkElement? _failureLabel;
    private TextBlock? _progressLabel;
    private Run? _progressNumber;
    private Button? _retryButton;
    private FrameworkElement? _progressFill;
    private FrameworkElement? _progressMarker;
    private ScaleTransform? _progressScale;
    private TranslateTransform? _markerOffset;
    private ProgressPresentation? _progressPresentation;
    private CancellationTokenSource? _reveal;
    private StartupState _state;
    private int _shownPercent = -1;

    /// <summary>
    /// BrandContent 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>BrandContent uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty BrandContentProperty = DependencyProperty.Register(
        nameof(BrandContent), typeof(UIElement), typeof(StartupOverlay), new PropertyMetadata(null));

    /// <summary>
    /// 供 StartupOverlay 的绑定和样式定位 Heading 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for StartupOverlay.Heading. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty HeadingProperty = DependencyProperty.Register(
        nameof(Heading), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupHeading")));

    /// <summary>
    /// 供 StartupOverlay 的绑定和样式定位 Slogan 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for StartupOverlay.Slogan. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SloganProperty = DependencyProperty.Register(
        nameof(Slogan), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupSlogan")));

    /// <summary>
    /// 供 StartupOverlay 的绑定和样式定位 Status 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for StartupOverlay.Status. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupStatus")));

    /// <summary>
    /// 供 StartupOverlay 的绑定和样式定位 ErrorMessage 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for StartupOverlay.ErrorMessage. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(StartupOverlay), new PropertyMetadata(""));

    /// <summary>
    /// Progress 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0.0</c>。
    /// <para>Progress uses the metadata default <c>0.0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(StartupOverlay), new PropertyMetadata(0.0));

    /// <summary>
    /// 建立 StartupOverlay 的初始状态，供启动过程使用。
    /// <para>Prepares the initial StartupOverlay state for startup sequencing.</para>
    /// </summary>
    public StartupOverlay()
    {
        DefaultStyleKey = typeof(StartupOverlay);
        AutomationProperties.SetName(this, ControlsText.Get("StartupName"));
        Loaded += (_, _) => EnsureProgressPresentation();
        SizeChanged += (_, args) =>
        {
            if (_layer is null)
            {
                _progressPresentation?.SetHeight(args.NewSize.Height);
                UpdateMarker();
            }
        };
        Unloaded += (_, _) =>
        {
            if (!IsLoaded)
            {
                DetachProgressPresentation();
                FinishInterruptedReveal();
            }
        };
    }

    /// <summary>
    /// 在 StartupOverlay 的 Retry Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies StartupOverlay subscribers of Retry Requested. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler? RetryRequested;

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
    /// 由 StartupOverlay 的绑定或样式提供 Heading，本地赋值时注意依赖属性优先级。
    /// <para>Controls heading on StartupOverlay. Local values take precedence over styles.</para>
    /// </summary>
    public string Heading
    {
        get => (string?)GetValue(HeadingProperty) ?? "";
        set => SetValue(HeadingProperty, value);
    }

    /// <summary>
    /// 由 StartupOverlay 的绑定或样式提供 Slogan，本地赋值时注意依赖属性优先级。
    /// <para>Controls slogan on StartupOverlay. Local values take precedence over styles.</para>
    /// </summary>
    public string Slogan
    {
        get => (string?)GetValue(SloganProperty) ?? "";
        set => SetValue(SloganProperty, value);
    }

    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status => (string?)GetValue(StatusProperty) ?? "";
    /// <summary>
    /// 供用户排查输入或执行问题的说明，避免包含敏感数据。
    /// <para>User-facing error detail without sensitive information.</para>
    /// </summary>
    public string ErrorMessage => (string?)GetValue(ErrorMessageProperty) ?? "";
    /// <summary>
    /// 当前执行进度，完成状态以最终结果为准。
    /// <para>Execution progress independent of the final outcome.</para>
    /// </summary>
    public double Progress => (double)GetValue(ProgressProperty);

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        FinishInterruptedReveal();
        DetachProgressPresentation();
        if (_layer is { } previous)
            previous.SizeChanged -= OnOverlaySizeChanged;
        if (_retryButton is { } previousRetry)
            previousRetry.Click -= OnRetryClick;

        base.OnApplyTemplate();
        _layer = GetTemplateChild("PART_Layer") as FrameworkElement;
        _sweep = GetTemplateChild("PART_Sweep") as FrameworkElement;
        _titlePanel = GetTemplateChild("PART_TitlePanel") as FrameworkElement;
        _stageLabel = GetTemplateChild("PART_StageLabel") as FrameworkElement;
        _failureLabel = GetTemplateChild("PART_FailureLabel") as FrameworkElement;
        _progressLabel = GetTemplateChild("PART_ProgressLabel") as TextBlock;
        _progressNumber = GetTemplateChild("PART_ProgressNumber") as Run;
        _retryButton = GetTemplateChild("PART_RetryButton") as Button;
        _progressFill = GetTemplateChild("PART_ProgressFill") as FrameworkElement;
        _progressMarker = GetTemplateChild("PART_ProgressMarker") as FrameworkElement;
        _progressScale = GetTemplateChild("PART_ProgressScale") as ScaleTransform;
        _markerOffset = GetTemplateChild("PART_MarkerOffset") as TranslateTransform;

        if (_layer is { } layer)
        {
            layer.SizeChanged += OnOverlaySizeChanged;
            UpdateTitleMargin(layer.ActualWidth);
        }
        if (_retryButton is { } retry)
            retry.Click += OnRetryClick;

        _shownPercent = -1;
        EnsureProgressPresentation();
        UpdateProgressVisuals();
        ApplyStates();
    }

    /// <summary>
    /// StartupOverlay 处理 Begin 时使用 CancelReveal，结果受本次调用上下文约束。
    /// <para>Uses CancelReveal in the StartupOverlay path for begin.</para>
    /// </summary>
    /// <param name="status">传给 SetValue 的 string 输入。 / string input to SetValue.</param>
    public void Begin(string status)
    {
        CancelReveal();
        _state = StartupState.Loading;
        SetValue(StatusProperty, status);
        SetValue(ErrorMessageProperty, "");
        SetProgress(0);
        ApplyStates();
        Visibility = Visibility.Visible;
    }

    /// <summary>
    /// StartupOverlay 处理 Report 时使用 IsFinite，结果受本次调用上下文约束。
    /// <para>Uses IsFinite in the StartupOverlay path for report.</para>
    /// </summary>
    /// <param name="progress">传给 Clamp 的 double 输入。 / double input to Clamp.</param>
    /// <param name="status">传给 NotifyAccessibility 的 string 输入。 / string input to NotifyAccessibility.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(progress)</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(progress)</c>.</exception>
    public void Report(double progress, string status)
    {
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (!double.IsFinite(progress))
            throw new ArgumentOutOfRangeException(nameof(progress));
        SetValue(StatusProperty, status);
        NotifyAccessibility(_stageLabel, status, AutomationNotificationKind.Other);
        double reported = Math.Clamp(progress, 0, 1);
        if (reported > Progress)
            SetProgress(reported, animate: _uiSettings.AnimationsEnabled && IsLoaded);
    }

    /// <summary>
    /// StartupOverlay 处理 Show Error 时使用 CancelReveal，结果受本次调用上下文约束。
    /// <para>Uses CancelReveal in the StartupOverlay path for show error.</para>
    /// </summary>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <param name="retryable">传给 ShowError 的 bool 输入。省略时为 <c>true</c>。 / bool input to ShowError. Defaults to <c>true</c>.</param>
    public void ShowError(string message, bool retryable = true)
    {
        CancelReveal();
        _progressPresentation?.SetProgress(Progress, animate: false);
        _state = retryable ? StartupState.RetryableFailure : StartupState.Failed;
        SetValue(StatusProperty, ControlsText.Get("StartupInterrupted"));
        SetValue(ErrorMessageProperty, message);
        ApplyStates();
        NotifyAccessibility(_failureLabel, message, AutomationNotificationKind.ActionAborted);
        if (retryable)
            _retryButton?.Focus(FocusState.Programmatic);
    }

    /// <summary>
    /// 在 StartupOverlay 中执行 Reveal，等待 AnimateSweepAsync 返回后再继续后续处理。
    /// <para>Coordinates reveal in StartupOverlay, awaiting AnimateSweepAsync before continuing.</para>
    /// </summary>
    /// <param name="token">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task RevealAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        CancelReveal();
        SetProgress(1);
        SetValue(StatusProperty, DfuiStringCatalog.Core.Get("StartupReady"));
        if (!_uiSettings.AnimationsEnabled || _layer is not { } layer || _sweep is not { } sweep)
        {
            ApplyStates();
            Visibility = Visibility.Collapsed;
            return;
        }

        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var reveal = CancellationTokenSource.CreateLinkedTokenSource(token);
        _reveal = reveal;
        ApplyStates();
        try
        {
            await AnimateSweepAsync(sweep, reveal).ConfigureAwait(true);
            await AnimateAsync(layer, nameof(Opacity), 1, 0, 300, reveal.Token).ConfigureAwait(true);
            reveal.Token.ThrowIfCancellationRequested();
            Visibility = Visibility.Collapsed;
        }
        catch (OperationCanceledException) when (reveal.IsCancellationRequested && !token.IsCancellationRequested)
        {
            // A newer presentation or a replacement template owns the overlay now.
        }
        finally
        {
            if (ReferenceEquals(_reveal, reveal))
            {
                _reveal = null;
                ApplyStates();
            }
        }
    }

    private void CancelReveal()
    {
        var previous = _reveal;
        _reveal = null;
        previous?.Cancel();
    }

    private void FinishInterruptedReveal()
    {
        if (_reveal is not null)
        {
            CancelReveal();
            Visibility = Visibility.Collapsed;
        }
    }

    private void ApplyStates()
    {
        VisualStateManager.GoToState(this, _state.ToString(), false);
        VisualStateManager.GoToState(this, _reveal is null ? "AwaitingReveal" : "Revealing", false);
    }

    private async Task AnimateSweepAsync(FrameworkElement sweep, CancellationTokenSource reveal)
    {
        var visual = ElementCompositionPreview.GetElementVisual(sweep);
        var compositor = visual.Compositor;
        visual.CenterPoint = Vector3.Zero;
        visual.Scale = new Vector3(0, 1, 1);
        using var animation = compositor.CreateScalarKeyFrameAnimation();
        using var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.64f, 0), new Vector2(0.63f, 1));
        animation.Duration = TimeSpan.FromMilliseconds(540);
        animation.InsertKeyFrame(0, 0);
        animation.InsertKeyFrame(1, 1, easing);
        using var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        batch.Completed += (_, _) => completion.TrySetResult();
        visual.StartAnimation("Scale.X", animation);
        batch.End();
        try { await completion.Task.WaitAsync(reveal.Token).ConfigureAwait(true); }
        finally
        {
            if (!ReferenceEquals(_sweep, sweep) || _reveal is null || ReferenceEquals(_reveal, reveal))
            {
                visual.StopAnimation("Scale.X");
                visual.Scale = Vector3.One;
            }
        }
    }

    private void EnsureProgressPresentation()
    {
        if (_progressPresentation is not null)
            return;

        // A template can opt in per part. Existing XAML transforms remain supported
        // for templates that provide the earlier PART_ProgressScale or PART_MarkerOffset.
        var fill = _progressScale is null ? _progressFill : null;
        var marker = _markerOffset is null ? _progressMarker : null;
        if (fill is not null || marker is not null)
            _progressPresentation = new ProgressPresentation(fill, marker, Progress, _layer?.ActualHeight ?? ActualHeight);
    }

    private void DetachProgressPresentation()
    {
        _progressPresentation?.Dispose();
        _progressPresentation = null;
    }

    private void SetProgress(double value, bool animate = false)
    {
        SetValue(ProgressProperty, value);
        _progressPresentation?.SetProgress(value, animate);
        UpdateProgressVisuals();
    }

    private void UpdateProgressVisuals()
    {
        double progress = Progress;
        if (_progressScale is { } scale)
            scale.ScaleY = progress;
        UpdateMarker();
        int percent = (int)Math.Round(progress * 100);
        if (percent == _shownPercent)
            return;
        _shownPercent = percent;
        if (_progressNumber is { } number)
            number.Text = percent.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (_progressLabel is { } label)
            AutomationProperties.SetName(label, $"{percent}%");
    }

    private void UpdateMarker()
    {
        if (_markerOffset is { } marker)
        {
            double height = _layer?.ActualHeight ?? ActualHeight;
            marker.Y = Math.Clamp(height * Progress - 76, 46, Math.Max(46, height - 106));
        }
    }

    private void UpdateTitleMargin(double width)
    {
        if (_titlePanel is { } title)
            title.Margin = width < 650 ? new Thickness(140, 25, 22, 25) : new Thickness(150, 45, 60, 55);
    }

    private void OnOverlaySizeChanged(object sender, SizeChangedEventArgs args)
    {
        _progressPresentation?.SetHeight(args.NewSize.Height);
        UpdateMarker();
        UpdateTitleMargin(args.NewSize.Width);
    }

    private void OnRetryClick(object sender, RoutedEventArgs args)
    {
        if (_state == StartupState.RetryableFailure)
            RetryRequested?.Invoke(this, EventArgs.Empty);
    }

    private static void NotifyAccessibility(UIElement? element, string message, AutomationNotificationKind kind)
    {
        if (element is not null)
        {
            FrameworkElementAutomationPeer.CreatePeerForElement(element)?.RaiseNotificationEvent(
                kind, AutomationNotificationProcessing.MostRecent, message, "DFUIStartup");
        }
    }

    private static async Task AnimateAsync(DependencyObject target, string property, double from, double to,
        int milliseconds, CancellationToken token)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        storyboard.Completed += (_, _) => completion.TrySetResult();
        storyboard.Begin();
        try { await completion.Task.WaitAsync(token).ConfigureAwait(true); }
        finally { storyboard.Stop(); }
    }

    private sealed class ProgressPresentation : IDisposable
    {
        private readonly CompositionPropertySet _values;
        private readonly Visual? _fill;
        private readonly CompositionPropertySet? _markerProperties;

        /// <summary>
        /// 为 ProgressPresentation 绑定本次使用的依赖与初始条件（fill, marker, progress, height）。
        /// <para>Initializes ProgressPresentation with the supplied fill, marker, progress, height context.</para>
        /// </summary>
        /// <param name="fill">传给 GetElementVisual 的 FrameworkElement? 输入。 / FrameworkElement? input to GetElementVisual.</param>
        /// <param name="marker">传给 GetElementVisual 的 FrameworkElement? 输入。 / FrameworkElement? input to GetElementVisual.</param>
        /// <param name="progress">传给 SetReferenceParameter 的 double 输入。 / double input to SetReferenceParameter.</param>
        /// <param name="height">布局计算可用的纵向空间。 / Vertical space available to the layout calculation.</param>
        public ProgressPresentation(FrameworkElement? fill, FrameworkElement? marker, double progress, double height)
        {
            _fill = fill is null ? null : ElementCompositionPreview.GetElementVisual(fill);
            Visual? markerVisual = null;
            if (marker is not null)
            {
                ElementCompositionPreview.SetIsTranslationEnabled(marker, true);
                markerVisual = ElementCompositionPreview.GetElementVisual(marker);
                _markerProperties = markerVisual.Properties;
            }
            var compositor = (_fill ?? markerVisual!).Compositor;
            _values = compositor.CreatePropertySet();
            _values.InsertScalar("Fraction", (float)progress);
            SetHeight(height);
            if (_fill is not null)
            {
                using var scale = compositor.CreateExpressionAnimation("progress.Fraction");
                scale.SetReferenceParameter("progress", _values);
                _fill.StartAnimation("Scale.Y", scale);
            }
            if (_markerProperties is not null)
            {
                using var offset = compositor.CreateExpressionAnimation(
                    "Clamp(progress.Height * progress.Fraction - 76.0, 46.0, Max(46.0, progress.Height - 106.0))");
                offset.SetReferenceParameter("progress", _values);
                _markerProperties.StartAnimation("Translation.Y", offset);
            }
        }

        /// <summary>
        /// ProgressPresentation 处理 Set Height 时使用 InsertScalar，结果受本次调用上下文约束。
        /// <para>Uses InsertScalar in the ProgressPresentation path for set height.</para>
        /// </summary>
        /// <param name="height">布局计算可用的纵向空间。 / Vertical space available to the layout calculation.</param>
        public void SetHeight(double height) => _values.InsertScalar("Height", (float)height);

        /// <summary>
        /// ProgressPresentation 处理 Set Progress 时使用 StopAnimation，结果受本次调用上下文约束。
        /// <para>Uses StopAnimation in the ProgressPresentation path for set progress.</para>
        /// </summary>
        /// <param name="value">传给 SetProgress 的 double 输入。 / double input to SetProgress.</param>
        /// <param name="animate">传给 SetProgress 的 bool 输入。 / bool input to SetProgress.</param>
        public void SetProgress(double value, bool animate)
        {
            if (!animate)
            {
                _values.StopAnimation("Fraction");
                _values.InsertScalar("Fraction", (float)value);
                return;
            }

            var compositor = _values.Compositor;
            using var motion = compositor.CreateScalarKeyFrameAnimation();
            using var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.33f, 0.66f), new Vector2(0.67f, 1f));
            motion.Duration = TimeSpan.FromMilliseconds(170);
            motion.InsertExpressionKeyFrame(0, "this.StartingValue");
            motion.InsertKeyFrame(1, (float)value, easing);
            _values.StartAnimation("Fraction", motion);
        }

        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            _fill?.StopAnimation("Scale.Y");
            _markerProperties?.StopAnimation("Translation.Y");
            _values.StopAnimation("Fraction");
            _values.Dispose();
        }
    }
}
