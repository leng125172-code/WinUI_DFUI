using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

// Keep content space available at the column model's supported 24-DIP minimum.
internal sealed class TableCellPaddingConverter : IValueConverter
{
    internal static readonly TableCellPaddingConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        double inset = value is double width && width < 48 ? 4 : 12;
        return new Thickness(inset, 8, inset, 8);
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
