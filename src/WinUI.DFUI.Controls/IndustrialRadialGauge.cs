// ============================================================================
// 文件名称 / File Name   : IndustrialRadialGauge.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 RadialGauge 的仪表量程与刻度。
//                          Coordinates gauge ranges and ticks for RadialGauge in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 RadialGauge。
//                          Map view data and interaction results to RadialGauge.
// 关键约束 / Constraints : 换算显示位置前核对量程边界，避免零跨度。
//                          Check the range before projecting a value onto a scale.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Controls 中组织 RadialGauge 的仪表量程与刻度。
/// <para>Read-only high-side threshold gauge. Raw readings are never coerced into the display range.</para>
/// </summary>
public class IndustrialRadialGauge : Control
{
    /// <summary>
    /// Value 的元数据默认值为 <c>double.NaN</c>，有效值变化时调用 OnInputChanged。
    /// <para>Value defaults to <c>double.NaN</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    /// <summary>
    /// Minimum 的元数据默认值为 <c>0d</c>，有效值变化时调用 OnInputChanged。
    /// <para>Minimum defaults to <c>0d</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(0d, OnInputChanged));
    /// <summary>
    /// Maximum 的元数据默认值为 <c>100d</c>，有效值变化时调用 OnInputChanged。
    /// <para>Maximum defaults to <c>100d</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(100d, OnInputChanged));
    /// <summary>
    /// WarningThreshold 的元数据默认值为 <c>double.NaN</c>，有效值变化时调用 OnInputChanged。
    /// <para>WarningThreshold defaults to <c>double.NaN</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty WarningThresholdProperty = DependencyProperty.Register(nameof(WarningThreshold), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    /// <summary>
    /// FaultThreshold 的元数据默认值为 <c>double.NaN</c>，有效值变化时调用 OnInputChanged。
    /// <para>FaultThreshold defaults to <c>double.NaN</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty FaultThresholdProperty = DependencyProperty.Register(nameof(FaultThreshold), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(double.NaN, OnInputChanged));
    /// <summary>
    /// Mode 的元数据默认值为 <c>IndustrialGaugeMode.Radial</c>，有效值变化时调用 OnInputChanged。
    /// <para>Mode defaults to <c>IndustrialGaugeMode.Radial</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(IndustrialGaugeMode), typeof(IndustrialRadialGauge), new PropertyMetadata(IndustrialGaugeMode.Radial, OnInputChanged));
    /// <summary>
    /// ScaleThickness 的元数据默认值为 <c>12d</c>，有效值变化时调用 OnInputChanged。
    /// <para>ScaleThickness defaults to <c>12d</c> in metadata. Effective changes invoke OnInputChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ScaleThicknessProperty = DependencyProperty.Register(nameof(ScaleThickness), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(12d, OnInputChanged));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 Label 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.Label. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("", OnInputChanged));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 Unit 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.Unit. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(nameof(Unit), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("", OnInputChanged));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 ValueFormat 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.ValueFormat. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ValueFormatProperty = DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata("G6", OnInputChanged));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 ValueText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.ValueText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 RangeText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.RangeText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty RangeTextProperty = DependencyProperty.Register(nameof(RangeText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    /// <summary>
    /// Status 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialStatus.Neutral</c>。
    /// <para>Status uses the metadata default <c>IndustrialStatus.Neutral</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(nameof(Status), typeof(IndustrialStatus), typeof(IndustrialRadialGauge), new PropertyMetadata(IndustrialStatus.Neutral));
    /// <summary>
    /// IsReadingAvailable 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsReadingAvailable uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsReadingAvailableProperty = DependencyProperty.Register(nameof(IsReadingAvailable), typeof(bool), typeof(IndustrialRadialGauge), new PropertyMetadata(false));
    /// <summary>
    /// IsOutOfRange 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsOutOfRange uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsOutOfRangeProperty = DependencyProperty.Register(nameof(IsOutOfRange), typeof(bool), typeof(IndustrialRadialGauge), new PropertyMetadata(false));
    /// <summary>
    /// 供 IndustrialRadialGauge 的绑定和样式定位 LegendText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialRadialGauge.LegendText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LegendTextProperty = DependencyProperty.Register(nameof(LegendText), typeof(string), typeof(IndustrialRadialGauge), new PropertyMetadata(""));
    /// <summary>
    /// EffectiveScaleThickness 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>12d</c>。
    /// <para>EffectiveScaleThickness uses the metadata default <c>12d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty EffectiveScaleThicknessProperty = DependencyProperty.Register(nameof(EffectiveScaleThickness), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(12d));
    /// <summary>
    /// ReadoutWidth 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0d</c>。
    /// <para>ReadoutWidth uses the metadata default <c>0d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ReadoutWidthProperty = DependencyProperty.Register(nameof(ReadoutWidth), typeof(double), typeof(IndustrialRadialGauge), new PropertyMetadata(0d));
    /// <summary>
    /// ReadoutVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Collapsed</c>。
    /// <para>ReadoutVisibility uses the metadata default <c>Visibility.Collapsed</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ReadoutVisibilityProperty = DependencyProperty.Register(nameof(ReadoutVisibility), typeof(Visibility), typeof(IndustrialRadialGauge), new PropertyMetadata(Visibility.Collapsed));
    /// <summary>
    /// FooterReadoutVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Visible</c>。
    /// <para>FooterReadoutVisibility uses the metadata default <c>Visibility.Visible</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterReadoutVisibilityProperty = DependencyProperty.Register(nameof(FooterReadoutVisibility), typeof(Visibility), typeof(IndustrialRadialGauge), new PropertyMetadata(Visibility.Visible));
    private Canvas? _plot;
    private ShapePath? _track, _normal, _warning, _fault, _fill, _indicator, _warningMarker, _faultMarker;
    private bool _refreshing, _refreshAgain, _refreshQueued;
    private int _lifetime;

    /// <summary>
    /// 建立 IndustrialRadialGauge 的初始状态，供仪表量程与刻度使用。
    /// <para>Prepares the initial IndustrialRadialGauge state for gauge ranges and ticks.</para>
    /// </summary>
    public IndustrialRadialGauge()
    {
        DefaultStyleKey = typeof(IndustrialRadialGauge);
        Loaded += (_, _) => { Attach(); Refresh(); };
        Unloaded += (_, _) => { _lifetime++; _refreshQueued = false; Detach(); ClearGeometry(); };
        IsEnabledChanged += (_, _) => Refresh();
        Refresh();
    }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 Value，本地赋值时注意依赖属性优先级。
    /// <para>Controls value on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>
    /// 允许区间的下界，需与上界一起核对。
    /// <para>Lower limit to evaluate alongside the maximum.</para>
    /// </summary>
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    /// <summary>
    /// 允许区间的上界，需与下界一起核对。
    /// <para>Upper limit to evaluate alongside the minimum.</para>
    /// </summary>
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 WarningThreshold，本地赋值时注意依赖属性优先级。
    /// <para>Inclusive high-side warning threshold; NaN disables the threshold.</para>
    /// </summary>
    public double WarningThreshold { get => (double)GetValue(WarningThresholdProperty); set => SetValue(WarningThresholdProperty, value); }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 FaultThreshold，本地赋值时注意依赖属性优先级。
    /// <para>Inclusive high-side fault threshold; NaN disables the threshold.</para>
    /// </summary>
    public double FaultThreshold { get => (double)GetValue(FaultThresholdProperty); set => SetValue(FaultThresholdProperty, value); }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 Mode，本地赋值时注意依赖属性优先级。
    /// <para>Controls mode on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialGaugeMode Mode { get => (IndustrialGaugeMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 ScaleThickness，本地赋值时注意依赖属性优先级。
    /// <para>Controls scale thickness on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public double ScaleThickness { get => (double)GetValue(ScaleThicknessProperty); set => SetValue(ScaleThicknessProperty, value); }
    /// <summary>
    /// 呈现 IndustrialRadialGauge 的 Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialRadialGauge label.</para>
    /// </summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>
    /// 与显示数值对应的计量单位，换算时应同步更新。
    /// <para>Measurement unit associated with the displayed value.</para>
    /// </summary>
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 ValueFormat，本地赋值时注意依赖属性优先级。
    /// <para>Bounded standard G/F/N/E formats with precision 0..17, or R. Defaults to G6.</para>
    /// </summary>
    public string ValueFormat { get => (string)GetValue(ValueFormatProperty); set => SetValue(ValueFormatProperty, value); }
    /// <summary>
    /// 呈现 IndustrialRadialGauge 的 Value Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialRadialGauge value text.</para>
    /// </summary>
    public string ValueText => (string)GetValue(ValueTextProperty);
    /// <summary>
    /// 呈现 IndustrialRadialGauge 的 Range Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialRadialGauge range text.</para>
    /// </summary>
    public string RangeText => (string)GetValue(RangeTextProperty);
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public IndustrialStatus Status => (IndustrialStatus)GetValue(StatusProperty);
    /// <summary>
    /// 控制 Is Reading Available 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is reading available behavior using the effective template value.</para>
    /// </summary>
    public bool IsReadingAvailable => (bool)GetValue(IsReadingAvailableProperty);
    /// <summary>
    /// 控制 Is Out Of Range 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is out of range behavior using the effective template value.</para>
    /// </summary>
    public bool IsOutOfRange => (bool)GetValue(IsOutOfRangeProperty);
    /// <summary>
    /// 呈现 IndustrialRadialGauge 的 Legend Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialRadialGauge legend text.</para>
    /// </summary>
    public string LegendText => (string)GetValue(LegendTextProperty);
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 EffectiveScaleThickness，本地赋值时注意依赖属性优先级。
    /// <para>Controls effective scale thickness on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public double EffectiveScaleThickness => (double)GetValue(EffectiveScaleThicknessProperty);
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 ReadoutWidth，本地赋值时注意依赖属性优先级。
    /// <para>Controls readout width on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public double ReadoutWidth => (double)GetValue(ReadoutWidthProperty);
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 ReadoutVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls readout visibility on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility ReadoutVisibility => (Visibility)GetValue(ReadoutVisibilityProperty);
    /// <summary>
    /// 由 IndustrialRadialGauge 的绑定或样式提供 FooterReadoutVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls footer readout visibility on IndustrialRadialGauge. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility FooterReadoutVisibility => (Visibility)GetValue(FooterReadoutVisibilityProperty);

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new GaugePeer(this);
    private sealed class GaugePeer(IndustrialRadialGauge owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider, IValueProvider
    {
        private string _lastDescription = "", _lastStatus = "";
        private double _lastValue = double.NaN, _lastMinimum = double.NaN, _lastMaximum = double.NaN;
        private bool NumericAvailable => owner.Read() is { HasReading: true, Condition: not (GaugeCondition.BelowRange or GaugeCondition.AboveRange) };
        private bool _lastNumericAvailable;
        private void RequireNumeric() { if (!NumericAvailable) throw new InvalidOperationException("No in-range gauge reading is available."); }
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialRadialGauge);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
        /// <inheritdoc />
        /// <remarks>
        /// 为 GaugePeer 约定 Get Children Core 的调用边界，依据仪表量程与刻度的当前状态处理。
        /// <para>Defines the get children core operation for gauge ranges and ticks within GaugePeer.</para>
        /// </remarks>
        protected override IList<AutomationPeer> GetChildrenCore() => [];
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.Describe(owner.Read()) : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
        protected override string GetHelpTextCore() => owner.Describe(owner.Read());
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => ControlsText.Get("Gauge" + owner.Read().Condition);
        /// <inheritdoc />
        /// <remarks>
        /// 为 GaugePeer 约定 Get Pattern Core 的调用边界，依据仪表量程与刻度的当前状态处理。
        /// <para>Defines the get pattern core operation for gauge ranges and ticks within GaugePeer.</para>
        /// </remarks>
        protected override object GetPatternCore(PatternInterface pattern) => pattern == PatternInterface.Value || pattern == PatternInterface.RangeValue && NumericAvailable ? this
            : pattern == PatternInterface.RangeValue ? null! : base.GetPatternCore(pattern);
        /// <summary>
        /// 供 GaugePeer 在处理 Is Read Only 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is read only in GaugePeer. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsReadOnly => true;
        /// <summary>
        /// 允许区间的下界，需与上界一起核对。
        /// <para>Lower limit to evaluate alongside the maximum.</para>
        /// </summary>
        public double Minimum { get { RequireNumeric(); return owner.Minimum; } }
        /// <summary>
        /// 允许区间的上界，需与下界一起核对。
        /// <para>Upper limit to evaluate alongside the minimum.</para>
        /// </summary>
        public double Maximum { get { RequireNumeric(); return owner.Maximum; } }
        /// <summary>
        /// 供 GaugePeer 处理仪表量程与刻度时使用的 Value，按 double 契约传递。
        /// <para>Carries value as double for gauge ranges and ticks in GaugePeer.</para>
        /// </summary>
        public double Value { get { RequireNumeric(); return owner.Value; } }
        string IValueProvider.Value => owner.Describe(owner.Read());
        /// <summary>
        /// 由当前实例的 <c>double.NaN</c> 计算，读取时以 GaugePeer 的状态为准。
        /// <para>Derived from <c>double.NaN</c> in the current GaugePeer context.</para>
        /// </summary>
        public double SmallChange => double.NaN;
        /// <summary>
        /// 由当前实例的 <c>double.NaN</c> 计算，读取时以 GaugePeer 的状态为准。
        /// <para>Derived from <c>double.NaN</c> in the current GaugePeer context.</para>
        /// </summary>
        public double LargeChange => double.NaN;
        /// <summary>
        /// GaugePeer 处理 Set Value 时使用 RejectEdit，结果受本次调用上下文约束。
        /// <para>Uses RejectEdit in the GaugePeer path for set value.</para>
        /// </summary>
        /// <param name="value">传给 SetValue 的 double 输入。 / double input to SetValue.</param>
        public void SetValue(double value) => RejectEdit();
        /// <summary>
        /// GaugePeer 处理 Set Value 时使用 RejectEdit，结果受本次调用上下文约束。
        /// <para>Uses RejectEdit in the GaugePeer path for set value.</para>
        /// </summary>
        /// <param name="value">传给 SetValue 的 string 输入。 / string input to SetValue.</param>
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
