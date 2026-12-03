using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

public enum IndustrialViewState { Content, Empty, Busy, Error }

/// <summary>Displays a consumer-owned loading state without starting work or changing its state binding.</summary>
public class IndustrialStateView : ContentControl
{
    public static readonly DependencyProperty FeedbackPaddingProperty = DependencyProperty.Register(nameof(FeedbackPadding), typeof(Thickness), typeof(IndustrialStateView), new PropertyMetadata(default(Thickness)));
    /// <summary>Inset for loading, empty and error feedback only. Content keeps its own full viewport.</summary>
    public Thickness FeedbackPadding { get => (Thickness)GetValue(FeedbackPaddingProperty); set => SetValue(FeedbackPaddingProperty, value); }
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialStateView), new PropertyMetadata(IndustrialViewState.Empty, OnPresentationChanged));
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    public static readonly DependencyProperty RetryLabelProperty = DependencyProperty.Register(nameof(RetryLabel), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    public static readonly DependencyProperty IsRetryEnabledProperty = DependencyProperty.Register(nameof(IsRetryEnabled), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(true, OnPresentationChanged));
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialStateView), new PropertyMetadata(null, OnPresentationChanged));
    public static readonly DependencyProperty RetryCommandParameterProperty = DependencyProperty.Register(nameof(RetryCommandParameter), typeof(object), typeof(IndustrialStateView), new PropertyMetadata(null));
    public static readonly DependencyProperty EffectiveTitleProperty = DependencyProperty.Register(nameof(EffectiveTitle), typeof(string), typeof(IndustrialStateView), new PropertyMetadata(""));
    public static readonly DependencyProperty EffectiveRetryLabelProperty = DependencyProperty.Register(nameof(EffectiveRetryLabel), typeof(string), typeof(IndustrialStateView), new PropertyMetadata(""));
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(false));
    public static readonly DependencyProperty CanRetryProperty = DependencyProperty.Register(nameof(CanRetry), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(false));
    private Button? _retry;
    private EventHandler? _retryRequested;
    private IndustrialViewState _announcedState = IndustrialViewState.Empty;
    private string _announcedDescription = "";

    public IndustrialStateView()
    {
        DefaultStyleKey = typeof(IndustrialStateView);
        Loaded += (_, _) => UpdatePresentation();
        Unloaded += (_, _) => UpdatePresentation();
        UpdatePresentation();
    }
    public IndustrialViewState State
    {
        get => (IndustrialViewState)GetValue(StateProperty);
        set { if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(StateProperty, value); }
    }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public string RetryLabel { get => (string)GetValue(RetryLabelProperty); set => SetValue(RetryLabelProperty, value); }
    public bool IsRetryEnabled { get => (bool)GetValue(IsRetryEnabledProperty); set => SetValue(IsRetryEnabledProperty, value); }
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    public object? RetryCommandParameter { get => GetValue(RetryCommandParameterProperty); set => SetValue(RetryCommandParameterProperty, value); }
    public string EffectiveTitle => (string)GetValue(EffectiveTitleProperty);
    public string EffectiveRetryLabel => (string)GetValue(EffectiveRetryLabelProperty);
    public bool IsBusy => (bool)GetValue(IsBusyProperty);
    public bool CanRetry => (bool)GetValue(CanRetryProperty);

    /// <summary>Raised on the UI thread for an enabled error-state retry when RetryCommand is null.</summary>
    public event EventHandler? RetryRequested
    {
        add { _retryRequested += value; UpdatePresentation(); }
        remove { _retryRequested -= value; UpdatePresentation(); }
    }

    protected override void OnApplyTemplate()
    {
        if (_retry is not null)
        {
            _retry.Click -= OnRetry;
            _retry.ClearValue(Button.CommandProperty);
            _retry.ClearValue(Button.CommandParameterProperty);
            _retry.IsEnabled = false;
        }
        base.OnApplyTemplate();
        _retry = GetTemplateChild("PART_Retry") as Button;
        if (_retry is not null)
        {
            _retry.SetBinding(Button.CommandProperty, new Binding { Source = this, Path = new PropertyPath(nameof(RetryCommand)) });
            _retry.SetBinding(Button.CommandParameterProperty, new Binding { Source = this, Path = new PropertyPath(nameof(RetryCommandParameter)) });
            _retry.SetBinding(IsEnabledProperty, new Binding { Source = this, Path = new PropertyPath(nameof(CanRetry)) });
            _retry.Click += OnRetry;
        }
        UpdatePresentation();
    }
    private void OnRetry(object sender, RoutedEventArgs args)
    {
        if (CanRetry && IsEnabled && RetryCommand is null)
            _retryRequested?.Invoke(this, EventArgs.Empty);
    }
    private static void OnPresentationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialStateView)sender).UpdatePresentation();
    private void UpdatePresentation()
    {
        string previous = EffectiveTitle;
        bool stateChanged = _announcedState != State;
        string previousDescription = _announcedDescription;
        _announcedState = State;
        _announcedDescription = Description;
        string title = !string.IsNullOrWhiteSpace(Title) ? Title : State switch
        {
            IndustrialViewState.Empty => ControlsText.Get("StateEmptyTitle"),
            IndustrialViewState.Busy => ControlsText.Get("StateBusyTitle"),
            IndustrialViewState.Error => ControlsText.Get("StateErrorTitle"),
            _ => ""
        };
        SetValue(EffectiveTitleProperty, title);
        SetValue(EffectiveRetryLabelProperty, string.IsNullOrWhiteSpace(RetryLabel) ? ControlsText.Get("StateRetry") : RetryLabel);
        SetValue(IsBusyProperty, IsLoaded && State == IndustrialViewState.Busy);
        SetValue(CanRetryProperty, IsLoaded && State == IndustrialViewState.Error && IsRetryEnabled
            && (RetryCommand is not null || _retryRequested is not null));
        VisualStateManager.GoToState(this, "State" + State, useTransitions: false);
        if (FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (previous != title && string.IsNullOrEmpty(AutomationProperties.GetName(this)))
                peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, title);
            if (previousDescription != Description && string.IsNullOrEmpty(AutomationProperties.GetHelpText(this)))
                peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, previousDescription, Description);
            if (IsLoaded && (previous != title || stateChanged || previousDescription != Description)
                && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off)
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new StateViewPeer(this);
    private sealed class StateViewPeer(IndustrialStateView owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialStateView);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.EffectiveTitle : base.GetNameCore();
        protected override string GetHelpTextCore() => string.IsNullOrEmpty(AutomationProperties.GetHelpText(owner)) ? owner.Description : base.GetHelpTextCore();
        protected override string GetItemStatusCore() => string.IsNullOrEmpty(AutomationProperties.GetItemStatus(owner)) ? owner.State switch
        {
            IndustrialViewState.Empty => ControlsText.Get("StateEmptyTitle"),
            IndustrialViewState.Busy => ControlsText.Get("StateBusyTitle"),
            IndustrialViewState.Error => ControlsText.Get("StateErrorTitle"),
            _ => ""
        } : base.GetItemStatusCore();
    }
}
