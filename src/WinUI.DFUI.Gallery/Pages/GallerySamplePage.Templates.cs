using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GallerySamplePage
{
    private GalleryTemplateCommand _template = new();
    private TextBox? _projectName, _packageVersion, _commandText;
    private ComboBox? _templateChoice;
    private CheckBox? _sqlite, _hmi, _demoAuth, _withAuth;
    private TextBlock? _templateStatus;
    private bool _buildingGenerator;

    private void CreateCommandGenerator()
    {
        _buildingGenerator = true;
        var panel = new StackPanel { Spacing = 12 };
        _templateChoice = new() { Header = _session.Get("Template"), HorizontalAlignment = HorizontalAlignment.Stretch };
        _templateChoice.Items.Add("dfui-app"); _templateChoice.Items.Add("dfui-workbench"); _templateChoice.SelectedIndex = (int)_template.Template;
        _projectName = new() { Header = _session.Get("ProjectName"), Text = _template.Name, MaxLength = 80 };
        _packageVersion = new() { Header = _session.Get("PackageVersion"), Text = _template.Version, MaxLength = 128 };
        _sqlite = new() { Content = "--with-sqlite", IsChecked = _template.WithSqlite };
        _hmi = new() { Content = "--with-hmi", IsChecked = _template.WithHmi };
        _demoAuth = new() { Content = "--demo-auth", IsChecked = _template.DemoAuth };
        _withAuth = new() { Content = "--with-auth", IsChecked = _template.WithAuth };
        _templateStatus = new() { TextWrapping = TextWrapping.Wrap };
        _commandText = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas") };
        foreach (FrameworkElement item in new FrameworkElement[] { _templateChoice, _projectName, _packageVersion, _sqlite, _hmi, _demoAuth, _withAuth, _templateStatus, _commandText }) panel.Children.Add(item);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(_projectName, "GalleryProjectName");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(_templateChoice, "GalleryTemplateChoice");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(_commandText, "GalleryGeneratedCommand");
        _templateChoice.SelectionChanged += (_, _) => UpdateCommands();
        _projectName.TextChanged += (_, _) => UpdateCommands(); _packageVersion.TextChanged += (_, _) => UpdateCommands();
        foreach (var option in new[] { _sqlite, _hmi, _demoAuth, _withAuth })
        { option.Checked += (_, _) => UpdateCommands(); option.Unchecked += (_, _) => UpdateCommands(); }
        PreviewHost.Content = panel; _buildingGenerator = false; UpdateCommands();
    }
    private void UpdateCommands()
    {
        if (_buildingGenerator || _templateChoice is null || _projectName is null || _packageVersion is null || _commandText is null || _templateStatus is null) return;
        Copied.Text = "";
        _template = new((GalleryTemplate)_templateChoice.SelectedIndex, _projectName.Text, _packageVersion.Text, _sqlite?.IsChecked == true, _hmi?.IsChecked == true, _demoAuth?.IsChecked == true, _withAuth?.IsChecked == true);
        if (_demoAuth is not null) _demoAuth.Visibility = _template.Template == GalleryTemplate.App ? Visibility.Visible : Visibility.Collapsed;
        if (_withAuth is not null) _withAuth.Visibility = _template.Template == GalleryTemplate.Workbench ? Visibility.Visible : Visibility.Collapsed;
        try
        {
            _csharp = _template.InstallCommand + "\n\n" + _template.CreateCommand;
            _commandText.Text = _csharp;
            _templateStatus.Text = _session.Get(_template.IsAvailable ? "TemplateReady" : "TemplatePending");
            Copy.IsEnabled = _template.IsAvailable;
        }
        catch (ArgumentException)
        { _csharp = ""; _commandText.Text = ""; _templateStatus.Text = _session.Get("TemplateInvalid"); Copy.IsEnabled = false; }
        ShowCode();
    }
}
