using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class InputGalleryPage : Page, IWorkbenchPage
{
    public InputGalleryPage() => InitializeComponent();
    public void SetViewportWidth(double width)
    {
        GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
        bool narrow = width < 900;
        FieldsSecondColumn.Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        FrameworkElement[] items = [Station, Password, Quantity, Suggestion, Date, Calendar, Time, Mode, Inspection, Automatic, Priority, RadioGroup, Speed, Disabled];
        int rows = narrow ? items.Length : (items.Length + 1) / 2;
        if (Fields.RowDefinitions.Count != rows)
        {
            Fields.RowDefinitions.Clear();
            for (int index = 0; index < rows; index++)
                Fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }
        for (int index = 0; index < items.Length; index++)
        {
            Grid.SetColumn(items[index], narrow ? 0 : index % 2);
            Grid.SetRow(items[index], narrow ? index : index / 2);
        }
    }
    private void OnSuggestionTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput && DataContext is InputGalleryViewModel model)
            sender.ItemsSource = model.Devices.Where(item => item.Contains(sender.Text, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    private void OnSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args) => sender.Text = args.SelectedItem.ToString();
}
