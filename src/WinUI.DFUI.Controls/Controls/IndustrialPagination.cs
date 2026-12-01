using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Displays consumer-owned, zero-based paging state and requests a page without changing its binding.</summary>
public class IndustrialPagination : Control
{
    public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(nameof(PageIndex), typeof(int), typeof(IndustrialPagination), new PropertyMetadata(0, OnChanged));
    public static readonly DependencyProperty PageCountProperty = DependencyProperty.Register(nameof(PageCount), typeof(int), typeof(IndustrialPagination), new PropertyMetadata(0, OnChanged));
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false, OnChanged));
    public static readonly DependencyProperty RequestCommandProperty = DependencyProperty.Register(nameof(RequestCommand), typeof(object), typeof(IndustrialPagination), new PropertyMetadata(null, OnChanged));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    public static readonly DependencyProperty PreviousLabelProperty = DependencyProperty.Register(nameof(PreviousLabel), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    public static readonly DependencyProperty NextLabelProperty = DependencyProperty.Register(nameof(NextLabel), typeof(string), typeof(IndustrialPagination), new PropertyMetadata(""));
    public static readonly DependencyProperty CanPreviousProperty = DependencyProperty.Register(nameof(CanPrevious), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false));
    public static readonly DependencyProperty CanNextProperty = DependencyProperty.Register(nameof(CanNext), typeof(bool), typeof(IndustrialPagination), new PropertyMetadata(false));
    private readonly RelayCommand _previousCommand, _nextCommand;
    private Button? _previous, _next;
    private ICommand? _observedCommand;
    private bool _attached;
    private EventHandler<int>? _pageRequested;

    public IndustrialPagination()
    {
        DefaultStyleKey = typeof(IndustrialPagination);
        _previousCommand = new(() => Request(PageIndex - 1), () => CanPrevious);
        _nextCommand = new(() => Request(PageIndex + 1), () => CanNext);
        Loaded += (_, _) => { _attached = true; UpdatePresentation(); };
        Unloaded += (_, _) => { _attached = false; UpdatePresentation(); };
        IsEnabledChanged += (_, _) => UpdatePresentation();
        UpdatePresentation();
    }
    public int PageIndex { get => (int)GetValue(PageIndexProperty); set => SetValue(PageIndexProperty, value); }
    public int PageCount { get => (int)GetValue(PageCountProperty); set => SetValue(PageCountProperty, value); }
    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    public ICommand? RequestCommand { get => (ICommand?)GetValue(RequestCommandProperty); set => SetValue(RequestCommandProperty, value); }
    public string StatusText => (string)GetValue(StatusTextProperty);
    public string PreviousLabel => (string)GetValue(PreviousLabelProperty);
    public string NextLabel => (string)GetValue(NextLabelProperty);
    public bool CanPrevious => (bool)GetValue(CanPreviousProperty);
    public bool CanNext => (bool)GetValue(CanNextProperty);
    /// <summary>Raised on the UI thread with a zero-based target only when RequestCommand is null.</summary>
    public event EventHandler<int>? PageRequested
    {
        add { _pageRequested += value; UpdatePresentation(); }
        remove { _pageRequested -= value; UpdatePresentation(); }
    }
    protected override void OnApplyTemplate()
    {
        var previous = _previous; var next = _next;
        base.OnApplyTemplate();
        _previous = GetTemplateChild("PART_Previous") as Button;
        _next = GetTemplateChild("PART_Next") as Button;
        if (!ReferenceEquals(previous, _previous) && !ReferenceEquals(previous, _next)) Detach(previous);
        if (!ReferenceEquals(next, _previous) && !ReferenceEquals(next, _next)) Detach(next);
        if (_previous is not null) _previous.Command = _previousCommand;
        if (_next is not null) _next.Command = _nextCommand;
        UpdatePresentation();
    }
    private static void Detach(Button? button)
    {
        if (button is null) return;
        button.ClearValue(Button.CommandProperty);
        button.ClearValue(Button.CommandParameterProperty);
        button.IsEnabled = false;
    }
    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialPagination)sender).UpdatePresentation();
    private void OnCanExecuteChanged(object? sender, EventArgs args) => UpdatePresentation();
    private bool CanRequest(int target) => _attached && IsLoaded && IsEnabled && !IsBusy && PageCount > 0
        && PageIndex >= 0 && PageIndex < PageCount && target >= 0 && target < PageCount
        && (RequestCommand is { } command ? command.CanExecute(target) : _pageRequested is not null);
    private void Request(int target)
    {
        if (!CanRequest(target)) return;
        if (RequestCommand is { } command) command.Execute(target);
        else _pageRequested?.Invoke(this, target);
    }
    private void UpdatePresentation()
    {
        var command = _attached ? RequestCommand : null;
        if (!ReferenceEquals(_observedCommand, command))
        {
            if (_observedCommand is not null) _observedCommand.CanExecuteChanged -= OnCanExecuteChanged;
            _observedCommand = command;
            if (_observedCommand is not null) _observedCommand.CanExecuteChanged += OnCanExecuteChanged;
        }
        string previous = StatusText;
        string status = PageCount == 0 && PageIndex == 0 ? ControlsText.Get("PaginationEmpty")
            : PageCount < 0 || PageIndex < 0 || PageIndex >= PageCount ? ControlsText.Get("PaginationInvalid")
            : string.Format(CultureInfo.CurrentCulture, ControlsText.Get("PaginationPosition"), PageIndex + 1, PageCount);
        SetValue(StatusTextProperty, status);
        SetValue(PreviousLabelProperty, ControlsText.Get("PaginationPrevious"));
        SetValue(NextLabelProperty, ControlsText.Get("PaginationNext"));
        SetValue(CanPreviousProperty, PageIndex > 0 && CanRequest(PageIndex - 1));
        SetValue(CanNextProperty, PageIndex < int.MaxValue && CanRequest(PageIndex + 1));
        _previousCommand?.NotifyCanExecuteChanged(); _nextCommand?.NotifyCanExecuteChanged();
        if (previous != status && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this))) peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, status);
            if (IsLoaded && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new PaginationPeer(this);
    private sealed class PaginationPeer(IndustrialPagination owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialPagination);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.StatusText : base.GetNameCore();
        protected override string GetItemStatusCore() => owner.IsBusy ? ControlsText.Get("PaginationBusy") : owner.StatusText;
    }
}
