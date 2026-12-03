using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Associates a numeric draft flyout with an existing native NumberBox.</summary>
public static class DfuiNumPad
{
    private static readonly ConditionalWeakTable<XamlRoot, Action> Sessions = new();
    /// <summary>Opens a single editing session. The returned flyout may be hidden; call ShowFor again to start another session.</summary>
    public static Flyout ShowFor(NumberBox target, bool allowDecimal = true, bool allowNegative = true)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.IsLoaded || !target.IsEnabled || target.XamlRoot is null) throw new InvalidOperationException("The numeric input must be loaded and enabled.");
        var root = target.XamlRoot;
        if (Sessions.TryGetValue(root, out Action? previous)) previous();
        double original = target.Value;
        var pad = new IndustrialNumPad { Minimum = target.Minimum, Maximum = target.Maximum, AllowDecimal = allowDecimal, AllowNegative = allowNegative, Value = original };
        AutomationProperties.SetAutomationId(pad, "DfuiNumPadEditor");
        var flyout = new Flyout { Content = pad };
        if (Application.Current.Resources.TryGetValue("DfFlyoutPresenter", out object? style) && style is Style presenterStyle) flyout.FlyoutPresenterStyle = presenterStyle;
        long valueToken = -1, minimumToken = -1, maximumToken = -1, enabledToken = -1;
        bool active = true;
        Action? closeSession = null;
        void Invalidate(DependencyObject sender, DependencyProperty property) { if (active) { Cleanup(); pad.IsEnabled = false; flyout.Hide(); } }
        void Unload(object sender, RoutedEventArgs args) { if (active) { Cleanup(); pad.IsEnabled = false; flyout.Hide(); } }
        void Cleanup()
        {
            if (!active) return;
            active = false;
            if (Sessions.TryGetValue(root, out Action? current) && ReferenceEquals(current, closeSession)) Sessions.Remove(root);
            target.Unloaded -= Unload;
            target.UnregisterPropertyChangedCallback(NumberBox.ValueProperty, valueToken);
            target.UnregisterPropertyChangedCallback(NumberBox.MinimumProperty, minimumToken);
            target.UnregisterPropertyChangedCallback(NumberBox.MaximumProperty, maximumToken);
            target.UnregisterPropertyChangedCallback(Control.IsEnabledProperty, enabledToken);
            pad.ValueCommitted -= Commit; pad.Cancelled -= Cancel; flyout.Closed -= Closed;
            pad.IsEnabled = false;
        }
        void Commit(object? sender, IndustrialNumberCommittedEventArgs args)
        {
            if (!active || !target.IsLoaded || !target.IsEnabled || !target.Value.Equals(original)
                || args.Value < target.Minimum || args.Value > target.Maximum) { flyout.Hide(); return; }
            Cleanup(); // Unsubscribe before updating a two-way binding, which can synchronously call back.
            try { target.Value = args.Value; } finally { flyout.Hide(); }
        }
        void Cancel(object? sender, EventArgs args) { Cleanup(); flyout.Hide(); }
        void Closed(object? sender, object args) => Cleanup();
        valueToken = target.RegisterPropertyChangedCallback(NumberBox.ValueProperty, Invalidate);
        minimumToken = target.RegisterPropertyChangedCallback(NumberBox.MinimumProperty, Invalidate);
        maximumToken = target.RegisterPropertyChangedCallback(NumberBox.MaximumProperty, Invalidate);
        enabledToken = target.RegisterPropertyChangedCallback(Control.IsEnabledProperty, Invalidate);
        target.Unloaded += Unload;
        pad.ValueCommitted += Commit; pad.Cancelled += Cancel; flyout.Closed += Closed;
        closeSession = () => { Cleanup(); flyout.Hide(); };
        Sessions.Add(root, closeSession);
        try { flyout.ShowAt(target); } catch { Cleanup(); throw; }
        return flyout;
    }
}
