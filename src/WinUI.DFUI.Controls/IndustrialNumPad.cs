// ============================================================================
// 文件名称 / File Name   : IndustrialNumPad.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NumPad 的数字键盘。
//                          Coordinates numeric entry for NumPad in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NumPad。
//                          Map view data and interaction results to NumPad.
// 关键约束 / Constraints : 输入确认前不写回原值。
//                          Commit only on confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NumPad 的数字键盘。
/// <para>Touch-sized numeric draft editor. Value changes only on explicit valid confirmation.</para>
/// </summary>
public class IndustrialNumPad : Control
{
    /// <summary>
    /// Value 的元数据默认值为 <c>double.NaN</c>，有效值变化时调用 OnValueChanged。
    /// <para>Value defaults to <c>double.NaN</c> in metadata. Effective changes invoke OnValueChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.NaN, OnValueChanged));
    /// <summary>
    /// Minimum 的元数据默认值为 <c>double.NegativeInfinity</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>Minimum defaults to <c>double.NegativeInfinity</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.NegativeInfinity, OnPolicyChanged));
    /// <summary>
    /// Maximum 的元数据默认值为 <c>double.PositiveInfinity</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>Maximum defaults to <c>double.PositiveInfinity</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(IndustrialNumPad), new PropertyMetadata(double.PositiveInfinity, OnPolicyChanged));
    /// <summary>
    /// AllowDecimal 的元数据默认值为 <c>true</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>AllowDecimal defaults to <c>true</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty AllowDecimalProperty = DependencyProperty.Register(nameof(AllowDecimal), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(true, OnPolicyChanged));
    /// <summary>
    /// AllowNegative 的元数据默认值为 <c>true</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>AllowNegative defaults to <c>true</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty AllowNegativeProperty = DependencyProperty.Register(nameof(AllowNegative), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(true, OnPolicyChanged));
    /// <summary>
    /// 供 IndustrialNumPad 的绑定和样式定位 CultureName 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNumPad.CultureName. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CultureNameProperty = DependencyProperty.Register(nameof(CultureName), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata("", OnCultureChanged));
    /// <summary>
    /// 供 IndustrialNumPad 的绑定和样式定位 DisplayText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNumPad.DisplayText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DisplayTextProperty = DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialNumPad 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNumPad.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialNumPad), new PropertyMetadata(""));
    /// <summary>
    /// CanConfirm 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanConfirm uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanConfirmProperty = DependencyProperty.Register(nameof(CanConfirm), typeof(bool), typeof(IndustrialNumPad), new PropertyMetadata(false));
    private readonly NumPadDraft _draft = new();
    private readonly List<Button> _keys = [];
    private int _revision, _acceptedRevision = -1;
    private bool _settingValue, _confirming, _refreshing, _refreshAgain, _invalidCulture;

    /// <summary>
    /// 建立 IndustrialNumPad 的初始状态，供数字键盘使用。
    /// <para>Prepares the initial IndustrialNumPad state for numeric entry.</para>
    /// </summary>
    public IndustrialNumPad()
    {
        DefaultStyleKey = typeof(IndustrialNumPad);
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Reset();
        IsEnabledChanged += (_, _) => Refresh();
        Reset();
    }
    /// <summary>
    /// 由 IndustrialNumPad 的绑定或样式提供 Value，本地赋值时注意依赖属性优先级。
    /// <para>Controls value on IndustrialNumPad. Local values take precedence over styles.</para>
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
    /// 控制 Allow Decimal 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the allow decimal behavior using the effective template value.</para>
    /// </summary>
    public bool AllowDecimal { get => (bool)GetValue(AllowDecimalProperty); set => SetValue(AllowDecimalProperty, value); }
    /// <summary>
    /// 控制 Allow Negative 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the allow negative behavior using the effective template value.</para>
    /// </summary>
    public bool AllowNegative { get => (bool)GetValue(AllowNegativeProperty); set => SetValue(AllowNegativeProperty, value); }
    /// <summary>
    /// 由 IndustrialNumPad 的绑定或样式提供 CultureName，本地赋值时注意依赖属性优先级。
    /// <para>Empty captures CurrentCulture on reset. Invalid names disable confirmation.</para>
    /// </summary>
    public string CultureName { get => (string)GetValue(CultureNameProperty); set => SetValue(CultureNameProperty, value); }
    /// <summary>
    /// 呈现 IndustrialNumPad 的 Display Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialNumPad display text.</para>
    /// </summary>
    public string DisplayText => (string)GetValue(DisplayTextProperty);
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 控制 Can Confirm 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the can confirm behavior using the effective template value.</para>
    /// </summary>
    public bool CanConfirm => (bool)GetValue(CanConfirmProperty);
    /// <summary>
    /// 在 IndustrialNumPad 的 Value Committed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialNumPad subscribers of Value Committed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<IndustrialNumberCommittedEventArgs>? ValueCommitted;
    /// <summary>
    /// 在 IndustrialNumPad 的 Cancelled 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialNumPad subscribers of Cancelled. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// IndustrialNumPad 处理 Reset 时使用 IsNullOrEmpty，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrEmpty in the IndustrialNumPad path for reset.</para>
    /// </summary>
    public void Reset()
    {
        CultureInfo culture;
        try { culture = string.IsNullOrEmpty(CultureName) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(CultureName); _invalidCulture = false; }
        catch (CultureNotFoundException) { culture = CultureInfo.InvariantCulture; _invalidCulture = true; }
        _draft.Reset(Value, culture); _revision++; Refresh();
    }
    /// <summary>
    /// IndustrialNumPad 处理 Cancel 时使用 Reset，结果受本次调用上下文约束。
    /// <para>Uses Reset in the IndustrialNumPad path for cancel.</para>
    /// </summary>
    public void Cancel() { Reset(); Cancelled?.Invoke(this, EventArgs.Empty); }
    /// <summary>
    /// 尝试在 IndustrialNumPad 中执行 Confirm，调用方须检查返回结果再推进状态。
    /// <para>Attempts to confirm in IndustrialNumPad. Check the outcome before advancing state.</para>
    /// </summary>
    /// <returns>满足 TryConfirm 判定条件时为真。 / True when the try confirm condition holds.</returns>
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
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        foreach (var key in _keys) key.Click -= OnKeyClick;
        _keys.Clear(); base.OnApplyTemplate();
        string[] names = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "Decimal", "Sign", "Backspace", "Clear", "Confirm", "Cancel"];
        foreach (string name in names)
            if (GetTemplateChild("PART_" + name) is Button key) { key.Tag = name; key.Click += OnKeyClick; _keys.Add(key); }
        Refresh();
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new NumPadPeer(this);
    private sealed class NumPadPeer(IndustrialNumPad owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialNumPad);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(base.GetNameCore()) ? ControlsText.Get("NumPadName") : base.GetNameCore();
    }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Key Down 回调，在 IndustrialNumPad 当前生命周期内处理状态变化。
    /// <para>Handles Key Down for the current IndustrialNumPad lifetime.</para>
    /// </remarks>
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
