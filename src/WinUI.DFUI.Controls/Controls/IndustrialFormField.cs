using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace WinUI.DFUI.Controls;

/// <summary>Presents an application-owned editor, label and validation error without replacing editor bindings.</summary>
public class IndustrialFormField : ContentControl
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    public static readonly DependencyProperty ErrorProperty = DependencyProperty.Register(nameof(Error), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    public static readonly DependencyProperty IsRequiredProperty = DependencyProperty.Register(nameof(IsRequired), typeof(bool), typeof(IndustrialFormField), new PropertyMetadata(false, OnChanged));
    public IndustrialFormField() { DefaultStyleKey = typeof(IndustrialFormField); Loaded += (_, _) => Update(); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public string Error { get => (string)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    /// <summary>Focuses the first loaded, enabled tab-stop editor in Content. Returns false when none is available.</summary>
    public bool FocusEditor()
    {
        if (!IsLoaded || !IsEnabled) return false;
        return GetTemplateChild("PART_Editor") is DependencyObject presenter ? Focus(presenter) : Content is DependencyObject content && Focus(content);
    }
    private static bool Focus(DependencyObject node)
    {
        if (node is UIElement { Visibility: Visibility.Collapsed }) return false;
        if (node is Control control)
        {
            if (!control.IsEnabled) return false;
            if (control.IsLoaded && control.IsTabStop && control.Focus(FocusState.Programmatic)) return true;
        }
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
            if (Focus(VisualTreeHelper.GetChild(node, index))) return true;
        return false;
    }
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); Update(); }
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var field = (IndustrialFormField)owner; field.Update();
        if (FrameworkElementAutomationPeer.FromElement(field) is not { } peer) return;
        if (args.Property == LabelProperty && string.IsNullOrEmpty(AutomationProperties.GetName(field)))
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, args.OldValue, args.NewValue);
        if (field.IsLoaded && AutomationProperties.GetLiveSetting(field) != AutomationLiveSetting.Off)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    private void Update() => VisualStateManager.GoToState(this, IsRequired ? "Required" : "Optional", false);
    protected override AutomationPeer OnCreateAutomationPeer() => new FieldPeer(this);
    private sealed class FieldPeer(IndustrialFormField owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialFormField);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.Label : base.GetNameCore();
        protected override string GetHelpTextCore() => string.IsNullOrEmpty(AutomationProperties.GetHelpText(owner)) ? string.Join(" ", new[] { owner.Description, owner.Error }.Where(text => !string.IsNullOrWhiteSpace(text))) : base.GetHelpTextCore();
        protected override string GetItemStatusCore() => string.IsNullOrEmpty(AutomationProperties.GetItemStatus(owner)) ? !string.IsNullOrWhiteSpace(owner.Error) ? owner.Error : owner.IsRequired ? ControlsText.Get("FormRequired") : "" : base.GetItemStatusCore();
    }
}
