// ============================================================================
// 文件名称 / File Name   : IndustrialColumnResizeGrip.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ColumnResizeGrip 的界面状态和数据绑定。
//                          Coordinates view state and data binding for ColumnResizeGrip in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ColumnResizeGrip。
//                          Map view data and interaction results to ColumnResizeGrip.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Microsoft.UI.Input;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ColumnResizeGrip 的界面状态和数据绑定。
/// <para>Native thumb with keyboard and RangeValue accessibility over a column's width.</para>
/// </summary>
public class IndustrialColumnResizeGrip : Control
{
    /// <summary>
    /// Column 的元数据默认值为 <c>null</c>，有效值变化时调用 OnColumnChanged。
    /// <para>Column defaults to <c>null</c> in metadata. Effective changes invoke OnColumnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ColumnProperty = DependencyProperty.Register(nameof(Column), typeof(IndustrialTableColumn), typeof(IndustrialColumnResizeGrip), new PropertyMetadata(null, OnColumnChanged));
    private Thumb? _thumb;
    private IndustrialTableColumn? _listening;
    private double _previousWidth;
    /// <summary>
    /// 建立 IndustrialColumnResizeGrip 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial IndustrialColumnResizeGrip state for component calls and data flow.</para>
    /// </summary>
    public IndustrialColumnResizeGrip()
    {
        DefaultStyleKey = typeof(IndustrialColumnResizeGrip);
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
        Loaded += (_, _) => { Attach(); AttachThumb(); }; Unloaded += (_, _) => { Detach(); if (_thumb is not null) _thumb.DragDelta -= OnDrag; };
    }
    /// <summary>
    /// 由 IndustrialColumnResizeGrip 的绑定或样式提供 Column，本地赋值时注意依赖属性优先级。
    /// <para>Controls column on IndustrialColumnResizeGrip. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialTableColumn? Column { get => (IndustrialTableColumn?)GetValue(ColumnProperty); set => SetValue(ColumnProperty, value); }
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var old = _thumb; if (old is not null) old.DragDelta -= OnDrag;
        base.OnApplyTemplate(); _thumb = GetTemplateChild("PART_Thumb") as Thumb;
        if (old is not null && !ReferenceEquals(old, _thumb)) old.IsEnabled = false;
        AttachThumb();
    }
    private void AttachThumb() { if (_thumb is not null) { _thumb.DragDelta -= OnDrag; if (IsLoaded) _thumb.DragDelta += OnDrag; } }
    private void OnDrag(object sender, DragDeltaEventArgs args) { if (CanResize && double.IsFinite(args.HorizontalChange)) Column!.Width = Math.Max(1, Column.Width + args.HorizontalChange); }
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
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Key Down 回调，在 IndustrialColumnResizeGrip 当前生命周期内处理状态变化。
    /// <para>Handles Key Down for the current IndustrialColumnResizeGrip lifetime.</para>
    /// </remarks>
    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        base.OnKeyDown(args); if (!CanResize) return;
        double? value = args.Key switch { VirtualKey.Left => Math.Max(1, Column!.Width - 10), VirtualKey.Right => Column!.Width + 10, VirtualKey.Home => Column!.MinimumWidth, VirtualKey.End => Column!.MaximumWidth, _ => null };
        if (value is { } width) { Column!.Width = width; args.Handled = true; }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new GripPeer(this);
    private sealed class GripPeer(IndustrialColumnResizeGrip owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialColumnResizeGrip);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Thumb;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("TableResize") + " " + owner.Column?.Header : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 为 GripPeer 约定 Get Pattern Core 的调用边界，依据组件调用与数据传递的当前状态处理。
        /// <para>Defines the get pattern core operation for component calls and data flow within GripPeer.</para>
        /// </remarks>
        protected override object GetPatternCore(PatternInterface pattern) => pattern == PatternInterface.RangeValue ? this : base.GetPatternCore(pattern);
        /// <summary>
        /// 供 GripPeer 在处理 Is Read Only 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is read only in GripPeer. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsReadOnly => !owner.CanResize;
        /// <summary>
        /// 由当前实例的 <c>50</c> 计算，读取时以 GripPeer 的状态为准。
        /// <para>Derived from <c>50</c> in the current GripPeer context.</para>
        /// </summary>
        public double LargeChange => 50;
        /// <summary>
        /// 由当前实例的 <c>10</c> 计算，读取时以 GripPeer 的状态为准。
        /// <para>Derived from <c>10</c> in the current GripPeer context.</para>
        /// </summary>
        public double SmallChange => 10;
        /// <summary>
        /// 允许区间的上界，需与下界一起核对。
        /// <para>Upper limit to evaluate alongside the minimum.</para>
        /// </summary>
        public double Maximum => owner.Column?.MaximumWidth ?? 0;
        /// <summary>
        /// 允许区间的下界，需与上界一起核对。
        /// <para>Lower limit to evaluate alongside the maximum.</para>
        /// </summary>
        public double Minimum => owner.Column?.MinimumWidth ?? 0;
        /// <summary>
        /// 由当前实例的 <c>owner.Column?.Width ?? 0</c> 计算，读取时以 GripPeer 的状态为准。
        /// <para>Derived from <c>owner.Column?.Width ?? 0</c> in the current GripPeer context.</para>
        /// </summary>
        public double Value => owner.Column?.Width ?? 0;
        /// <summary>
        /// GripPeer 处理 Set Value 时使用 IsFinite，结果受本次调用上下文约束。
        /// <para>Uses IsFinite in the GripPeer path for set value.</para>
        /// </summary>
        /// <param name="value">用于初始化 Width 的 double 值。 / double value used to initialize Width.</param>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>IsReadOnly</c>。 / Rejected when a guard holds, including <c>IsReadOnly</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!double.IsFinite(value) || value &lt; Minimum || value &gt; Maximum</c>。 / Rejected when a guard holds, including <c>!double.IsFinite(value) || value &lt; Minimum || value &gt; Maximum</c>.</exception>
        public void SetValue(double value)
        {
            if (IsReadOnly) throw new InvalidOperationException("The column cannot be resized.");
            // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
            // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
            if (!double.IsFinite(value) || value < Minimum || value > Maximum) throw new ArgumentOutOfRangeException(nameof(value));
            owner.Column!.Width = value;
        }
    }
}
