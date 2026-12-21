// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.Templates.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.Templates 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySamplePage.Templates in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.Templates。
//                          Map view data and interaction results to GallerySamplePage.Templates.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Gallery.Models;
using Windows.ApplicationModel.DataTransfer;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.Templates 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GallerySamplePage.Templates in Pages.</para>
/// </summary>
public sealed partial class GallerySamplePage
{
    private GalleryTemplateCommand _template = new();
    private TextBox? _projectName, _packageVersion, _installCommand, _createCommand;
    private ComboBox? _templateChoice;
    private CheckBox? _sqlite, _hmi, _demoAuth, _withAuth;
    private TextBlock? _templateStatus, _templateCopied;
    private Button? _templateCopy;
    private Grid? _generatorRoot;
    private bool _buildingGenerator;

    private void CreateCommandGenerator()
    {
        _buildingGenerator = true;
        var root = (Grid)XamlReader.Load("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  ColumnSpacing="24" RowSpacing="20">
              <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition x:Name="CommandColumn" Width="1.15*"/></Grid.ColumnDefinitions>
              <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
              <StackPanel x:Name="Form" Spacing="16">
                <StackPanel Spacing="6">
                  <TextBlock x:Name="SetupTitle" FontSize="18" FontWeight="SemiBold" Style="{StaticResource DfBody}"/>
                  <TextBlock x:Name="SetupHint" TextWrapping="Wrap" Style="{StaticResource DfSecondaryText}"/>
                </StackPanel>
                <ComboBox x:Name="Choice" HorizontalAlignment="Stretch" Style="{StaticResource DfComboBox}" AutomationProperties.AutomationId="GalleryTemplateChoice"/>
                <Grid ColumnSpacing="12">
                  <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="140"/></Grid.ColumnDefinitions>
                  <TextBox x:Name="Name" MaxLength="80" Style="{StaticResource DfTextBox}" AutomationProperties.AutomationId="GalleryProjectName"/>
                  <TextBox x:Name="Version" Grid.Column="1" MaxLength="128" Style="{StaticResource DfTextBox}" AutomationProperties.AutomationId="GalleryPackageVersion"/>
                </Grid>
                <StackPanel Spacing="8">
                  <TextBlock x:Name="OptionsTitle" Style="{StaticResource DfBody}" FontWeight="SemiBold"/>
                  <Grid ColumnSpacing="12" RowSpacing="4">
                    <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>
                    <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
                    <CheckBox x:Name="Sqlite" Style="{StaticResource DfCheckBox}" AutomationProperties.AutomationId="GalleryTemplateSqlite"/>
                    <CheckBox x:Name="Hmi" Grid.Column="1" Style="{StaticResource DfCheckBox}" AutomationProperties.AutomationId="GalleryTemplateHmi"/>
                    <CheckBox x:Name="DemoAuth" Grid.Row="1" Grid.ColumnSpan="2" Style="{StaticResource DfCheckBox}" AutomationProperties.AutomationId="GalleryTemplateDemoAuth"/>
                    <CheckBox x:Name="WithAuth" Grid.Row="1" Grid.ColumnSpan="2" Style="{StaticResource DfCheckBox}" AutomationProperties.AutomationId="GalleryTemplateWithAuth"/>
                  </Grid>
                </StackPanel>
              </StackPanel>
              <Border x:Name="Commands" Grid.Column="1" BorderBrush="{ThemeResource DfLine}" BorderThickness="1" Background="{ThemeResource DfSubtleSurface}" Padding="20" VerticalAlignment="Top">
                <StackPanel Spacing="12">
                  <Grid ColumnSpacing="12">
                    <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
                    <TextBlock x:Name="CommandTitle" FontSize="18" FontWeight="SemiBold" Style="{StaticResource DfBody}" VerticalAlignment="Center"/>
                    <Button x:Name="CopyCommands" Grid.Column="1" Style="{StaticResource DfPlainButton}" AutomationProperties.AutomationId="GalleryTemplateCopy"/>
                  </Grid>
                  <TextBlock x:Name="InstallStep" Style="{StaticResource DfSecondaryText}"/>
                  <TextBox x:Name="InstallCommand" IsReadOnly="True" AcceptsReturn="True" TextWrapping="Wrap" MinHeight="52" FontFamily="Consolas" FontSize="13" Style="{StaticResource DfTextBox}" AutomationProperties.AutomationId="GalleryInstallCommand"/>
                  <TextBlock x:Name="CreateStep" Style="{StaticResource DfSecondaryText}"/>
                  <TextBox x:Name="CreateCommand" IsReadOnly="True" AcceptsReturn="True" TextWrapping="Wrap" MinHeight="76" FontFamily="Consolas" FontSize="13" Style="{StaticResource DfTextBox}" AutomationProperties.AutomationId="GalleryCreateCommand"/>
                  <TextBlock x:Name="Status" TextWrapping="Wrap" Style="{StaticResource DfSecondaryText}" AutomationProperties.LiveSetting="Polite" AutomationProperties.AutomationId="GalleryTemplateStatus"/>
                  <TextBlock x:Name="Copied" Style="{StaticResource DfSecondaryText}" AutomationProperties.LiveSetting="Polite" AutomationProperties.AutomationId="GalleryTemplateCopied"/>
                </StackPanel>
              </Border>
            </Grid>
            """);
        _generatorRoot = root;
        T Find<T>(string name) where T : FrameworkElement => (T)root.FindName(name);
        foreach (var (name, key) in new[] { ("SetupTitle", "TemplateSetupTitle"), ("SetupHint", "TemplateSetupHint"),
            ("OptionsTitle", "TemplateOptionsTitle"), ("CommandTitle", "TemplateCommandTitle"), ("InstallStep", "TemplateInstallStep"), ("CreateStep", "TemplateCreateStep") })
            Find<TextBlock>(name).Text = _session.Get(key);
        _templateChoice = Find<ComboBox>("Choice"); _templateChoice.Header = _session.Get("Template");
        _templateChoice.Items.Add("dfui-app"); _templateChoice.Items.Add("dfui-workbench"); _templateChoice.SelectedIndex = (int)_template.Template;
        _projectName = Find<TextBox>("Name"); _projectName.Header = _session.Get("ProjectName"); _projectName.Text = _template.Name;
        _packageVersion = Find<TextBox>("Version"); _packageVersion.Header = _session.Get("PackageVersion"); _packageVersion.Text = _template.Version;
        _sqlite = Find<CheckBox>("Sqlite"); _sqlite.Content = _session.Get("TemplateSqlite"); _sqlite.IsChecked = _template.WithSqlite;
        _hmi = Find<CheckBox>("Hmi"); _hmi.Content = _session.Get("TemplateHmi"); _hmi.IsChecked = _template.WithHmi;
        _demoAuth = Find<CheckBox>("DemoAuth"); _demoAuth.Content = _session.Get("TemplateDemoAuth"); _demoAuth.IsChecked = _template.DemoAuth;
        _withAuth = Find<CheckBox>("WithAuth"); _withAuth.Content = _session.Get("TemplateWithAuth"); _withAuth.IsChecked = _template.WithAuth;
        _templateStatus = Find<TextBlock>("Status"); _templateCopied = Find<TextBlock>("Copied");
        _installCommand = Find<TextBox>("InstallCommand"); _createCommand = Find<TextBox>("CreateCommand");
        AutomationProperties.SetName(_installCommand, _session.Get("TemplateInstallStep")); AutomationProperties.SetName(_createCommand, _session.Get("TemplateCreateStep"));
        _templateCopy = Find<Button>("CopyCommands"); _templateCopy.Content = _session.Get("TemplateCopyCommands"); _templateCopy.Click += OnCopyTemplateCommands;
        _templateChoice.SelectionChanged += (_, _) => UpdateCommands();
        _projectName.TextChanged += (_, _) => UpdateCommands(); _packageVersion.TextChanged += (_, _) => UpdateCommands();
        foreach (var option in new[] { _sqlite, _hmi, _demoAuth, _withAuth })
        { option.Checked += (_, _) => UpdateCommands(); option.Unchecked += (_, _) => UpdateCommands(); }
        var form = Find<StackPanel>("Form"); var commands = Find<Border>("Commands"); var column = (ColumnDefinition)root.FindName("CommandColumn");
        root.SizeChanged += (_, args) =>
        {
            bool compact = args.NewSize.Width < 760;
            column.Width = compact ? new GridLength(0) : new GridLength(1.15, GridUnitType.Star);
            Grid.SetColumnSpan(form, compact ? 2 : 1); Grid.SetColumn(commands, compact ? 0 : 1);
            Grid.SetColumnSpan(commands, compact ? 2 : 1); Grid.SetRow(commands, compact ? 1 : 0);
            root.ColumnSpacing = compact ? 0 : 24; root.RowSpacing = compact ? 20 : 0;
        };
        FrameworkElement? viewport = null;
        SizeChangedEventHandler resize = (_, _) =>
        {
            if (ReferenceEquals(_generatorRoot, root) && viewport is not null)
                PreviewLayout.Width = Math.Min(1120, viewport.ActualWidth);
        };
        root.Loaded += (_, _) =>
        {
            if (!ReferenceEquals(_generatorRoot, root)) return;
            viewport = PreviewLayout.Parent as FrameworkElement;
            if (viewport is not null)
            {
                viewport.SizeChanged += resize;
                PreviewLayout.Width = Math.Min(1120, viewport.ActualWidth);
            }
            PreviewLayout.MaxWidth = 1120; PreviewLayout.HorizontalAlignment = HorizontalAlignment.Left;
            CodeSection.Visibility = Visibility.Collapsed;
        };
        root.Unloaded += (_, _) =>
        {
            if (viewport is not null) viewport.SizeChanged -= resize;
            if (!ReferenceEquals(_generatorRoot, root)) return;
            _generatorRoot = null; PreviewLayout.MaxWidth = double.PositiveInfinity;
            PreviewLayout.Width = double.NaN;
            PreviewLayout.HorizontalAlignment = HorizontalAlignment.Stretch; CodeSection.Visibility = Visibility.Visible;
        };
        PreviewHost.Content = root; _buildingGenerator = false; UpdateCommands();
    }
    private void UpdateCommands()
    {
        if (_buildingGenerator || _templateChoice is null || _projectName is null || _packageVersion is null || _installCommand is null || _createCommand is null || _templateStatus is null || _templateCopy is null || _templateCopied is null) return;
        Copied.Text = _templateCopied.Text = "";
        _template = new((GalleryTemplate)_templateChoice.SelectedIndex, _projectName.Text, _packageVersion.Text, _sqlite?.IsChecked == true, _hmi?.IsChecked == true, _demoAuth?.IsChecked == true, _withAuth?.IsChecked == true);
        if (_demoAuth is not null) _demoAuth.Visibility = _template.Template == GalleryTemplate.App ? Visibility.Visible : Visibility.Collapsed;
        if (_withAuth is not null) _withAuth.Visibility = _template.Template == GalleryTemplate.Workbench ? Visibility.Visible : Visibility.Collapsed;
        try
        {
            _installCommand.Text = _template.InstallCommand; _createCommand.Text = _template.CreateCommand;
            _csharp = _installCommand.Text + "\n\n" + _createCommand.Text;
            _templateStatus.Text = _session.Get(_template.IsAvailable ? "TemplateReady" : "TemplatePending");
            Copy.IsEnabled = _templateCopy.IsEnabled = _template.IsAvailable;
        }
        catch (ArgumentException)
        { _csharp = _installCommand.Text = _createCommand.Text = ""; _templateStatus.Text = _session.Get("TemplateInvalid"); Copy.IsEnabled = _templateCopy.IsEnabled = false; }
        ShowCode();
    }
    private void OnCopyTemplateCommands(object sender, RoutedEventArgs args)
    {
        if (_templateCopy?.IsEnabled != true || _templateCopied is null || _csharp.Length == 0) return;
        try
        {
            _templateCopy.Focus(FocusState.Programmatic);
            var data = new DataPackage(); data.SetText(_csharp); Clipboard.SetContent(data);
            _templateCopied.Text = _session.Get("Copied");
        }
        catch (Exception error) { _logger.LogWarning(error, "Template command copy failed"); _templateCopied.Text = _session.Get("Failed"); }
    }
}
