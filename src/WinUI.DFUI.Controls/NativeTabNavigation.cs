// ============================================================================
// 文件名称 / File Name   : NativeTabNavigation.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NativeTabNavigation 的页面导航与选中状态。
//                          Coordinates page navigation and selection for NativeTabNavigation in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NativeTabNavigation。
//                          Map view data and interaction results to NativeTabNavigation.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections;
using System.Windows.Input;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI.Core;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NativeTabNavigation 的页面导航与选中状态。
/// <para>Opt-in document shortcuts scoped to a native TabView, including its content editors.</para>
/// </summary>
public static class NativeTabNavigation
{
    /// <summary>
    /// IsEnabled 的元数据默认值为 <c>false</c>，有效值变化时调用 OnEnabledChanged。
    /// <para>IsEnabled defaults to <c>false</c> in metadata. Effective changes invoke OnEnabledChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(NativeTabNavigation), new PropertyMetadata(false, OnEnabledChanged));
    /// <summary>
    /// CloseCommand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>CloseCommand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CloseCommandProperty = DependencyProperty.RegisterAttached(
        "CloseCommand", typeof(ICommand), typeof(NativeTabNavigation), new PropertyMetadata(null));

    /// <summary>
    /// 当前是否接收交互输入，不能替代业务授权。
    /// <para>Controls interaction without granting business permissions.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>满足 GetIsEnabled 判定条件时为真。 / True when the get is enabled condition holds.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static bool GetIsEnabled(TabView element)
    { ArgumentNullException.ThrowIfNull(element); return (bool)element.GetValue(IsEnabledProperty); }
    /// <summary>
    /// 当前是否接收交互输入，不能替代业务授权。
    /// <para>Controls interaction without granting business permissions.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <param name="value">传给 SetValue 的 bool 输入。 / bool input to SetValue.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static void SetIsEnabled(TabView element, bool value)
    { ArgumentNullException.ThrowIfNull(element); element.SetValue(IsEnabledProperty, value); }
    /// <summary>
    /// NativeTabNavigation 处理 Get Close Command 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the NativeTabNavigation path for get close command.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>可用时返回 ICommand，否则为空。 / A ICommand when available, otherwise null.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static ICommand? GetCloseCommand(TabView element)
    { ArgumentNullException.ThrowIfNull(element); return (ICommand?)element.GetValue(CloseCommandProperty); }
    /// <summary>
    /// NativeTabNavigation 处理 Set Close Command 时使用 SetValue，结果受本次调用上下文约束。
    /// <para>Uses SetValue in the NativeTabNavigation path for set close command.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <param name="value">传给 SetValue 的 ICommand? 输入。 / ICommand? input to SetValue.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static void SetCloseCommand(TabView element, ICommand? value)
    { ArgumentNullException.ThrowIfNull(element); element.SetValue(CloseCommandProperty, value); }

    private static void OnEnabledChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not TabView tabs) throw new ArgumentException("Document shortcuts apply to native TabView controls.");
        tabs.Loaded -= OnLoaded;
        tabs.Unloaded -= OnUnloaded;
        tabs.PreviewKeyDown -= OnPreviewKeyDown;
        if (!(bool)args.NewValue) return;
        tabs.Loaded += OnLoaded;
        tabs.Unloaded += OnUnloaded;
        if (tabs.IsLoaded) tabs.PreviewKeyDown += OnPreviewKeyDown;
    }
    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        var tabs = (TabView)sender;
        tabs.PreviewKeyDown -= OnPreviewKeyDown;
        if (GetIsEnabled(tabs)) tabs.PreviewKeyDown += OnPreviewKeyDown;
    }
    private static void OnUnloaded(object sender, RoutedEventArgs args) => ((TabView)sender).PreviewKeyDown -= OnPreviewKeyDown;
    private static bool Down(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    private static void OnPreviewKeyDown(object sender, KeyRoutedEventArgs args)
    {
        var tabs = (TabView)sender;
        if (args.Handled || !tabs.IsLoaded || !tabs.IsEnabled || !GetIsEnabled(tabs) || tabs.XamlRoot is null
            || args.Key is not (VirtualKey.Tab or VirtualKey.F4) || !Down(VirtualKey.Control)
            || Down(VirtualKey.Menu) || Down(VirtualKey.LeftWindows) || Down(VirtualKey.RightWindows)) return;
        // An outer TabView must not consume a nested document group's shortcuts.
        DependencyObject? focus = FocusManager.GetFocusedElement(tabs.XamlRoot) as DependencyObject;
        while (focus is not null && focus is not TabView) focus = VisualTreeHelper.GetParent(focus);
        if (!ReferenceEquals(focus, tabs)) return;
        if (args.Key == VirtualKey.F4 && Down(VirtualKey.Shift)) return;

        if (args.Key == VirtualKey.Tab)
        {
            // Never re-enumerate an application's lazy source in an input callback.
            // Countable source collections share the native view's index contract.
            int count = tabs.TabItemsSource switch
            {
                null => tabs.TabItems.Count,
                ICollection collection => collection.Count,
                ICollection<object> collection => collection.Count,
                IReadOnlyCollection<object> collection => collection.Count,
                _ => -1
            };
            if (count < 0) return; // Other source shapes retain the SDK's native navigation.
            args.Handled = true;
            int direction = Down(VirtualKey.Shift) ? -1 : 1;
            int current = tabs.SelectedIndex;
            int index = current >= 0 && current < count ? current : direction > 0 ? -1 : 0;
            for (int visited = 0; visited < count; visited++)
            {
                index += direction;
                if (index < 0) index = count - 1;
                else if (index >= count) index = 0;
                if (tabs.ContainerFromIndex(index) is TabViewItem { IsEnabled: true, Visibility: Visibility.Visible })
                { tabs.SelectedIndex = index; break; }
            }
        }
        else
        {
            args.Handled = true; // One owner; do not also invoke the native close accelerator.
            int index = tabs.SelectedIndex;
            if (index < 0 || tabs.SelectedItem is not { } item || tabs.ContainerFromIndex(index) is not TabViewItem { IsEnabled: true, IsClosable: true, Visibility: Visibility.Visible }) return;
            var command = GetCloseCommand(tabs);
            if (command?.CanExecute(item) == true) command.Execute(item);
        }
    }
}
