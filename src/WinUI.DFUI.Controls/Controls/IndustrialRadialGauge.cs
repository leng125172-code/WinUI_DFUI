using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using ShapePath = Microsoft.UI.Xaml.Shapes.Path;

namespace WinUI.DFUI.Controls;

public enum IndustrialGaugeMode { Radial, Level }

/// <summary>Read-only high-side threshold gauge. Raw readings are never coerced into the display range.</summary>
public class IndustrialRadialGauge : Control
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(0d, OnInputChanged));
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(100d, OnInputChanged));
    public static readonly DependencyProperty WarningThresholdProperty = DependencyProperty.Register(nameof(WarningThreshold), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    public static readonly DependencyProperty FaultThresholdProperty = DependencyProperty.Register(nameof(FaultThreshold), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(IndustrialGaugeMode), typeof(IndustrialRadialGauge), new PropertyMetadata(IndustrialGaugeMode.Radial, OnInputChanged));
    public static readonly DependencyProperty ScaleThicknessProperty = DependencyProperty.Register(nameof(ScaleThickness), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(12d, OnInputChanged));
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("", OnInputChanged));
    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(nameof(Unit), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("", OnInputChanged));
    public static readonly DependencyProperty ValueFormatProperty = DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("G6", OnInputChanged));
    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    public static readonly DependencyProperty RangeTextProperty = DependencyProperty.Register(nameof(RangeText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(nameof(Status), typeof(IndustrialStatus), typeof(IndustrialRadialGauge), new PropertyMetadata(IndustrialStatus.Neutral));
    public static readonly DependencyProperty IsReadingAvailableProperty = DependencyProperty.Register(nameof(IsReadingAvailable), typeof(bool), typeof(IndustrialRadialGauge), new PropertyMetadata(false));
    public static readonly DependencyProperty IsOutOfRangeProperty = DependencyProperty.Register(nameof(IsOutOfRange), typeof(bool), typeof(IndustrialRadialGauge), new PropertyMetadata(false));
    public static readonly DependencyProperty LegendTextProperty = DependencyProperty.Register(nameof(LegendText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    public static readonly DependencyProperty EffectiveScaleThicknessProperty = DependencyProperty.Register(nameof(EffectiveScaleThickness), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(12d));
    public static readonly DependencyProperty ReadoutWidthProperty = DependencyProperty.Register(nameof(ReadoutWidth), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(0d));
    public static readonly DependencyProperty ReadoutVisibilityProperty = DependencyProperty.Register(nameof(ReadoutVisibility), typeof(Visibility), typeof(IndustrialRadialGauge), new PropertyMetadata(Visibility.Collapsed));
    public static readonly DependencyProperty FooterReadoutVisibilityProperty = DependencyProperty.Register(nameof(FooterReadoutVisibility), typeof(Visibility), typeof(IndustrialRadialGauge), new PropertyMetadata(Visibility.Visible));
    private Canvas? _plot;
    private ShapePath? _track, _normal, _warning, _fault, _fill, _indicator, _warningMarker, _faultMarker;
    private bool _refreshing, _refreshAgain, _refreshQueued;
    private int _lifetime;

    public IndustrialRadialGauge()
    {
        DefaultStyleKey = typeof(IndustrialRadialGauge);
        Loaded += (_, _) => { Attach(); Refresh(); };
        Unloaded += (_, _) => { _lifetime++; _refreshQueued = false; Detach(); ClearGeometry(); };
        IsEnabledChanged += (_, _) => Refresh();
        Refresh();
    }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>Inclusive high-side warning threshold; NaN disables the threshold.</summary>
    public double WarningThreshold { get => (double)GetValue(WarningThresholdProperty); set => SetValue(WarningThresholdProperty, value); }
    /// <summary>Inclusive high-side fault threshold; NaN disables the threshold.</summary>
    public double FaultThreshold { get => (double)GetValue(FaultThresholdProperty); set => SetValue(FaultThresholdProperty, value); }
    public IndustrialGaugeMode Mode { get => (IndustrialGaugeMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public double ScaleThickness { get => (double)GetValue(ScaleThicknessProperty); set => SetValue(ScaleThicknessProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>Bounded standard G/F/N/E formats with precision 0..17, or R. Defaults to G6.</summary>
    public string ValueFormat { get => (string)GetValue(ValueFormatProperty); set => SetValue(ValueFormatProperty, value); }
    public string ValueText => (string)GetValue(ValueTextProperty);
    public string RangeText => (string)GetValue(RangeTextProperty);
    public string StatusText => (string)GetValue(StatusTextProperty);
    public IndustrialStatus Status => (IndustrialStatus)GetValue(StatusProperty);
    public bool IsReadingAvailable => (bool)GetValue(IsReadingAvailableProperty);
    public bool IsOutOfRange => (bool)GetValue(IsOutOfRangeProperty);
    public string LegendText => (string)GetValue(LegendTextProperty);
    public double EffectiveScaleThickness => (double)GetValue(EffectiveScaleThicknessProperty);
    public double ReadoutWidth => (double)GetValue(ReadoutWidthProperty);
    public Visibility ReadoutVisibility => (Visibility)GetValue(ReadoutVisibilityProperty);
    public Visibility FooterReadoutVisibility => (Visibility)GetValue(FooterReadoutVisibilityProperty);

    protected override void OnApplyTemplate()
    {
        Detach(); ClearGeometry(); base.OnApplyTemplate();
        _plot = GetTemplateChild("PART_Plot") as Canvas;
        _track = GetTemplateChild("PART_Track") as ShapePath;
        _normal = GetTemplateChild("PART_NormalBand") as ShapePath;
        _warning = GetTemplateChild("PART_WarningBand") as ShapePath;
        _fault = GetTemplateChild("PART_FaultBand") as ShapePath;
        _fill = GetTemplateChild("PART_LevelFill") as ShapePath;
        _indicator = GetTemplateChild("PART_Indicator") as ShapePath;
        _warningMarker = GetTemplateChild("PART_WarningMarker") as ShapePath;
        _faultMarker = GetTemplateChild("PART_FaultMarker") as ShapePath;
        Attach(); Refresh();
    }
    private void Attach() { Detach(); if (IsLoaded && _plot is not null) _plot.SizeChanged += OnPlotSize; }
    private void Detach() { if (_plot is not null) _plot.SizeChanged -= OnPlotSize; }
    private void OnPlotSize(object sender, SizeChangedEventArgs args) => Refresh();
    private void ClearGeometry()
    { foreach (var path in new[] { _track, _normal, _warning, _fault, _fill, _indicator, _warningMarker, _faultMarker }) if (path is not null) path.Data = null; }
    private static void OnInputChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialRadialGauge)owner).Refresh();
    private GaugeReading Read()
    {
        var reading = GaugeScale.Read(Value, Minimum, Maximum, WarningThreshold, FaultThreshold);
        if (Mode is not (IndustrialGaugeMode.Radial or IndustrialGaugeMode.Level) || !ValidThickness)
            return new(GaugeCondition.InvalidAppearance, false, false, 0, 0, 0);
        return GaugeScale.ValidFormat(ValueFormat) ? reading : new(GaugeCondition.InvalidFormat, false, false, 0, 0, 0);
    }
    private string Describe(GaugeReading reading) => string.Format(CultureInfo.CurrentCulture, ControlsText.Get("GaugeReadout"),
        string.IsNullOrEmpty(Label) ? ControlsText.Get("GaugeName") : Label,
        double.IsFinite(Value) ? Value.ToString("R", CultureInfo.CurrentCulture) : ControlsText.Get("GaugeNoValue"), Unit,
        ControlsText.Get("Gauge" + reading.Condition), ScaleDescription(reading));
    private string ScaleDescription(GaugeReading reading) => reading.HasScale
        ? string.Format(CultureInfo.CurrentCulture, ControlsText.Get("GaugeRange"), Minimum.ToString("R", CultureInfo.CurrentCulture), Maximum.ToString("R", CultureInfo.CurrentCulture))
        : ControlsText.Get("GaugeScaleUnavailable");
    private bool ValidThickness => double.IsFinite(ScaleThickness) && ScaleThickness > 0 && ScaleThickness <= 4096;
    private void UpdateReadout()
    {
        double width = _plot?.ActualWidth ?? 0, height = _plot?.ActualHeight ?? 0;
        double extent = !ValidThickness ? 0 : Mode == IndustrialGaugeMode.Level ? Math.Max(0, width - 16)
            : Math.Max(0, (Math.Min(width, height) - 2 * ScaleThickness - 16) / Math.Sqrt(2));
        bool inside = extent >= 64;
        SetValue(EffectiveScaleThicknessProperty, ValidThickness ? ScaleThickness : 0d);
        SetValue(ReadoutWidthProperty, extent);
        SetValue(ReadoutVisibilityProperty, inside ? Visibility.Visible : Visibility.Collapsed);
        SetValue(FooterReadoutVisibilityProperty, inside ? Visibility.Collapsed : Visibility.Visible);
    }
    private void Refresh()
    {
        if (_refreshing) { _refreshAgain = true; return; }
        _refreshing = true;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                _refreshAgain = false;
                var reading = Read();
                UpdateReadout();
                var status = reading.Condition switch { GaugeCondition.Normal => IndustrialStatus.Ready, GaugeCondition.Warning => IndustrialStatus.Attention,
                    GaugeCondition.Fault or GaugeCondition.BelowRange or GaugeCondition.AboveRange => IndustrialStatus.Fault, _ => IndustrialStatus.Neutral };
                SetValue(ValueTextProperty, double.IsFinite(Value) ? Value.ToString(GaugeScale.ValidFormat(ValueFormat) ? ValueFormat : "G6", CultureInfo.CurrentCulture) : ControlsText.Get("GaugeNoValue"));
                SetValue(RangeTextProperty, ScaleDescription(reading));
                SetValue(StatusTextProperty, ControlsText.Get("Gauge" + reading.Condition));
                SetValue(StatusProperty, status); SetValue(IsReadingAvailableProperty, reading.HasReading);
                SetValue(IsOutOfRangeProperty, reading.Condition is GaugeCondition.BelowRange or GaugeCondition.AboveRange);
                string Threshold(double threshold) => double.IsNaN(threshold) ? ControlsText.Get("GaugeThresholdOff") : threshold.ToString("R", CultureInfo.CurrentCulture);
                SetValue(LegendTextProperty, string.Format(CultureInfo.CurrentCulture, ControlsText.Get("GaugeLegend"), Threshold(WarningThreshold), Threshold(FaultThreshold)));
                VisualStateManager.GoToState(this, Mode == IndustrialGaugeMode.Level ? "Level" : "Radial", false);
                VisualStateManager.GoToState(this, "Status" + status, false);
                VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
                if (!_refreshAgain) { Render(reading); break; }
            }
        }
        finally { _refreshing = false; }
        if (_refreshAgain)
        {
            if (!_refreshQueued)
            {
                int lifetime = _lifetime;
                _refreshQueued = DispatcherQueue.TryEnqueue(() => { if (lifetime != _lifetime) return; _refreshQueued = false; Refresh(); });
            }
        }
        else if (FrameworkElementAutomationPeer.FromElement(this) is GaugePeer peer) peer.Notify();
    }
    private static PathGeometry? ArcGeometry(GaugeArc? arc)
    {
        if (arc is not { } a) return null;
        var figure = new PathFigure { StartPoint = new(a.StartX, a.StartY), IsFilled = false };
        figure.Segments.Add(new ArcSegment { Point = new(a.EndX, a.EndY), Size = new(a.Radius, a.Radius), IsLargeArc = a.Large, SweepDirection = SweepDirection.Clockwise });
        var geometry = new PathGeometry(); geometry.Figures.Add(figure); return geometry;
    }
    private static PathGeometry Line(double x1, double y1, double x2, double y2)
    {
        var figure = new PathFigure { StartPoint = new(x1, y1), IsFilled = false };
        figure.Segments.Add(new LineSegment { Point = new(x2, y2) }); var geometry = new PathGeometry(); geometry.Figures.Add(figure); return geometry;
    }
    private void Render(GaugeReading reading)
    {
        ClearGeometry();
        if (!IsLoaded || _plot is null || !reading.HasScale) return;
        double width = _plot.ActualWidth, height = _plot.ActualHeight;
        if (Mode == IndustrialGaugeMode.Radial)
        {
            var track = GaugeScale.Arc(0, 1, width, height, ScaleThickness);
            if (_track is not null) _track.Data = ArcGeometry(track);
            if (_normal is not null) _normal.Data = ArcGeometry(GaugeScale.Arc(0, reading.NormalEnd, width, height, ScaleThickness));
            if (_warning is not null) _warning.Data = ArcGeometry(GaugeScale.Arc(reading.NormalEnd, reading.WarningEnd, width, height, ScaleThickness));
            if (_fault is not null) _fault.Data = ArcGeometry(GaugeScale.Arc(reading.WarningEnd, 1, width, height, ScaleThickness));
            void Marker(ShapePath? path, double threshold)
            {
                if (path is null || double.IsNaN(threshold) || track is not { } ring) return;
                double fraction = GaugeScale.Normalize(threshold, Minimum, Maximum);
                var inside = GaugeScale.Polar(fraction, Math.Max(0, ring.Radius - ScaleThickness / 2), width / 2, height / 2);
                var outside = GaugeScale.Polar(fraction, ring.Radius + ScaleThickness / 2, width / 2, height / 2);
                path.Data = Line(inside.X, inside.Y, outside.X, outside.Y);
            }
            Marker(_warningMarker, WarningThreshold); Marker(_faultMarker, FaultThreshold);
            if (reading.HasReading && track is { } arc && _indicator is not null)
            {
                var inside = GaugeScale.Polar(reading.Fraction, Math.Max(0, arc.Radius - ScaleThickness / 2 - 4), width / 2, height / 2);
                var outside = GaugeScale.Polar(reading.Fraction, arc.Radius + ScaleThickness / 2 + 2, width / 2, height / 2);
                _indicator.Data = Line(inside.X, inside.Y, outside.X, outside.Y);
            }
        }
        else if (GaugeScale.Tank(reading.Fraction, width, height, ScaleThickness) is { } tank)
        {
            if (_track is not null) _track.Data = new RectangleGeometry { Rect = new(tank.X, tank.Y, tank.Width, tank.Height) };
            void Band(ShapePath? path, double from, double to) { if (path is not null && to > from) path.Data = Line(tank.BandX, tank.Y + tank.Height * (1 - from), tank.BandX, tank.Y + tank.Height * (1 - to)); }
            Band(_normal, 0, reading.NormalEnd); Band(_warning, reading.NormalEnd, reading.WarningEnd); Band(_fault, reading.WarningEnd, 1);
            void Marker(ShapePath? path, double threshold)
            {
                if (path is null || double.IsNaN(threshold)) return;
                double y = tank.Y + tank.Height * (1 - GaugeScale.Normalize(threshold, Minimum, Maximum));
                path.Data = Line(tank.BandX - ScaleThickness / 2, y, tank.BandX + ScaleThickness / 2, y);
            }
            Marker(_warningMarker, WarningThreshold); Marker(_faultMarker, FaultThreshold);
            if (!reading.HasReading) return;
            if (_fill is not null && tank.FillHeight > 0) _fill.Data = new RectangleGeometry { Rect = new(tank.X + 1, tank.FillY + 1, Math.Max(0, tank.Width - 2), Math.Max(0, tank.FillHeight - 2)) };
            if (_indicator is not null) _indicator.Data = Line(tank.X - 4, tank.IndicatorY, tank.X + tank.Width + 4, tank.IndicatorY);
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new GaugePeer(this);
    private sealed class GaugePeer(IndustrialRadialGauge owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider, IValueProvider
    {
        private string _lastDescription = "", _lastStatus = "";
        private double _lastValue = double.NaN, _lastMinimum = double.NaN, _lastMaximum = double.NaN;
        private bool NumericAvailable => owner.Read() is { HasReading: true, Condition: not (GaugeCondition.BelowRange or GaugeCondition.AboveRange) };
        private bool _lastNumericAvailable;
        private void RequireNumeric() { if (!NumericAvailable) throw new InvalidOperationException("No in-range gauge reading is available."); }
        protected override string GetClassNameCore() => nameof(IndustrialRadialGauge);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
        protected override IList<AutomationPeer> GetChildrenCore() => [];
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.Describe(owner.Read()) : base.GetNameCore();
        protected override string GetHelpTextCore() => owner.Describe(owner.Read());
        protected override string GetItemStatusCore() => ControlsText.Get("Gauge" + owner.Read().Condition);
        protected override object GetPatternCore(PatternInterface pattern) => pattern == PatternInterface.Value || pattern == PatternInterface.RangeValue && NumericAvailable ? this
            : pattern == PatternInterface.RangeValue ? null! : base.GetPatternCore(pattern);
        public bool IsReadOnly => true;
        public double Minimum { get { RequireNumeric(); return owner.Minimum; } }
        public double Maximum { get { RequireNumeric(); return owner.Maximum; } }
        public double Value { get { RequireNumeric(); return owner.Value; } }
        string IValueProvider.Value => owner.Describe(owner.Read());
        public double SmallChange => double.NaN;
        public double LargeChange => double.NaN;
        public void SetValue(double value) => RejectEdit();
        public void SetValue(string value) => RejectEdit();
        private void RejectEdit() { if (!owner.IsEnabled) throw new ElementNotEnabledException(); throw new InvalidOperationException("Gauge readings are read-only."); }
        internal void Notify()
        {
            string description = owner.Describe(owner.Read()), status = GetItemStatusCore();
            bool available = NumericAvailable;
            if (_lastNumericAvailable != available) { _lastNumericAvailable = available; InvalidatePeer(); }
            if (_lastDescription != description)
            {
                if (string.IsNullOrEmpty(AutomationProperties.GetName(owner))) RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, _lastDescription, description);
                RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, _lastDescription, description); _lastDescription = description;
            }
            if (_lastStatus != status) { RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, _lastStatus, status); _lastStatus = status; }
            if (!NumericAvailable) { _lastValue = _lastMinimum = _lastMaximum = double.NaN; return; }
            if (!_lastValue.Equals(owner.Value)) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, _lastValue, owner.Value);
            if (!_lastMinimum.Equals(owner.Minimum)) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MinimumProperty, _lastMinimum, owner.Minimum);
            if (!_lastMaximum.Equals(owner.Maximum)) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, _lastMaximum, owner.Maximum);
            _lastValue = owner.Value; _lastMinimum = owner.Minimum; _lastMaximum = owner.Maximum;
        }
    }
}
