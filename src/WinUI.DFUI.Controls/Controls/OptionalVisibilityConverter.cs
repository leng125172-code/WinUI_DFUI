using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

internal sealed class OptionalVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        (value is true || (value is string text && !string.IsNullOrWhiteSpace(text)))
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException("Optional control visibility is a one-way binding.");
}
