// ============================================================================
// 文件名称 / File Name   : ShortcutProbePage.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ShortcutChecks.cs 拆分 / Extracted from ShortcutChecks.cs
// 功能说明 / Description : 为 ShortcutChecks 提供 OnNavigatedTo, OnNavigatedFrom 操作，调用范围由 ShortcutProbePage 限定。
//                          Provides OnNavigatedTo, OnNavigatedFrom operations for ShortcutChecks through ShortcutProbePage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对快捷键路由。
//                          Checks shortcut dispatch using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 ShortcutChecks 中隔离 ShortcutProbePage 的快捷键路由。
/// <para>Isolates shortcut dispatch for ShortcutProbePage within ShortcutChecks.</para>
/// </summary>
public class ShortcutProbePage : Page, IDfuiNavigationAware
{
    /// <summary>
    /// 记录 ShortcutProbePage 场景中的 LiveIdentity，用于核对预期和实际行为。
    /// <para>Captures live identity for comparing expected and observed behavior in ShortcutProbePage.</para>
    /// </summary>
    public Guid LiveIdentity { get; } = Guid.NewGuid();
    /// <summary>
    /// 供 ShortcutProbePage 在处理 Live Created High Contrast 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for live created high contrast in ShortcutProbePage. Re-evaluate after a state change.</para>
    /// </summary>
    public bool LiveCreatedHighContrast { get; } = new AccessibilitySettings().HighContrast;
    /// <summary>
    /// 记录 ShortcutProbePage 场景中的 LiveCreatedScale，用于核对预期和实际行为。
    /// <para>Captures live created scale for comparing expected and observed behavior in ShortcutProbePage.</para>
    /// </summary>
    public double? LiveCreatedScale { get; private set; }
    /// <summary>
    /// 由当前实例的 <c>65</c> 计算，读取时以 ShortcutProbePage 的状态为准。
    /// <para>Derived from <c>65</c> in the current ShortcutProbePage context.</para>
    /// </summary>
    public double LiveReading => 65;
    /// <summary>
    /// 记录 ShortcutProbePage 场景中的 LiveGauge，用于核对预期和实际行为。
    /// <para>Captures live gauge for comparing expected and observed behavior in ShortcutProbePage.</para>
    /// </summary>
    public IndustrialRadialGauge? LiveGauge { get; }
    /// <summary>
    /// 记录 ShortcutProbePage 场景中的 LiveEditor，用于核对预期和实际行为。
    /// <para>Captures live editor for comparing expected and observed behavior in ShortcutProbePage.</para>
    /// </summary>
    public TextBox? LiveEditor { get; }
    private ShortcutProbeState? _state;
    private IDfuiShortcutScope? _scope;
    /// <summary>
    /// 建立 ShortcutProbePage 的初始状态，供快捷键路由使用。
    /// <para>Prepares the initial ShortcutProbePage state for shortcut dispatch.</para>
    /// </summary>
    public ShortcutProbePage()
    {
        var button = new Button { Content = "Focus cached page command" };
        AutomationProperties.SetAutomationId(button, "S.PageFocus"); Content = button;
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_COMMERCIAL") == "true")
        {
            var model = new App.NativeInputModel { Text = "Retained route draft" };
            LiveEditor = new() { Style = (Style)Application.Current.Resources["DfTextBox"] };
            LiveEditor.SetBinding(TextBox.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Source = model, Path = new(nameof(App.NativeInputModel.Text)), Mode = Microsoft.UI.Xaml.Data.BindingMode.TwoWay });
            LiveGauge = new() { Label = "Live route pressure", Unit = "MPa", Maximum = 100, WarningThreshold = 60, FaultThreshold = 80,
                Mode = this is ShortcutPageB ? IndustrialGaugeMode.Level : IndustrialGaugeMode.Radial };
            LiveGauge.SetBinding(IndustrialRadialGauge.ValueProperty, new Microsoft.UI.Xaml.Data.Binding { Source = this, Path = new(nameof(LiveReading)) });
            Content = null;
            var body = new StackPanel { Spacing = 8 }; body.Children.Add(button); body.Children.Add(LiveEditor); body.Children.Add(LiveGauge); Content = body;
        }
        Loaded += (_, _) =>
        {
            LiveCreatedScale ??= XamlRoot.RasterizationScale;
            var state = _state!;
            _scope?.Dispose(); _scope = DfuiShortcuts.CreatePageScope(this);
            _scope.Register(new(VirtualKey.F8, VirtualKeyModifiers.Control), _ =>
            { if (this is ShortcutPageA) state.A++; else state.B++; state.Changed?.Invoke(); return Task.CompletedTask; });
            if (this is ShortcutPageA) state.ALoads++; else state.BLoads++;
            state.Changed?.Invoke();
        };
        Unloaded += (_, _) => { _scope?.Dispose(); _scope = null; };
    }
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) => _state = (ShortcutProbeState)context.Parameter!;
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) { _scope?.Dispose(); _scope = null; }
}
#endif
