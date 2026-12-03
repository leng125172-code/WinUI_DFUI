using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

public sealed class IndustrialNumberCommittedEventArgs : EventArgs
{
    internal IndustrialNumberCommittedEventArgs(double value) => Value = value;
    public double Value { get; }
}

/// <summary>Touch-sized numeric draft editor. Value changes only on explicit valid confirmation.</summary>
public class IndustrialNumPad : Control
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.NaN, OnValueChanged));
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.NegativeInfinity, OnPolicyChanged));
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.PositiveInfinity, OnPolicyChanged));
    public static readonly DependencyProperty AllowDecimalProperty = DependencyProperty.Register(nameof(AllowDecimal), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(true, OnPolicyChanged));
    public static readonly DependencyProperty AllowNegativeProperty = DependencyProperty.Register(nameof(AllowNegative), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(true, OnPolicyChanged));
    public static readonly DependencyProperty CultureNameProperty = DependencyProperty.Register(nameof(CultureName), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata("", OnCultureChanged));
    public static readonly DependencyProperty DisplayTextProperty = DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata(""));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata(""));
    public static readonly DependencyProperty CanConfirmProperty = DependencyProperty.Register(nameof(CanConfirm), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(false));
    private readonly NumPadDraft _draft = new();
    private readonly List<Button> _keys = [];
    private int _revision, _acceptedRevision = -1;
    private bool _settingValue, _confirming, _refreshing, _refreshAgain, _invalidCulture;

    public IndustrialNumPad()
    {
        DefaultStyleKey = typeof(IndustrialNumPad);
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Reset();
        IsEnabledChanged += (_, _) => Refresh();
        Reset();
    }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public bool AllowDecimal { get => (bool)GetValue(AllowDecimalProperty); set => SetValue(AllowDecimalProperty, value); }
    public bool AllowNegative { get => (bool)GetValue(AllowNegativeProperty); set => SetValue(AllowNegativeProperty, value); }
    /// <summary>Empty captures CurrentCulture on reset. Invalid names disable confirmation.</summary>
    public string CultureName { get => (string)GetValue(CultureNameProperty); set => SetValue(CultureNameProperty, value); }
    public string DisplayText => (string)GetValue(DisplayTextProperty);
    public string StatusText => (string)GetValue(StatusTextProperty);
    public bool CanConfirm => (bool)GetValue(CanConfirmProperty);
    public event EventHandler<IndustrialNumberCommittedEventArgs>? ValueCommitted;
    public event EventHandler? Cancelled;

    public void Reset()
    {
        CultureInfo culture;
        try { culture = string.IsNullOrEmpty(CultureName) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(CultureName); _invalidCulture = false; }
        catch (CultureNotFoundException) { culture = CultureInfo.InvariantCulture; _invalidCulture = true; }
        _draft.Reset(Value, culture); _revision++; Refresh();
    }
    public void Cancel() { Reset(); Cancelled?.Invoke(this, EventArgs.Empty); }
    public bool TryConfirm()
    {
        if (_confirming || !IsLoaded || !IsEnabled || _invalidCulture || _acceptedRevision == _revision
            || _draft.Validate(AllowDecimal, AllowNegative, Minimum, Maximum, out double value) != NumPadError.None) return false;
        _confirming = true;
        try
        {
            int revision = _revision; double original = Value;
            Refresh();
            if (revision != _revision || !IsLoaded || !IsEnabled || !Value.Equals(original)
                || _draft.Validate(AllowDecimal, AllowNegative, Minimum, Maximum, out double checkedValue) != NumPadError.None || !checkedValue.Equals(value)) return false;
            // This write is the commit point. Observers may change policy after it, but cannot undo
            // its notification or turn an already-published value into a reported rejection.
            _acceptedRevision = revision;
            _settingValue = true;
            try { Value = value; } finally { _settingValue = false; }
            if (!Value.Equals(value)) Reset();
            ValueCommitted?.Invoke(this, new(value));
            return true;
        }
        finally { _confirming = false; Refresh(); }
    }
    protected override void OnApplyTemplate()
    {
        foreach (var key in _keys) key.Click -= OnKeyClick;
        _keys.Clear(); base.OnApplyTemplate();
        string[] names = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "Decimal", "Sign", "Backspace", "Clear", "Confirm", "Cancel"];
        foreach (string name in names)
            if (GetTemplateChild("PART_" + name) is Button key) { key.Tag = name; key.Click += OnKeyClick; _keys.Add(key); }
        Refresh();
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new NumPadPeer(this);
    private sealed class NumPadPeer(IndustrialNumPad owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialNumPad);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(base.GetNameCore()) ? ControlsText.Get("NumPadName") : base.GetNameCore();
    }
    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        if (args.Key >= VirtualKey.Number0 && args.Key <= VirtualKey.Number9) { Edit(((int)args.Key - (int)VirtualKey.Number0).ToString(CultureInfo.InvariantCulture)); args.Handled = true; }
        else if (args.Key >= VirtualKey.NumberPad0 && args.Key <= VirtualKey.NumberPad9) { Edit(((int)args.Key - (int)VirtualKey.NumberPad0).ToString(CultureInfo.InvariantCulture)); args.Handled = true; }
        else if (args.Key == VirtualKey.Decimal) { Edit("Decimal"); args.Handled = true; }
        else if (args.Key is VirtualKey.Subtract or VirtualKey.Add) { Edit("Sign"); args.Handled = true; }
        else if (args.Key == VirtualKey.Back) { Edit("Backspace"); args.Handled = true; }
        else if (args.Key == VirtualKey.Delete) { Edit("Clear"); args.Handled = true; }
        else if (args.Key == VirtualKey.Escape) { Cancel(); args.Handled = true; }
        base.OnKeyDown(args);
    }
    private void OnKeyClick(object sender, RoutedEventArgs args) { if (sender is Button { Tag: string token }) Edit(token); }
    private void Edit(string token)
    {
        if (!IsLoaded || !IsEnabled) return;
        if (token == "Confirm") { TryConfirm(); return; }
        if (token == "Cancel") { Cancel(); return; }
        if (token == "Backspace") _draft.Backspace();
        else if (token == "Clear") _draft.Clear();
        else if (!_draft.Input(token == "Decimal" ? "." : token == "Sign" ? "-" : token, AllowDecimal, AllowNegative)) return;
        _revision++; Refresh();
    }
    private static void OnValueChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    { var pad = (IndustrialNumPad)owner; if (!pad._settingValue) pad.Reset(); }
    private static void OnCultureChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialNumPad)owner).Reset();
    private static void OnPolicyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    { var pad = (IndustrialNumPad)owner; pad._revision++; pad.Refresh(); }
    private void Refresh()
    {
        if (_refreshing) { _refreshAgain = true; return; }
        _refreshing = true;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                _refreshAgain = false;
                NumPadError error = _invalidCulture ? NumPadError.Policy : _draft.Validate(AllowDecimal, AllowNegative, Minimum, Maximum, out _);
                bool ready = !_confirming && IsLoaded && IsEnabled && error == NumPadError.None && _acceptedRevision != _revision;
                SetValue(DisplayTextProperty, _draft.Display);
                SetValue(CanConfirmProperty, ready);
                SetValue(StatusTextProperty, error == NumPadError.Range ? string.Format(_draft.Culture, ControlsText.Get("NumPadRange"), Minimum, Maximum)
                    : ControlsText.Get("NumPad" + (error == NumPadError.None ? _acceptedRevision == _revision ? "Committed" : "Ready" : error.ToString())));
                foreach (var key in _keys)
                {
                    string name = (string)key.Tag;
                    key.Content = name == "Decimal" ? _draft.Culture.NumberFormat.NumberDecimalSeparator : name == "Sign" ? "+ / " + _draft.Culture.NumberFormat.NegativeSign
                        : name.Length == 1 ? name : ControlsText.Get("NumPad" + name);
                    key.IsEnabled = IsEnabled && (name == "Confirm" ? ready : name == "Decimal" ? AllowDecimal : name != "Sign" || AllowNegative);
                }
                VisualStateManager.GoToState(this, !IsEnabled ? "Disabled" : error is NumPadError.None or NumPadError.Incomplete ? "Normal" : "Invalid", false);
                if (!_refreshAgain) break;
            }
        }
        finally { _refreshing = false; }
    }
}
