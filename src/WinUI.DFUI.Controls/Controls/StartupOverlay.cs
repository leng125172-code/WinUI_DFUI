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
        Loading,
        Failed,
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

    public static readonly DependencyProperty BrandContentProperty = DependencyProperty.Register(
        nameof(BrandContent), typeof(UIElement), typeof(StartupOverlay), new PropertyMetadata(null));

    public static readonly DependencyProperty HeadingProperty = DependencyProperty.Register(
        nameof(Heading), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupHeading")));

    public static readonly DependencyProperty SloganProperty = DependencyProperty.Register(
        nameof(Slogan), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupSlogan")));

    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(string), typeof(StartupOverlay), new PropertyMetadata(ControlsText.Get("StartupStatus")));

    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(StartupOverlay), new PropertyMetadata(""));

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(StartupOverlay), new PropertyMetadata(0.0));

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

    public event EventHandler? RetryRequested;

    public UIElement? BrandContent
    {
        get => (UIElement?)GetValue(BrandContentProperty);
        set => SetValue(BrandContentProperty, value);
    }

    public string Heading
    {
        get => (string?)GetValue(HeadingProperty) ?? "";
        set => SetValue(HeadingProperty, value);
    }

    public string Slogan
    {
        get => (string?)GetValue(SloganProperty) ?? "";
        set => SetValue(SloganProperty, value);
    }

    public string Status => (string?)GetValue(StatusProperty) ?? "";
    public string ErrorMessage => (string?)GetValue(ErrorMessageProperty) ?? "";
    public double Progress => (double)GetValue(ProgressProperty);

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

    public void Report(double progress, string status)
    {
        if (!double.IsFinite(progress))
            throw new ArgumentOutOfRangeException(nameof(progress));
        SetValue(StatusProperty, status);
        NotifyAccessibility(_stageLabel, status, AutomationNotificationKind.Other);
        double reported = Math.Clamp(progress, 0, 1);
        if (reported > Progress)
            SetProgress(reported, animate: _uiSettings.AnimationsEnabled && IsLoaded);
    }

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

        public void SetHeight(double height) => _values.InsertScalar("Height", (float)height);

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

        public void Dispose()
        {
            _fill?.StopAnimation("Scale.Y");
            _markerProperties?.StopAnimation("Translation.Y");
            _values.StopAnimation("Fraction");
            _values.Dispose();
        }
    }
}
