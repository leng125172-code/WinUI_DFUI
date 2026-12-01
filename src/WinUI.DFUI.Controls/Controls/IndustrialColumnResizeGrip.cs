using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
namespace WinUI.DFUI.Controls;

/// <summary>Native thumb with keyboard and RangeValue accessibility over a column's width.</summary>
public class IndustrialColumnResizeGrip : Thumb
{
    public static readonly DependencyProperty ColumnProperty = DependencyProperty.Register(nameof(Column), typeof(IndustrialTableColumn), typeof(IndustrialColumnResizeGrip), new PropertyMetadata(null, OnColumnChanged));
    private IndustrialTableColumn? _listening;
    private double _previousWidth;
    public IndustrialColumnResizeGrip()
    {
        DefaultStyleKey = typeof(IndustrialColumnResizeGrip);
        Loaded += (_, _) => Attach(); Unloaded += (_, _) => Detach();
        DragDelta += (_, args) => { if (CanResize && double.IsFinite(args.HorizontalChange)) Column!.Width = Math.Max(1, Column.Width + args.HorizontalChange); };
    }
    public IndustrialTableColumn? Column { get => (IndustrialTableColumn?)GetValue(ColumnProperty); set => SetValue(ColumnProperty, value); }
    private bool CanResize => IsLoaded && IsEnabled && Column is { CanResize: true };
    private static void OnColumnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialColumnResizeGrip)owner).Attach();
    private void Detach() { if (_listening is not null) _listening.PropertyChanged -= OnModelChanged; _listening = null; }
    private void Attach() { Detach(); if (IsLoaded && Column is { } column) { _listening = column; _previousWidth = column.Width; column.PropertyChanged += OnModelChanged; } }
    private void OnModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(IndustrialTableColumn.Width) && Column is { } column)
        {
            double previous = _previousWidth; _previousWidth = column.Width;
            FrameworkElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, previous, column.Width);
        }
    }
    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        base.OnKeyDown(args); if (!CanResize) return;
        double? value = args.Key switch { VirtualKey.Left => Math.Max(1, Column!.Width - 10), VirtualKey.Right => Column!.Width + 10, VirtualKey.Home => Column!.MinimumWidth, VirtualKey.End => Column!.MaximumWidth, _ => null };
        if (value is { } width) { Column!.Width = width; args.Handled = true; }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new GripPeer(this);
    private sealed class GripPeer(IndustrialColumnResizeGrip owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
    {
        protected override string GetClassNameCore() => nameof(IndustrialColumnResizeGrip);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Thumb;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("TableResize") + " " + owner.Column?.Header : base.GetNameCore();
        protected override object GetPatternCore(PatternInterface pattern) => pattern == PatternInterface.RangeValue ? this : base.GetPatternCore(pattern);
        public bool IsReadOnly => !owner.CanResize;
        public double LargeChange => 50;
        public double SmallChange => 10;
        public double Maximum => owner.Column?.MaximumWidth ?? 0;
        public double Minimum => owner.Column?.MinimumWidth ?? 0;
        public double Value => owner.Column?.Width ?? 0;
        public void SetValue(double value)
        {
            if (IsReadOnly) throw new InvalidOperationException("The column cannot be resized.");
            if (!double.IsFinite(value) || value < Minimum || value > Maximum) throw new ArgumentOutOfRangeException(nameof(value));
            owner.Column!.Width = value;
        }
    }
}
