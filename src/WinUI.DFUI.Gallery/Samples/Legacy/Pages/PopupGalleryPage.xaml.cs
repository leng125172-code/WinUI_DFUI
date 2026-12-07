using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class PopupGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private ContentDialog? _dialog;
    private PopupGalleryViewModel Model => (PopupGalleryViewModel)DataContext;
    public PopupGalleryPage() => InitializeComponent();
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    public void OnNavigatedFrom(DfuiNavigationContext context)
    {
        _navigation = null;
        EditorFlyout.Hide(); ActionMenu.Hide(); ContextMenu.Hide(); Hint.IsOpen = false; _dialog?.Hide();
    }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnDialog(object sender, RoutedEventArgs args)
    {
        if (_dialog is not null) return;
        var editor = new TextBox { Header = "工位编号", Style = (Style)Application.Current.Resources["DfTextBox"] };
        AutomationProperties.SetAutomationId(editor, "PopupDialogEditor");
        var dialog = new ContentDialog { XamlRoot = XamlRoot, RequestedTheme = ActualTheme,
            Style = (Style)Application.Current.Resources["DfContentDialog"], Title = "保存工位记录",
            TitleTemplate = (DataTemplate)Application.Current.Resources["DfContentDialogTitleTemplate"], Content = editor,
            PrimaryButtonText = "保存", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Primary, IsPrimaryButtonEnabled = false };
        AutomationProperties.SetAutomationId(dialog, "PopupDialog");
        editor.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(editor.Text);
        _dialog = dialog;
        try
        {
            var result = await dialog.ShowAsync();
            Model.Outcome = result == ContentDialogResult.Primary ? "对话框：已保存 " + editor.Text : "对话框：已取消";
        }
        finally { if (ReferenceEquals(_dialog, dialog)) _dialog = null; }
    }
    private void OnFlyoutOpening(object sender, object args) => FlyoutContent.DataContext = DataContext;
    private void OnApplyNote(object sender, RoutedEventArgs args) { Model.Outcome = "浮层：" + Model.Note; EditorFlyout.Hide(); }
    private void OnMenuOpening(object sender, object args)
    {
        foreach (var item in ((MenuFlyout)sender).Items) BindMenu(item);
    }
    private void BindMenu(MenuFlyoutItemBase item)
    {
        item.DataContext = DataContext;
        if (item is MenuFlyoutSubItem sub) foreach (var child in sub.Items) BindMenu(child);
    }
    private void OnTooltip(object sender, RoutedEventArgs args)
    { Hint.PlacementTarget = TooltipButton; Hint.RequestedTheme = ActualTheme; Hint.IsOpen = !Hint.IsOpen; }
}
