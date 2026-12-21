// ============================================================================
// 文件名称 / File Name   : IndustrialNotificationCard.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialNotificationCenter.cs 拆分 / Extracted from IndustrialNotificationCenter.cs
// 功能说明 / Description : 为 IndustrialNotificationCenter 提供 typeof, OnApplyTemplate, UpdateSeverity 操作，调用范围由 IndustrialNotificationCard 限定。
//                          Provides typeof, OnApplyTemplate, UpdateSeverity operations for IndustrialNotificationCenter through IndustrialNotificationCard.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NotificationCenter。
//                          Map view data and interaction results to NotificationCenter.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Localization;
using Windows.Foundation;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 NotificationCenter 中隔离 IndustrialNotificationCard 的通知分发与显示。
/// <para>Isolates notification delivery and display for IndustrialNotificationCard within NotificationCenter.</para>
/// </summary>
public class IndustrialNotificationCard : Control
{
    /// <summary>
    /// Notification 的元数据默认值为 <c>null</c>，有效值变化时调用 OnNotificationChanged。
    /// <para>Notification defaults to <c>null</c> in metadata. Effective changes invoke OnNotificationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty NotificationProperty = DependencyProperty.Register(nameof(Notification),
        typeof(DfuiNotificationSnapshot), typeof(IndustrialNotificationCard), new PropertyMetadata(null, OnNotificationChanged));
    /// <summary>
    /// WindowContext 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>WindowContext uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty WindowContextProperty = DependencyProperty.Register(nameof(WindowContext),
        typeof(object), typeof(IndustrialNotificationCard), new PropertyMetadata(null));
    /// <summary>
    /// 供 IndustrialNotificationCard 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNotificationCard.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText),
        typeof(string), typeof(IndustrialNotificationCard), new PropertyMetadata(""));
    private Button? _action, _dismiss;
    private InfoBar? _info;
    private readonly LocalizedControlDefault _dismissName = new(AutomationProperties.NameProperty);
    private readonly LocalizedControlDefault _dismissTip = new(ToolTipService.ToolTipProperty);
    /// <summary>
    /// 建立 IndustrialNotificationCard 的初始状态，供通知分发与显示使用。
    /// <para>Prepares the initial IndustrialNotificationCard state for notification delivery and display.</para>
    /// </summary>
    public IndustrialNotificationCard()
    {
        DefaultStyleKey = typeof(IndustrialNotificationCard);
        Loaded += (_, _) => UpdateSeverity();
    }
    /// <summary>
    /// 由 IndustrialNotificationCard 的绑定或样式提供 Notification，本地赋值时注意依赖属性优先级。
    /// <para>Controls notification on IndustrialNotificationCard. Local values take precedence over styles.</para>
    /// </summary>
    public DfuiNotificationSnapshot? Notification { get => (DfuiNotificationSnapshot?)GetValue(NotificationProperty); set => SetValue(NotificationProperty, value); }
    /// <summary>
    /// 由 IndustrialNotificationCard 的绑定或样式提供 WindowContext，本地赋值时注意依赖属性优先级。
    /// <para>Controls window context on IndustrialNotificationCard. Local values take precedence over styles.</para>
    /// </summary>
    public IDfuiNotificationWindow? WindowContext { get => (IDfuiNotificationWindow?)GetValue(WindowContextProperty); set => SetValue(WindowContextProperty, value); }
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        if (_action is not null) _action.Click -= OnAction;
        if (_dismiss is not null) _dismiss.Click -= OnDismiss;
        base.OnApplyTemplate();
        _action = GetTemplateChild("PART_Action") as Button;
        _dismiss = GetTemplateChild("PART_Dismiss") as Button;
        _info = GetTemplateChild("PART_InfoBar") as InfoBar;
        if (_action is not null) _action.Click += OnAction;
        if (_dismiss is not null) _dismiss.Click += OnDismiss;
        UpdateSeverity();
    }
    private static void OnNotificationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialNotificationCard)sender).UpdateSeverity();
    private void UpdateSeverity()
    {
        if (_dismiss is not null)
        {
            string label = ControlsText.Get("NotificationDismiss");
            _dismissName.Apply(_dismiss, label); _dismissTip.Apply(_dismiss, label);
        }
        SetValue(StatusTextProperty, Notification is { } snapshot ? ControlsText.Get("Notification" + snapshot.State) : "");
        if (_info is not null) _info.Severity = Notification?.Severity switch
        {
            DfuiNotificationSeverity.Success => InfoBarSeverity.Success,
            DfuiNotificationSeverity.Warning => InfoBarSeverity.Warning,
            DfuiNotificationSeverity.Error => InfoBarSeverity.Error,
            _ => InfoBarSeverity.Informational
        };
    }
    private IDfuiNotificationWindow? ResolveContext()
    {
        if (WindowContext is not null) return WindowContext;
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is IndustrialNotificationCenter center) return center.ActiveContext;
            current = VisualTreeHelper.GetParent(current);
        }
        return DfuiNotifications.FindWindowContext(this);
    }
    private void OnDismiss(object sender, RoutedEventArgs args)
    { if (Notification is { } snapshot) ResolveContext()?.Dismiss(snapshot.Id); }
    private async void OnAction(object sender, RoutedEventArgs args)
    {
        if (Notification is { } snapshot && ResolveContext() is { } context)
            await context.InvokeActionAsync(snapshot.Id).ConfigureAwait(true);
    }
}
