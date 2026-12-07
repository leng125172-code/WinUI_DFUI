using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

public sealed partial class StepGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private readonly ObservableCollection<IndustrialProcessStep> _steps;
    private bool _long;
    public StepGalleryPage()
    {
        InitializeComponent();
        _steps = new(new[] { "Load", "Locate", "Process", "Inspect" }.Select((name, index) => new IndustrialProcessStep(name, LegacyText.Get("Step" + name), index == 0 ? IndustrialStepState.Completed : index == 1 ? IndustrialStepState.Running : IndustrialStepState.Waiting, LegacyText.Get("Step" + name + "Description"))));
        Indicator.ItemsSource = _steps; UpdateActions();
    }
    private void UpdateActions()
    { Advance.IsEnabled = !_steps.Any(s => s.State == IndustrialStepState.Fault) && _steps.Any(s => s.State != IndustrialStepState.Completed); Fail.IsEnabled = _steps.Any(s => s.State == IndustrialStepState.Running); Retry.IsEnabled = _steps.Any(s => s.State == IndustrialStepState.Fault); }
    private void OnAdvance(object sender, RoutedEventArgs args)
    {
        if (_steps.Any(s => s.State == IndustrialStepState.Fault)) return;
        int current = Array.FindIndex(_steps.ToArray(), s => s.State == IndustrialStepState.Running);
        if (current >= 0) _steps[current] = _steps[current].WithState(IndustrialStepState.Completed);
        int next = Array.FindIndex(_steps.ToArray(), s => s.State == IndustrialStepState.Waiting);
        if (next >= 0) _steps[next] = _steps[next].WithState(IndustrialStepState.Running);
        UpdateActions();
    }
    private void OnFault(object sender, RoutedEventArgs args)
    { int index = Array.FindIndex(_steps.ToArray(), s => s.State == IndustrialStepState.Running); if (index >= 0) _steps[index] = _steps[index].WithState(IndustrialStepState.Fault); UpdateActions(); }
    private void OnRetry(object sender, RoutedEventArgs args)
    { int index = Array.FindIndex(_steps.ToArray(), s => s.State == IndustrialStepState.Fault); if (index >= 0) _steps[index] = _steps[index].WithState(IndustrialStepState.Running); UpdateActions(); }
    private void OnReset(object sender, RoutedEventArgs args)
    { for (int i = 0; i < _steps.Count; i++) _steps[i] = _steps[i].WithState(IndustrialStepState.Waiting); UpdateActions(); }
    private void OnLongLabel(object sender, RoutedEventArgs args)
    { _long = !_long; var step = _steps[2]; _steps[2] = new(step.Id, LegacyText.Get(_long ? "StepProcessLong" : "StepProcess"), step.State, step.Description); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
}
