using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Opt-in native feedback behavior used by the industrial presets.</summary>
public static class NativeFeedback
{
    public static readonly DependencyProperty RefreshInfoBarThemeProperty = DependencyProperty.RegisterAttached(
        "RefreshInfoBarTheme", typeof(bool), typeof(NativeFeedback), new PropertyMetadata(false, OnRefreshChanged));

    public static bool GetRefreshInfoBarTheme(InfoBar element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(RefreshInfoBarThemeProperty);
    }
    public static void SetRefreshInfoBarTheme(InfoBar element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RefreshInfoBarThemeProperty, value);
    }
    private static void OnRefreshChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not InfoBar bar)
            throw new ArgumentException("RefreshInfoBarTheme applies to native InfoBar controls.");
        if ((bool)args.OldValue)
        {
            bar.Loaded -= OnLoaded;
            bar.ActualThemeChanged -= OnThemeChanged;
        }
        if ((bool)args.NewValue)
        {
            bar.Loaded += OnLoaded;
            bar.ActualThemeChanged += OnThemeChanged;
            Refresh(bar);
        }
    }
    private static void OnLoaded(object sender, RoutedEventArgs args) => Refresh((InfoBar)sender);
    private static void OnThemeChanged(FrameworkElement sender, object args) => Refresh((InfoBar)sender);
    private static void Refresh(InfoBar bar)
    {
        if (!bar.IsLoaded) return;
        bar.ApplyTemplate();
        string state = bar.Severity switch
        {
            InfoBarSeverity.Error => "Error",
            InfoBarSeverity.Warning => "Warning",
            InfoBarSeverity.Success => "Success",
            _ => "Informational"
        };
        // An off-tree theme change can leave the existing native severity setter's brush
        // in the old theme. Re-enter that group after attachment. No bound property,
        // resource brush, close/foreground state or application command is changed.
        VisualStateManager.GoToState(bar, state == "Informational" ? "Error" : "Informational", false);
        VisualStateManager.GoToState(bar, state, false);
    }
}
