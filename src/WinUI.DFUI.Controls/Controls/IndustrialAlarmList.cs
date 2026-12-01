using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;
namespace WinUI.DFUI.Controls;

/// <summary>Native virtualizing alarm list with details and explicit application-owned acknowledgment.</summary>
public class IndustrialAlarmList : IndustrialDataList
{
    public static readonly DependencyProperty AcknowledgeCommandProperty = DependencyProperty.Register(nameof(AcknowledgeCommand), typeof(object), typeof(IndustrialAlarmList), new PropertyMetadata(null, OnChanged));
    public static readonly DependencyProperty DetailTextProperty = DependencyProperty.Register(nameof(DetailText), typeof(string), typeof(IndustrialAlarmList), new PropertyMetadata(""));
    public static readonly DependencyProperty AcknowledgeLabelProperty = DependencyProperty.Register(nameof(AcknowledgeLabel), typeof(string), typeof(IndustrialAlarmList), new PropertyMetadata(""));
    private readonly RelayCommand _acknowledge;
    private ICommand? _observed;
    private Button? _button;
    private TextBox? _detail;
    private bool _attached;
    public IndustrialAlarmList()
    {
        DefaultStyleKey = typeof(IndustrialAlarmList);
        _acknowledge = new(() => { if (CanAcknowledge()) AcknowledgeCommand!.Execute(SelectedItem); }, CanAcknowledge);
        RegisterPropertyChangedCallback(SelectedItemProperty, (_, _) => Refresh());
        RegisterPropertyChangedCallback(StateProperty, (_, _) => Refresh());
        Loaded += (_, _) => { _attached = true; Refresh(); };
        Unloaded += (_, _) => { _attached = false; Refresh(); };
        IsEnabledChanged += (_, _) => Refresh();
        SetValue(AcknowledgeLabelProperty, ControlsText.Get("AlarmAcknowledge"));
    }
    public ICommand? AcknowledgeCommand { get => (ICommand?)GetValue(AcknowledgeCommandProperty); set => SetValue(AcknowledgeCommandProperty, value); }
    public string DetailText => (string)GetValue(DetailTextProperty);
    public string AcknowledgeLabel => (string)GetValue(AcknowledgeLabelProperty);
    protected override void OnApplyTemplate()
    {
        var oldButton = _button; var oldDetail = _detail;
        base.OnApplyTemplate(); _button = GetTemplateChild("PART_Acknowledge") as Button; _detail = GetTemplateChild("PART_Detail") as TextBox;
        if (oldButton is not null && !ReferenceEquals(oldButton, _button)) { oldButton.ClearValue(Button.CommandProperty); oldButton.IsEnabled = false; }
        if (oldDetail is not null && !ReferenceEquals(oldDetail, _detail)) oldDetail.ClearValue(TextBox.TextProperty);
        if (_button is not null) _button.Command = _acknowledge;
        Refresh();
    }
    private bool CanAcknowledge() => _attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content && SelectedItem is DfuiAlarmOccurrence { IsAcknowledged: false } entry && AcknowledgeCommand is { } command && command.CanExecute(entry);
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialAlarmList)owner).Refresh();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        var command = _attached ? AcknowledgeCommand : null;
        if (!ReferenceEquals(command, _observed))
        { if (_observed is not null) _observed.CanExecuteChanged -= OnCanExecuteChanged; _observed = command; if (_observed is not null) _observed.CanExecuteChanged += OnCanExecuteChanged; }
        SetValue(DetailTextProperty, SelectedItem is DfuiAlarmOccurrence entry ? entry.Detail : "");
        _acknowledge?.NotifyCanExecuteChanged();
    }
}
