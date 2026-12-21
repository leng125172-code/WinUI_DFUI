// ============================================================================
// 文件名称 / File Name   : IndustrialPagination.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 Pagination 的分页与页码边界。
//                          Coordinates pagination and page limits for Pagination in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Pagination。
//                          Map view data and interaction results to Pagination.
// 关键约束 / Constraints : 总数改变时重新校验页码，避免访问空页。
//                          Recheck the page index after a count change.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 Pagination 的分页与页码边界。
/// <para>Displays consumer-owned, zero-based paging state and requests a page without changing its binding.</para>
/// </summary>
public class IndustrialPagination : Control
{
    /// <summary>
    /// PageIndex 的元数据默认值为 <c>0</c>，有效值变化时调用 OnChanged。
    /// <para>PageIndex defaults to <c>0</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(nameof(PageIndex), typeof(int), typeof(IndustrialPagination), new PropertyMetadata(0, OnChanged));
    /// <summary>
    /// PageCount 的元数据默认值为 <c>0</c>，有效值变化时调用 OnChanged。
    /// <para>PageCount defaults to <c>0</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty PageCountProperty = DependencyProperty.Register(nameof(PageCount), typeof(int), typeof(IndustrialPagination), new PropertyMetadata(0, OnChanged));
    /// <summary>
    /// IsBusy 的元数据默认值为 <c>false</c>，有效值变化时调用 OnChanged。
    /// <para>IsBusy defaults to <c>false</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false, OnChanged));
    /// <summary>
    /// RequestCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnChanged。
    /// <para>RequestCommand defaults to <c>null</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty RequestCommandProperty = DependencyProperty.Register(nameof(RequestCommand), typeof(object), typeof(IndustrialPagination), new PropertyMetadata(null, OnChanged));
    /// <summary>
    /// 供 IndustrialPagination 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialPagination.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialPagination 的绑定和样式定位 PreviousLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialPagination.PreviousLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty PreviousLabelProperty = DependencyProperty.Register(nameof(PreviousLabel), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialPagination 的绑定和样式定位 NextLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialPagination.NextLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty NextLabelProperty = DependencyProperty.Register(nameof(NextLabel), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    /// <summary>
    /// CanPrevious 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanPrevious uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanPreviousProperty = DependencyProperty.Register(nameof(CanPrevious), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false));
    /// <summary>
    /// CanNext 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanNext uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanNextProperty = DependencyProperty.Register(nameof(CanNext), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false));
    private readonly RelayCommand _previousCommand, _nextCommand;
    private Button? _previous, _next;
    private ICommand? _observedCommand;
    private bool _attached;
    private EventHandler<int>? _pageRequested;

    /// <summary>
    /// 建立 IndustrialPagination 的初始状态，供分页与页码边界使用。
    /// <para>Prepares the initial IndustrialPagination state for pagination and page limits.</para>
    /// </summary>
    public IndustrialPagination()
    {
        DefaultStyleKey = typeof(IndustrialPagination);
        _previousCommand = new(() => Request(PageIndex - 1), () => CanPrevious);
        _nextCommand = new(() => Request(PageIndex + 1), () => CanNext);
        Loaded += (_, _) => { _attached = true; UpdatePresentation(); };
        Unloaded += (_, _) => { _attached = false; UpdatePresentation(); };
        IsEnabledChanged += (_, _) => UpdatePresentation();
        UpdatePresentation();
    }
    /// <summary>
    /// 当前分页位置，集合变化后需要重新校验。
    /// <para>Current page position to recheck after collection changes.</para>
    /// </summary>
    public int PageIndex { get => (int)GetValue(PageIndexProperty); set => SetValue(PageIndexProperty, value); }
    /// <summary>
    /// 由 IndustrialPagination 的绑定或样式提供 PageCount，本地赋值时注意依赖属性优先级。
    /// <para>Controls page count on IndustrialPagination. Local values take precedence over styles.</para>
    /// </summary>
    public int PageCount { get => (int)GetValue(PageCountProperty); set => SetValue(PageCountProperty, value); }
    /// <summary>
    /// 控制 Is Busy 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is busy behavior using the effective template value.</para>
    /// </summary>
    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    /// <summary>
    /// 将 Request 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates request to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? RequestCommand { get => (ICommand?)GetValue(RequestCommandProperty); set => SetValue(RequestCommandProperty, value); }
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 呈现 IndustrialPagination 的 Previous Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialPagination previous label.</para>
    /// </summary>
    public string PreviousLabel => (string)GetValue(PreviousLabelProperty);
    /// <summary>
    /// 呈现 IndustrialPagination 的 Next Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialPagination next label.</para>
    /// </summary>
    public string NextLabel => (string)GetValue(NextLabelProperty);
    /// <summary>
    /// 控制 Can Previous 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the can previous behavior using the effective template value.</para>
    /// </summary>
    public bool CanPrevious => (bool)GetValue(CanPreviousProperty);
    /// <summary>
    /// 控制 Can Next 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the can next behavior using the effective template value.</para>
    /// </summary>
    public bool CanNext => (bool)GetValue(CanNextProperty);
    /// <summary>
    /// 在 IndustrialPagination 的 Page Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised on the UI thread with a zero-based target only when RequestCommand is null.</para>
    /// </summary>
    public event EventHandler<int>? PageRequested
    {
        add { _pageRequested += value; UpdatePresentation(); }
        remove { _pageRequested -= value; UpdatePresentation(); }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var previous = _previous; var next = _next;
        base.OnApplyTemplate();
        _previous = GetTemplateChild("PART_Previous") as Button;
        _next = GetTemplateChild("PART_Next") as Button;
        if (!ReferenceEquals(previous, _previous) && !ReferenceEquals(previous, _next)) Detach(previous);
        if (!ReferenceEquals(next, _previous) && !ReferenceEquals(next, _next)) Detach(next);
        if (_previous is not null) _previous.Command = _previousCommand;
        if (_next is not null) _next.Command = _nextCommand;
        UpdatePresentation();
    }
    private static void Detach(Button? button)
    {
        if (button is null) return;
        button.ClearValue(Button.CommandProperty);
        button.ClearValue(Button.CommandParameterProperty);
        button.IsEnabled = false;
    }
    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialPagination)sender).UpdatePresentation();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => UpdatePresentation();
    private bool CanRequest(int target) => _attached && IsLoaded && IsEnabled && !IsBusy && PageCount > 0
        && PageIndex >= 0 && PageIndex < PageCount && target >= 0 && target < PageCount
        && (RequestCommand is { } command ? command.CanExecute(target) : _pageRequested is not null);
    private void Request(int target)
    {
        if (!CanRequest(target)) return;
        if (RequestCommand is { } command) command.Execute(target);
        else _pageRequested?.Invoke(this, target);
    }
    private void UpdatePresentation()
    {
        var command = _attached ? RequestCommand : null;
        if (!ReferenceEquals(_observedCommand, command))
        {
            if (_observedCommand is not null) _observedCommand.CanExecuteChanged -= OnCanExecuteChanged;
            _observedCommand = command;
            if (_observedCommand is not null) _observedCommand.CanExecuteChanged += OnCanExecuteChanged;
        }
        string previous = StatusText;
        string status = PageCount == 0 && PageIndex == 0 ? ControlsText.Get("PaginationEmpty")
            : PageCount < 0 || PageIndex < 0 || PageIndex >= PageCount ? ControlsText.Get("PaginationInvalid")
            : string.Format(CultureInfo.CurrentCulture, ControlsText.Get("PaginationPosition"), PageIndex + 1, PageCount);
        SetValue(StatusTextProperty, status);
        SetValue(PreviousLabelProperty, ControlsText.Get("PaginationPrevious"));
        SetValue(NextLabelProperty, ControlsText.Get("PaginationNext"));
        SetValue(CanPreviousProperty, PageIndex > 0 && CanRequest(PageIndex - 1));
        SetValue(CanNextProperty, PageIndex < int.MaxValue && CanRequest(PageIndex + 1));
        _previousCommand?.NotifyCanExecuteChanged(); _nextCommand?.NotifyCanExecuteChanged();
        if (previous != status && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this))) peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, status);
            if (IsLoaded && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new PaginationPeer(this);
    private sealed class PaginationPeer(IndustrialPagination owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialPagination);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.StatusText : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => owner.IsBusy ? ControlsText.Get("PaginationBusy") : owner.StatusText;
    }
}
