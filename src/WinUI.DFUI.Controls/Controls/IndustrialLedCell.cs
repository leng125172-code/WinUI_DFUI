// ============================================================================
// 文件名称 / File Name   : IndustrialLedCell.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 LedCell 的指示灯与点阵。
//                          Coordinates indicator cells for LedCell in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 LedCell。
//                          Map view data and interaction results to LedCell.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 LedCell 的指示灯与点阵。
/// <para>Templated read-only IO point presentation. Pulse is a persistent waveform/double-outline state, not a per-cell timer.</para>
/// </summary>
public class IndustrialLedCell : Control
{
    /// <summary>
    /// Point 的元数据默认值为 <c>null</c>，有效值变化时调用 OnPointChanged。
    /// <para>Point defaults to <c>null</c> in metadata. Effective changes invoke OnPointChanged.</para>
    /// </summary>
    public static readonly DependencyProperty PointProperty = DependencyProperty.Register(nameof(Point), typeof(IndustrialIoPoint), typeof(IndustrialLedCell), new PropertyMetadata(null, OnPointChanged));
    /// <summary>
    /// 供 IndustrialLedCell 的绑定和样式定位 IdText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLedCell.IdText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty IdTextProperty = DependencyProperty.Register(nameof(IdText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialLedCell 的绑定和样式定位 LabelText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLedCell.LabelText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelTextProperty = DependencyProperty.Register(nameof(LabelText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialLedCell 的绑定和样式定位 StateText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLedCell.StateText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialLedCell 的绑定和样式定位 SymbolText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLedCell.SymbolText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SymbolTextProperty = DependencyProperty.Register(nameof(SymbolText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialLedCell 的绑定和样式定位 AccessibleText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialLedCell.AccessibleText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AccessibleTextProperty = DependencyProperty.Register(nameof(AccessibleText), typeof(string), typeof(IndustrialLedCell), new PropertyMetadata(""));
    private IndustrialIoPoint? _observed;
    private bool _refreshing, _refreshAgain, _attached;
    private int _lifetime, _queued;
    /// <summary>
    /// 建立 IndustrialLedCell 的初始状态，供指示灯与点阵使用。
    /// <para>Prepares the initial IndustrialLedCell state for indicator cells.</para>
    /// </summary>
    public IndustrialLedCell()
    {
        DefaultStyleKey = typeof(IndustrialLedCell);
        Loaded += (_, _) => { _attached = true; Observe(); Refresh(); };
        Unloaded += (_, _) => { _attached = false; _lifetime++; Interlocked.Exchange(ref _queued, 0); Observe(); };
        IsEnabledChanged += (_, _) => Refresh();
        Refresh();
    }
    /// <summary>
    /// 由 IndustrialLedCell 的绑定或样式提供 Point，本地赋值时注意依赖属性优先级。
    /// <para>Controls point on IndustrialLedCell. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialIoPoint? Point { get => (IndustrialIoPoint?)GetValue(PointProperty); set => SetValue(PointProperty, value); }
    /// <summary>
    /// 呈现 IndustrialLedCell 的 Id Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLedCell id text.</para>
    /// </summary>
    public string IdText => (string)GetValue(IdTextProperty);
    /// <summary>
    /// 呈现 IndustrialLedCell 的 Label Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLedCell label text.</para>
    /// </summary>
    public string LabelText => (string)GetValue(LabelTextProperty);
    /// <summary>
    /// 呈现 IndustrialLedCell 的 State Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLedCell state text.</para>
    /// </summary>
    public string StateText => (string)GetValue(StateTextProperty);
    /// <summary>
    /// 呈现 IndustrialLedCell 的 Symbol Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialLedCell symbol text.</para>
    /// </summary>
    public string SymbolText => (string)GetValue(SymbolTextProperty);
    /// <summary>
    /// 辅助技术读取的说明，避免只依赖视觉提示。
    /// <para>Description read by assistive technology without relying on visual cues.</para>
    /// </summary>
    public string AccessibleText => (string)GetValue(AccessibleTextProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); Refresh(); }
    private static void OnPointChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    { var cell = (IndustrialLedCell)owner; cell._lifetime++; Interlocked.Exchange(ref cell._queued, 0); cell.Observe(); cell.Refresh(); }
    private void Observe()
    {
        var point = _attached ? Point : null;
        if (ReferenceEquals(_observed, point)) return;
        if (_observed is not null) _observed.PropertyChanged -= OnPointPropertyChanged;
        _observed = point;
        if (_observed is not null) _observed.PropertyChanged += OnPointPropertyChanged;
    }
    private void OnPointPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!ReferenceEquals(sender, _observed)) return;
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (DispatcherQueue.HasThreadAccess) Refresh(); else QueueRefresh();
    }
    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _queued, 1) != 0) return;
        int lifetime = Volatile.Read(ref _lifetime);
        if (!DispatcherQueue.TryEnqueue(() => { if (lifetime != _lifetime) return; Interlocked.Exchange(ref _queued, 0); Refresh(); })) Interlocked.Exchange(ref _queued, 0);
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
                var point = Point;
                SetValue(IdTextProperty, point?.Id ?? ControlsText.Get("LedNoId"));
                SetValue(LabelTextProperty, point?.Label ?? "");
                SetValue(StateTextProperty, point?.StateText ?? ControlsText.Get("LedNoPoint"));
                SetValue(SymbolTextProperty, point?.SymbolText ?? ControlsText.Get("LedSymbolOffline"));
                SetValue(AccessibleTextProperty, point?.AccessibleText ?? ControlsText.Get("LedNoPoint"));
                VisualStateManager.GoToState(this, point is null ? "StateEmpty" : "State" + point.State, false);
                VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
                if (!_refreshAgain) break;
            }
        }
        finally { _refreshing = false; }
        if (_refreshAgain) QueueRefresh();
        else if (FrameworkElementAutomationPeer.FromElement(this) is CellPeer peer) peer.Notify();
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new CellPeer(this);
    private sealed class CellPeer(IndustrialLedCell owner) : FrameworkElementAutomationPeer(owner)
    {
        private string _previous = owner.AccessibleText;
        private string _previousStatus = owner.StateText;
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialLedCell);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.AccessibleText : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => owner.StateText;
        /// <inheritdoc />
        /// <remarks>
        /// 为 CellPeer 约定 Get Children Core 的调用边界，依据指示灯与点阵的当前状态处理。
        /// <para>Defines the get children core operation for indicator cells within CellPeer.</para>
        /// </remarks>
        protected override IList<AutomationPeer> GetChildrenCore() => [];
        internal void Notify()
        {
            string current = owner.AccessibleText, previous = _previous; _previous = current;
            if (current != previous && string.IsNullOrEmpty(AutomationProperties.GetName(owner))) RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, current);
            string status = owner.StateText, previousStatus = _previousStatus; _previousStatus = status;
            if (status != previousStatus) RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, previousStatus, status);
        }
    }
}
