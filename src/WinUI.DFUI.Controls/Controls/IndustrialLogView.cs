using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Logging;
namespace WinUI.DFUI.Controls;

/// <summary>Native virtualizing log list and selectable detail text. The application owns collection, filters and clipboard access.</summary>
public class IndustrialLogView : IndustrialDataList
{
    public static readonly DependencyProperty CopyCommandProperty = DependencyProperty.Register(nameof(CopyCommand), typeof(object), typeof(IndustrialLogView), new PropertyMetadata(null, OnChanged));
    public static readonly DependencyProperty DetailTextProperty = DependencyProperty.Register(nameof(DetailText), typeof(string), typeof(IndustrialLogView), new PropertyMetadata(""));
    public static readonly DependencyProperty CopyLabelProperty = DependencyProperty.Register(nameof(CopyLabel), typeof(string), typeof(IndustrialLogView), new PropertyMetadata(""));
    private readonly RelayCommand _copy;
    private ICommand? _observed;
    private Button? _button;
    private TextBox? _detail;
    private bool _attached;
    public IndustrialLogView()
    {
        DefaultStyleKey = typeof(IndustrialLogView);
        _copy = new(() => { if (CanCopy()) CopyCommand!.Execute(SelectedItem); }, CanCopy);
        RegisterPropertyChangedCallback(SelectedItemProperty, (_, _) => Refresh());
        RegisterPropertyChangedCallback(StateProperty, (_, _) => Refresh());
        Loaded += (_, _) => { _attached = true; Refresh(); };
        Unloaded += (_, _) => { _attached = false; Refresh(); };
        IsEnabledChanged += (_, _) => Refresh();
        SetValue(CopyLabelProperty, ControlsText.Get("LogCopy"));
    }
    public ICommand? CopyCommand { get => (ICommand?)GetValue(CopyCommandProperty); set => SetValue(CopyCommandProperty, value); }
    public string DetailText => (string)GetValue(DetailTextProperty);
    public string CopyLabel => (string)GetValue(CopyLabelProperty);
    protected override void OnApplyTemplate()
    {
        var oldButton = _button; var oldDetail = _detail;
        base.OnApplyTemplate(); _button = GetTemplateChild("PART_Copy") as Button; _detail = GetTemplateChild("PART_Detail") as TextBox;
        if (oldButton is not null && !ReferenceEquals(oldButton, _button)) { oldButton.ClearValue(Button.CommandProperty); oldButton.IsEnabled = false; }
        if (oldDetail is not null && !ReferenceEquals(oldDetail, _detail)) oldDetail.ClearValue(TextBox.TextProperty);
        if (_button is not null) _button.Command = _copy;
        Refresh();
    }
    private bool CanCopy() => _attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content && SelectedItem is DfuiLogEntry entry && CopyCommand is { } command && command.CanExecute(entry);
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialLogView)owner).Refresh();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        var command = _attached ? CopyCommand : null;
        if (!ReferenceEquals(command, _observed))
        { if (_observed is not null) _observed.CanExecuteChanged -= OnCanExecuteChanged; _observed = command; if (_observed is not null) _observed.CanExecuteChanged += OnCanExecuteChanged; }
        SetValue(DetailTextProperty, SelectedItem is DfuiLogEntry entry ? entry.Detail : "");
        _copy?.NotifyCanExecuteChanged();
    }
}
