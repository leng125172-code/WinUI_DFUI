// ============================================================================
// 文件名称 / File Name   : App.GaugeChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 GaugeChecks.cs / Renamed from GaugeChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查仪表读数的呈现。
//                          Checks gauge readings in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对仪表量程与刻度。
//                          Checks gauge ranges and ticks using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;
using ShapePath = Microsoft.UI.Xaml.Shapes.Path;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 Gauge 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Gauge.</para>
/// </summary>
public partial class App
{
    private void LaunchGauge(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Spacing = 12 };
        var title = new TextBlock { Text = "Gauge checks running" }; root.Children.Add(title);
        var scroll = new ScrollViewer { Content = root, Padding = new Thickness(20), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }; AutomationProperties.SetAutomationId(scroll, "GaugeNativeScroll");
        var window = new Window { Title = "DFUI Gauge Package Smoke", Content = scroll }; PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyGauge(root, token); title.Text = "GAUGE PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "GAUGE FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyGauge(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); void Mark(string name) { checks.Add(name); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "gauge-progress.json"), checks.ToArray()); }
        var model = new GaugeSmokeModel();
        var gauge = new IndustrialRadialGauge { Label = "Pressure", Unit = "MPa", Minimum = 0, Maximum = 100, WarningThreshold = 60, FaultThreshold = 80, ValueFormat = "F1", DataContext = model, MaxWidth = 360 };
        gauge.SetBinding(IndustrialRadialGauge.ValueProperty, new Binding { Path = new PropertyPath(nameof(GaugeSmokeModel.Value)), Mode = BindingMode.OneWay }); root.Children.Add(gauge);
        async Task Source(double value) { model.Value = value; await WaitForCondition(() => gauge.Value.Equals(value), token); }
        ShapePath Shape(string name) => Part<ShapePath>(gauge, "PART_" + name)!;
        Canvas Plot() => Part<Canvas>(gauge, "PART_Plot")!;
        await WaitForCondition(() => gauge.IsLoaded && Shape("Track")?.Data is PathGeometry && gauge.Value == 35, token);
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(gauge); var numeric = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue); var text = (IValueProvider)peer.GetPattern(PatternInterface.Value);
        Require(peer.GetAutomationControlType() == AutomationControlType.ProgressBar && numeric.IsReadOnly && text.IsReadOnly && numeric.Value == 35 && numeric.Minimum == 0 && numeric.Maximum == 100 && double.IsNaN(numeric.LargeChange) && double.IsNaN(numeric.SmallChange), "Gauge read-only numeric contract invalid");
        Require(peer.GetName().Contains("Pressure") && text.Value.Contains("35") && text.Value.Contains("MPa") && text.Value.Contains("Normal") && peer.GetChildren().Count == 0, "Gauge accessible description or childless peer missing");
        bool rejected = false; try { numeric.SetValue(70); } catch (InvalidOperationException) { rejected = true; } Require(rejected && gauge.Value == 35 && model.Value == 35, "Accessible numeric setter edited a reading");
        Mark("native gauge exposes a childless read-only numeric and textual peer with label value unit and status");
        await Source(65); Require(gauge.Status == IndustrialStatus.Attention && gauge.ValueText == 65d.ToString("F1", CultureInfo.CurrentCulture), "Warning threshold or binding did not update"); await Source(80); Require(gauge.Status == IndustrialStatus.Fault, "Fault boundary was not inclusive");
        await Source(35); gauge.IsEnabled = false; await WaitForCondition(() => !gauge.IsEnabled, token);
        rejected = false; try { numeric.SetValue(90); } catch (ElementNotEnabledException) { rejected = true; } Require(rejected && numeric.Value == 35, "Disabled gauge editing was not rejected or reading disappeared"); gauge.IsEnabled = true;
        Require(gauge.GetBindingExpression(IndustrialRadialGauge.ValueProperty) is not null, "Gauge coercion replaced source binding"); Mark("live source readings update thresholds while disabled and enabled gauges remain read-only");
        var arc = (ArcSegment)((PathGeometry)Shape("Track").Data).Figures[0].Segments[0]; Require(arc.IsLargeArc && arc.SweepDirection == SweepDirection.Clockwise, "Default 270-degree track is not a clockwise large arc");
        Require(((PathGeometry)Shape("NormalBand").Data).Figures.Count == 1 && Shape("WarningBand").Data is PathGeometry && Shape("FaultBand").Data is PathGeometry, "Threshold scale bands missing");
        Require(Shape("WarningMarker").Data is PathGeometry && Shape("FaultMarker").Data is PathGeometry, "Threshold boundaries depend only on severity colors");
        gauge.WarningThreshold = gauge.FaultThreshold = double.NaN; Require(Shape("WarningBand").Data is null && Shape("FaultBand").Data is null && Shape("WarningMarker").Data is null && Shape("FaultMarker").Data is null && ((ArcSegment)((PathGeometry)Shape("NormalBand").Data).Figures[0].Segments[0]).IsLargeArc, "Disabled bands left stray arc caps"); gauge.WarningThreshold = 60; gauge.FaultThreshold = 80;
        Mark("measured radial paths use a 270-degree arc and omit disabled zero-width bands");
        await Source(125); Require(gauge.Value == 125 && model.Value == 125 && gauge.IsOutOfRange && gauge.StatusText.Contains("Above") && Shape("Indicator").Data is PathGeometry, "Above-range raw reading was clamped or hidden");
        Require(peer.GetPattern(PatternInterface.RangeValue) is null && text.Value.Contains("125") && text.Value.Contains("Above"), "Out-of-range gauge invented a normal numeric measurement");
        rejected = false; try { _ = numeric.Value; } catch (InvalidOperationException) { rejected = true; } Require(rejected, "Retained numeric provider leaked a stale plausible value");
        await Source(-5); Require(gauge.Value == -5 && gauge.StatusText.Contains("Below") && gauge.IsOutOfRange, "Below-range raw reading lost its condition");
        await Source(double.NaN); Require(!gauge.IsReadingAvailable && Shape("Indicator").Data is null && text.Value.Contains("No reading") && peer.GetPattern(PatternInterface.RangeValue) is null && Shape("Track").Data is not null, "Missing reading retained an old indicator or lost its scale");
        await Source(35); Require(!gauge.IsOutOfRange && numeric.Value == 35, "Numeric provider failed to recover"); Mark("over-range under-range and missing readings retain honest text and invalidate stale numeric providers");
        gauge.Maximum = 0; Require(!gauge.IsReadingAvailable && Shape("Track").Data is null && gauge.StatusText.Contains("Invalid range"), "Invalid range retained stale geometry"); gauge.Maximum = 100;
        gauge.WarningThreshold = 90; Require(!gauge.IsReadingAvailable && gauge.StatusText.Contains("Invalid thresholds"), "Reversed thresholds were silently sorted"); gauge.WarningThreshold = 60;
        gauge.ValueFormat = "G999999999"; Require(!gauge.IsReadingAvailable && Shape("Indicator").Data is null && gauge.StatusText.Contains("Invalid number format"), "Unbounded format was accepted"); gauge.ValueFormat = "F1";
        foreach (double thickness in new[] { -1d, 0d, double.NaN, double.PositiveInfinity, 5000d }) { gauge.ScaleThickness = thickness; Require(!gauge.IsReadingAvailable && gauge.EffectiveScaleThickness == 0 && Shape("NormalBand").StrokeThickness == 0 && Shape("Track").Data is null, "Invalid thickness reached a native stroke or retained geometry"); } gauge.ScaleThickness = 12;
        Require(numeric.Value == 35, "Invalid policy did not recover"); Mark("invalid ranges thresholds formats and native stroke sizes fail closed and recover");
        var probe = new IndustrialRadialGauge { Value = 0, ValueFormat = "F1", MaxWidth = 360 }; root.Children.Add(probe);
        await WaitForCondition(() => probe.IsLoaded, token);
        int callbackChanges = 0;
        long callback = probe.RegisterPropertyChangedCallback(IndustrialRadialGauge.ValueTextProperty, (_, _) => { if (callbackChanges++ < 2) probe.Value += 10; });
        probe.Value = 10;
        await WaitForCondition(() => probe.Value == 30 && probe.ValueText == 30d.ToString("F1", CultureInfo.CurrentCulture) && Part<ShapePath>(probe, "PART_Indicator")?.Data is not null, token,
            () => $"Reentrant value={probe.Value}, text={probe.ValueText}, callbacks={callbackChanges}");
        probe.UnregisterPropertyChangedCallback(IndustrialRadialGauge.ValueTextProperty, callback);
        var probeText = (IValueProvider)FrameworkElementAutomationPeer.CreatePeerForElement(probe).GetPattern(PatternInterface.Value);
        Require(probeText.Value.Contains("30") && gauge.Value == 35 && model.Value == 35, "Coalesced presentation disagrees with current reading or modified another source");
        root.Children.Remove(probe); await WaitForCondition(() => !probe.IsLoaded, token);
        Mark("multiple synchronous property callbacks converge on current readout and geometry independently of source binding");
        await Source(1000000.5); gauge.Minimum = 1000000; gauge.Maximum = 1000001; gauge.WarningThreshold = 1000000.25; gauge.FaultThreshold = 1000000.75;
        Require(gauge.RangeText.Contains("1000000") && gauge.RangeText.Contains("1000001") && gauge.LegendText.Contains("1000000.25") && gauge.LegendText.Contains("1000000.75"), "Scale labels collapsed distinct bounds or thresholds");
        await Source(35); gauge.Minimum = 0; gauge.Maximum = 100; gauge.WarningThreshold = 60; gauge.FaultThreshold = 80; Mark("range and threshold metadata preserve distinct round-trip values independently of readout formatting");
        gauge.Mode = IndustrialGaugeMode.Level;
        await WaitForCondition(() => Shape("Track").Data is RectangleGeometry && Shape("LevelFill").Data is RectangleGeometry, token);
        var tank = ((RectangleGeometry)Shape("Track").Data).Rect;
        await Source(0); Require(Shape("LevelFill").Data is null, "Empty liquid value still has fill"); var emptyY = ((PathGeometry)Shape("Indicator").Data).Figures[0].StartPoint.Y;
        await Source(100); var full = ((RectangleGeometry)Shape("LevelFill").Data).Rect; var fullY = ((PathGeometry)Shape("Indicator").Data).Figures[0].StartPoint.Y;
        Require(Math.Abs(emptyY - tank.Bottom) < .01 && Math.Abs(fullY - tank.Top) < .01 && Math.Abs(full.Bottom - tank.Bottom + 1) < .01 && Math.Abs(full.Height - tank.Height + 2) < .01, "Liquid geometry does not rise from tank bottom");
        await Source(65); Require(gauge.Status == IndustrialStatus.Attention && BrushColor(Shape("LevelFill").Fill, "level") == BrushColor(DfuiThemeResources.GetBrush(gauge, "DfAttention"), "warning"), "Liquid fill did not use current semantic state");
        await Source(double.NaN); Require(Shape("LevelFill").Data is null && Shape("Indicator").Data is null, "Missing liquid value retained fill"); await Source(35); gauge.Mode = IndustrialGaugeMode.Radial;
        Mark("liquid mode grows from bottom uses semantic state and clears missing fills on the same control");
        root.Width = 180; gauge.ScaleThickness = 40; await Task.Delay(100, token);
        Require(gauge.ReadoutVisibility == Visibility.Collapsed && gauge.FooterReadoutVisibility == Visibility.Visible && gauge.ReadoutWidth < 64, "Compact thick ring painted readout across the bands");
        root.Width = 320; gauge.ScaleThickness = 12; await WaitForCondition(() => gauge.ReadoutVisibility == Visibility.Visible && gauge.FooterReadoutVisibility == Visibility.Collapsed, token); root.Width = double.NaN;
        AutomationProperties.SetName(gauge, "Custom pressure"); Require(peer.GetName() == "Custom pressure" && peer.GetHelpText().Contains("MPa"), "Explicit accessible name lost detailed help"); AutomationProperties.SetName(gauge, "");
        Mark("narrow thick rings move readout outside the scale and explicit accessible names retain detailed help");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode); await WaitForCondition(() => gauge.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(gauge.Background, "gauge") == BrushColor(DfuiThemeResources.GetBrush(gauge, "DfSurface"), "surface") && BrushColor(Shape("WarningBand").Stroke, "band") == BrushColor(DfuiThemeResources.GetBrush(gauge, "DfAttention"), "warning"), "Mounted gauge theme did not update");
        }
        Mark("mounted light and dark themes update native band and card resources without a value change");
        var original = gauge.Template; var oldPlot = Plot(); var oldIndicator = Shape("Indicator"); var decoration = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 2, Height = 2 }; oldPlot.Children.Add(decoration);
        gauge.Template = (ControlTemplate)XamlReader.Load("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialRadialGauge"><TextBlock Text="Optional parts absent"/></ControlTemplate>
        """); gauge.ApplyTemplate(); Require(oldIndicator.Data is null && oldPlot.Children.Contains(decoration), "Template replacement retained old geometry or removed app decoration"); oldPlot.Width = 111; await Source(40); Require(oldIndicator.Data is null, "Detached plot still rendered");
        gauge.Template = original; gauge.ApplyTemplate(); await WaitForCondition(() => Shape("Track").Data is PathGeometry && Shape("Indicator").Data is not null, token);
        var detached = Shape("Indicator"); root.Children.Remove(gauge); await WaitForCondition(() => !gauge.IsLoaded && detached.Data is null, token); model.Value = 45; Require(detached.Data is null, "Unloaded gauge kept rendering"); root.Children.Add(gauge); await WaitForCondition(() => gauge.IsLoaded && Shape("Indicator").Data is not null && gauge.Value == 45, token);
        Mark("template replacement and unload detach size listeners clear owned geometry and preserve bindings");
        root.Children.Clear();
        var radial = new IndustrialRadialGauge { Label = "Pressure", Unit = "MPa", Maximum = 10, WarningThreshold = 6, FaultThreshold = 8, Value = 3.5, ValueFormat = "F1", MaxWidth = 360 };
        var level = new IndustrialRadialGauge { Label = "Level", Unit = "%", Mode = IndustrialGaugeMode.Level, Maximum = 100, WarningThreshold = 60, FaultThreshold = 80, Value = 35, ValueFormat = "F0", MaxWidth = 360 };
        AutomationProperties.SetAutomationId(radial, "GaugeNativeRadial"); AutomationProperties.SetAutomationId(level, "GaugeNativeLevel");
        var input = new NumberBox { Minimum = -100, Maximum = 100, Value = 3.5, Style = (Style)Resources["DfNumberBox"] }; AutomationProperties.SetAutomationId(input, "GaugeNativeInput");
        input.ValueChanged += (_, _) => { radial.Value = input.Value; level.Value = input.Value * 10; };
        root.Children.Add(input);
        var instruments = new Grid { ColumnSpacing = 16 };
        instruments.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); instruments.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        instruments.Children.Add(radial); instruments.Children.Add(level); Grid.SetColumn(level, 1); root.Children.Add(instruments);
        var actions = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (int i = 0; i < 3; i++) actions.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        actions.RowDefinitions.Add(new() { Height = GridLength.Auto }); actions.RowDefinitions.Add(new() { Height = GridLength.Auto });
        int sampleIndex = 0;
        foreach (var sample in new[] { ("Normal", 3.5), ("Warning", 6.5), ("Fault", 9d), ("Above", 12d), ("Missing", double.NaN) })
        { var button = new Button { Content = sample.Item1 }; AutomationProperties.SetAutomationId(button, "GaugeNative" + sample.Item1); button.Click += (_, _) => input.Value = sample.Item2; Grid.SetColumn(button, sampleIndex % 3); Grid.SetRow(button, sampleIndex / 3); actions.Children.Add(button); sampleIndex++; }
        root.Children.Add(actions);
        await WaitForCondition(() => radial.IsLoaded && level.IsLoaded, token);
        await CaptureIndustrialPresentation(radial, "radial gauge");
        await CaptureIndustrialPresentation(level, "liquid level");
        return checks.ToArray();
    }
    private sealed class GaugeSmokeModel : INotifyPropertyChanged
    {
        private double _value = 35;
        /// <summary>
        /// 由当前实例的 <c>_value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }</c> 计算，读取时以 GaugeSmokeModel 的状态为准。
        /// <para>Derived from <c>_value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }</c> in the current GaugeSmokeModel context.</para>
        /// </summary>
        public double Value { get => _value; set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); } }
        /// <summary>
        /// 在 GaugeSmokeModel 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies GaugeSmokeModel subscribers of Property Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
#endif
