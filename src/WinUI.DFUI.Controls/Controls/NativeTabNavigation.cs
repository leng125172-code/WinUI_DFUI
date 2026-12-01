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

/// <summary>Opt-in document shortcuts scoped to a native TabView, including its content editors.</summary>
public static class NativeTabNavigation
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(NativeTabNavigation), new PropertyMetadata(false, OnEnabledChanged));
    public static readonly DependencyProperty CloseCommandProperty = DependencyProperty.RegisterAttached(
        "CloseCommand", typeof(ICommand), typeof(NativeTabNavigation), new PropertyMetadata(null));

    public static bool GetIsEnabled(TabView element)
    { ArgumentNullException.ThrowIfNull(element); return (bool)element.GetValue(IsEnabledProperty); }
    public static void SetIsEnabled(TabView element, bool value)
    { ArgumentNullException.ThrowIfNull(element); element.SetValue(IsEnabledProperty, value); }
    public static ICommand? GetCloseCommand(TabView element)
    { ArgumentNullException.ThrowIfNull(element); return (ICommand?)element.GetValue(CloseCommandProperty); }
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

        IEnumerable? source = tabs.TabItemsSource is null ? tabs.TabItems : tabs.TabItemsSource as IEnumerable;
        if (source is null) return;
        var items = source.Cast<object>().ToArray();
        args.Handled = true; // One owner; the built-in accelerator must not execute a second action.
        if (args.Key == VirtualKey.Tab)
        {
            int direction = Down(VirtualKey.Shift) ? -1 : 1;
            int current = tabs.SelectedIndex;
            int index = current >= 0 && current < items.Length ? current : direction > 0 ? -1 : 0;
            for (int visited = 0; visited < items.Length; visited++)
            {
                index += direction;
                if (index < 0) index = items.Length - 1;
                else if (index >= items.Length) index = 0;
                if (tabs.ContainerFromIndex(index) is TabViewItem { IsEnabled: true, Visibility: Visibility.Visible })
                { tabs.SelectedIndex = index; break; }
            }
        }
        else
        {
            int index = tabs.SelectedIndex;
            if (index < 0 || index >= items.Length || tabs.ContainerFromIndex(index) is not TabViewItem { IsEnabled: true, IsClosable: true, Visibility: Visibility.Visible }) return;
            var command = GetCloseCommand(tabs);
            if (command?.CanExecute(items[index]) == true) command.Execute(items[index]);
        }
    }
}
