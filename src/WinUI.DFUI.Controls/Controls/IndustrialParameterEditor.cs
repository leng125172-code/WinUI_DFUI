using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Controls;

/// <summary>Renders a UI-owned edit session; loading/unloading never implicitly writes, resets or disposes it.</summary>
public class IndustrialParameterEditor : Control
{
    public static readonly DependencyProperty SessionProperty = DependencyProperty.Register(nameof(Session), typeof(DfuiParameterEditSession), typeof(IndustrialParameterEditor), new PropertyMetadata(null, OnSessionChanged));
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialParameterEditor), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialParameterEditor), new PropertyMetadata(null));
    private ListView? _rows;
    private IndustrialValidationSummary? _summary;
    private Dictionary<string,Button> _commands=[];
    private long _focusGeneration;
    private bool _loaded;
    public IndustrialParameterEditor()
    {
        DefaultStyleKey = typeof(IndustrialParameterEditor);
        Loaded += (_, _) => { _loaded = true; Attach(); };
        Unloaded += (_, _) => { _loaded = false; ++_focusGeneration; Detach(); };
    }
    public DfuiParameterEditSession? Session { get => (DfuiParameterEditSession?)GetValue(SessionProperty); set => SetValue(SessionProperty, value); }
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    private static void OnSessionChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ++((IndustrialParameterEditor)owner)._focusGeneration;
    protected override void OnApplyTemplate()
    {
        ++_focusGeneration; Detach(); var commands = _commands; _commands=[]; var oldRows = _rows; var oldSummary = _summary; base.OnApplyTemplate();
        _rows = GetTemplateChild("PART_Parameters") as ListView; _summary = GetTemplateChild("PART_Validation") as IndustrialValidationSummary;
        if (oldRows is not null && !ReferenceEquals(oldRows, _rows)) { oldRows.ClearValue(ItemsControl.ItemsSourceProperty); oldRows.IsEnabled = false; }
        if (oldSummary is not null && !ReferenceEquals(oldSummary, _summary)) oldSummary.ClearValue(IndustrialValidationSummary.ItemsSourceProperty);
        foreach (string name in new[] { "PART_Read", "PART_Save", "PART_Reset", "PART_Cancel", "PART_Reload" }) if (GetTemplateChild(name) is Button button) _commands.Add(name,button);
        foreach (var part in commands) if (!_commands.TryGetValue(part.Key,out var current) || !ReferenceEquals(part.Value,current)) { part.Value.ClearValue(Button.CommandProperty); part.Value.IsEnabled = false; }
        Attach();
    }
    private void Attach() { Detach(); if (_loaded && _summary is not null) _summary.ErrorInvoked += OnError; }
    private void Detach() { if (_summary is not null) _summary.ErrorInvoked -= OnError; }
    private void OnError(object? sender, object item)
    {
        if (!_loaded || !IsEnabled || Session is null || _rows is null || item is not DfuiParameterIssue issue) return;
        var row = Session.Rows.FirstOrDefault(x => x.Definition.Key == issue.Key); if (row is null) return;
        _rows.ScrollIntoView(row); long generation = ++_focusGeneration; var rows = _rows; var session = Session;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_loaded || !IsLoaded || !IsEnabled || generation != _focusGeneration || !ReferenceEquals(rows, _rows) || !ReferenceEquals(session, Session)) return;
            if (rows.ContainerFromItem(row) is DependencyObject container) FindField(container)?.FocusEditor();
        });
    }
    private static IndustrialFormField? FindField(DependencyObject node)
    {
        if (node is IndustrialFormField field) return field;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) if (FindField(VisualTreeHelper.GetChild(node, i)) is { } found) return found;
        return null;
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new EditorPeer(this);
    private sealed class EditorPeer(IndustrialParameterEditor owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialParameterEditor);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrWhiteSpace(AutomationProperties.GetName(owner)) ? ControlsText.Get("ParameterEditorName") : base.GetNameCore();
    }
}

internal sealed class ParameterEditorTemplateSelector : DataTemplateSelector
{
    public DataTemplate? TextTemplate { get; set; }
    public DataTemplate? BooleanTemplate { get; set; }
    public DataTemplate? ChoiceTemplate { get; set; }
    protected override DataTemplate? SelectTemplateCore(object item) => item is DfuiParameterDraft row
        ? row.UsesBoolean ? BooleanTemplate : row.UsesChoice ? ChoiceTemplate : TextTemplate : null;
    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}
