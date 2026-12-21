// ============================================================================
// 文件名称 / File Name   : IndustrialPageLayout.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 PageLayout 的界面状态和数据绑定。
//                          Coordinates view state and data binding for PageLayout in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 PageLayout。
//                          Map view data and interaction results to PageLayout.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 PageLayout 的界面状态和数据绑定。
/// <para>Shared page gutters and header/toolbar/body/footer slots. The body keeps its finite viewport; callers supply a ScrollViewer only for document-style content.</para>
/// </summary>
public class IndustrialPageLayout : ContentControl
{
    /// <summary>
    /// Header 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSlotsChanged。
    /// <para>Header defaults to <c>null</c> in metadata. Effective changes invoke OnSlotsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    /// <summary>
    /// Toolbar 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSlotsChanged。
    /// <para>Toolbar defaults to <c>null</c> in metadata. Effective changes invoke OnSlotsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ToolbarProperty = DependencyProperty.Register(nameof(Toolbar), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    /// <summary>
    /// Footer 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSlotsChanged。
    /// <para>Footer defaults to <c>null</c> in metadata. Effective changes invoke OnSlotsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    /// <summary>
    /// HeaderVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Collapsed</c>。
    /// <para>HeaderVisibility uses the metadata default <c>Visibility.Collapsed</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderVisibilityProperty = DependencyProperty.Register(nameof(HeaderVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    /// <summary>
    /// ToolbarVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Collapsed</c>。
    /// <para>ToolbarVisibility uses the metadata default <c>Visibility.Collapsed</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ToolbarVisibilityProperty = DependencyProperty.Register(nameof(ToolbarVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    /// <summary>
    /// FooterVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Collapsed</c>。
    /// <para>FooterVisibility uses the metadata default <c>Visibility.Collapsed</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterVisibilityProperty = DependencyProperty.Register(nameof(FooterVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    /// <summary>
    /// SectionSpacing 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>16d</c>。
    /// <para>SectionSpacing uses the metadata default <c>16d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty SectionSpacingProperty = DependencyProperty.Register(nameof(SectionSpacing), typeof(double), typeof(IndustrialPageLayout), new PropertyMetadata(16d));
    /// <summary>
    /// 供 IndustrialPageLayout 的绑定和样式定位 CompactPadding 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialPageLayout.CompactPadding. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CompactPaddingProperty = DependencyProperty.Register(nameof(CompactPadding), typeof(Thickness), typeof(IndustrialPageLayout), new PropertyMetadata(default(Thickness), OnMetricsChanged));
    /// <summary>
    /// CompactBreakpoint 的元数据默认值为 <c>850d</c>，有效值变化时调用 OnMetricsChanged。
    /// <para>CompactBreakpoint defaults to <c>850d</c> in metadata. Effective changes invoke OnMetricsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialPageLayout), new PropertyMetadata(850d, OnMetricsChanged));
    /// <summary>
    /// 供 IndustrialPageLayout 的绑定和样式定位 EffectivePadding 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialPageLayout.EffectivePadding. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty EffectivePaddingProperty = DependencyProperty.Register(nameof(EffectivePadding), typeof(Thickness), typeof(IndustrialPageLayout), new PropertyMetadata(default(Thickness)));

    /// <summary>
    /// 建立 IndustrialPageLayout 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial IndustrialPageLayout state for component calls and data flow.</para>
    /// </summary>
    public IndustrialPageLayout()
    {
        DefaultStyleKey = typeof(IndustrialPageLayout);
        SizeChanged += (_, _) => UpdateMetrics();
        Loaded += (_, _) => UpdateMetrics();
        RegisterPropertyChangedCallback(PaddingProperty, (_, _) => UpdateMetrics());
    }

    /// <summary>
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>
    /// 允许页面通过 Toolbar 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom toolbar content for the control template.</para>
    /// </summary>
    public object? Toolbar { get => GetValue(ToolbarProperty); set => SetValue(ToolbarProperty, value); }
    /// <summary>
    /// 允许页面通过 Footer 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom footer content for the control template.</para>
    /// </summary>
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 HeaderVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls header visibility on IndustrialPageLayout. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility HeaderVisibility => (Visibility)GetValue(HeaderVisibilityProperty);
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 ToolbarVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls toolbar visibility on IndustrialPageLayout. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility ToolbarVisibility => (Visibility)GetValue(ToolbarVisibilityProperty);
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 FooterVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls footer visibility on IndustrialPageLayout. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility FooterVisibility => (Visibility)GetValue(FooterVisibilityProperty);
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 SectionSpacing，本地赋值时注意依赖属性优先级。
    /// <para>Controls section spacing on IndustrialPageLayout. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 0</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 0</c>.</exception>
    public double SectionSpacing
    {
        get => (double)GetValue(SectionSpacingProperty);
        set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(SectionSpacingProperty, value); }
    }
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 CompactPadding，本地赋值时注意依赖属性优先级。
    /// <para>Controls compact padding on IndustrialPageLayout. Local values take precedence over styles.</para>
    /// </summary>
    public Thickness CompactPadding { get => (Thickness)GetValue(CompactPaddingProperty); set => SetValue(CompactPaddingProperty, value); }
    /// <summary>
    /// 决定紧凑布局的切换边界，按控件可用宽度判断。
    /// <para>Defines the compact layout threshold using available control width.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; 0</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; 0</c>.</exception>
    public double CompactBreakpoint
    {
        get => (double)GetValue(CompactBreakpointProperty);
        set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); }
    }
    /// <summary>
    /// 由 IndustrialPageLayout 的绑定或样式提供 EffectivePadding，本地赋值时注意依赖属性优先级。
    /// <para>Resolved gutter for the current available page width, exposed for replacement templates.</para>
    /// </summary>
    public Thickness EffectivePadding => (Thickness)GetValue(EffectivePaddingProperty);

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); UpdateMetrics(); }
    private static void OnMetricsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialPageLayout)owner).UpdateMetrics();
    private static void OnSlotsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var page = (IndustrialPageLayout)owner;
        page.SetValue(HeaderVisibilityProperty, page.Header is null ? Visibility.Collapsed : Visibility.Visible);
        page.SetValue(ToolbarVisibilityProperty, page.Toolbar is null ? Visibility.Collapsed : Visibility.Visible);
        page.SetValue(FooterVisibilityProperty, page.Footer is null ? Visibility.Collapsed : Visibility.Visible);
    }
    private void UpdateMetrics()
    {
        bool compact = ActualWidth > 0 && ActualWidth < CompactBreakpoint;
        var padding = compact ? CompactPadding : Padding;
        if (!EffectivePadding.Equals(padding)) SetValue(EffectivePaddingProperty, padding);
        VisualStateManager.GoToState(this, compact ? "Compact" : "Wide", false);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new PageLayoutPeer(this);
    private sealed class PageLayoutPeer(IndustrialPageLayout owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialPageLayout);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner))
            ? ControlsText.Get("PageLayoutName") : base.GetNameCore();
    }
}
