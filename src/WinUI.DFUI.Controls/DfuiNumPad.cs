// ============================================================================
// 文件名称 / File Name   : DfuiNumPad.cs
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
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NumPad 的数字键盘。
/// <para>Associates a numeric draft flyout with an existing native NumberBox.</para>
/// </summary>
public static class DfuiNumPad
{
    private static readonly ConditionalWeakTable<XamlRoot, Action> Sessions = new();
    /// <summary>
    /// DfuiNumPad 处理 Show For 时使用 TryGetValue，结果受本次调用上下文约束。
    /// <para>Opens a single editing session. The returned flyout may be hidden; call ShowFor again to start another session.</para>
    /// </summary>
    /// <param name="target">用于初始化 Minimum 的 NumberBox 值。不可为空。 / NumberBox value used to initialize Minimum. Required.</param>
    /// <param name="allowDecimal">用于初始化 AllowDecimal 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize AllowDecimal. Defaults to <c>true</c>.</param>
    /// <param name="allowNegative">用于初始化 AllowNegative 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize AllowNegative. Defaults to <c>true</c>.</param>
    /// <returns>供调用方继续处理的 Flyout 结果。 / Flyout result for the caller of show for.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!target.IsLoaded || !target.IsEnabled || target.XamlRoot is null</c>。 / Rejected when a guard holds, including <c>!target.IsLoaded || !target.IsEnabled || target.XamlRoot is null</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
