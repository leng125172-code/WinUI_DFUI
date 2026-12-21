// ============================================================================
// 文件名称 / File Name   : App.FormChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 FormChecks.cs / Renamed from FormChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查表单输入与校验。
//                          Checks form input and validation in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对表单输入与校验。
//                          Checks form input and validation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 FormChecks 中隔离 App 的表单输入与校验。
/// <para>Isolates form input and validation for App within FormChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchForm(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 640, Spacing = 12 }; var title = new TextBlock { Text = "Form checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Form Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try { var checks = await VerifyForm(root, token); title.Text = "FORM PASSED"; WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast }); }
            catch (Exception error) { title.Text = "FORM FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyForm(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        void Mark(string text) { checks.Add(text); WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "form-progress.json"), checks.ToArray()); }
        var model = new FormModel(); var input = new TextBox { Style = (Style)Resources["DfTextBox"] };
        input.SetBinding(TextBox.TextProperty, new Binding { Source = model, Path = new(nameof(FormModel.Value)), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        var field = new IndustrialFormField { Content = input, Description = "Application description" };
        field.SetBinding(IndustrialFormField.LabelProperty, new Binding { Source = model, Path = new(nameof(FormModel.Label)) });
        field.SetBinding(IndustrialFormField.ErrorProperty, new Binding { Source = model, Path = new(nameof(FormModel.Error)) });
        field.SetBinding(IndustrialFormField.IsRequiredProperty, new Binding { Source = model, Path = new(nameof(FormModel.Required)) });
        input.SetBinding(AutomationProperties.IsRequiredForFormProperty, new Binding { Source = model, Path = new(nameof(FormModel.Required)) });
        AutomationProperties.SetLabeledBy(input, field); root.Children.Add(field);
        var summary = new IndustrialValidationSummary { MaxHeight = 200 };
        summary.SetBinding(IndustrialValidationSummary.ItemsSourceProperty, new Binding { Source = model, Path = new(nameof(FormModel.Errors)) });
        summary.SetBinding(IndustrialValidationSummary.TitleProperty, new Binding { Source = model, Path = new(nameof(FormModel.SummaryTitle)) }); root.Children.Add(summary);
        await WaitForCondition(() => input.IsLoaded && Part<ListView>(summary, "PART_Errors") is { IsLoaded: true } list && list.ContainerFromIndex(0) is ListViewItem, token);
        ListView List() => Part<ListView>(summary, "PART_Errors")!;
        Require(ReferenceEquals(field.Content, input) && input.GetBindingExpression(TextBox.TextProperty) is not null && input.Template is not null, "Native editor or binding replaced");
        Mark("form field preserves the native editor template and value binding");
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(field);
        Require(peer.GetAutomationControlType() == AutomationControlType.Group && peer.GetName() == model.Label && Part<TextBlock>(field, "PART_Required")?.Visibility == Visibility.Visible, "Field label or required marker missing");
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(input).GetLabeledBy()?.GetName() == model.Label && FrameworkElementAutomationPeer.CreatePeerForElement(input).IsRequiredForForm(), "Native editor lost label relationship");
        Mark("required label and native editor automation relationship remain available");
        model.Value = "From model"; await WaitForCondition(() => input.Text == model.Value, token); input.Text = "From input"; await WaitForCondition(() => model.Value == "From input", token);
        Mark("native editor and consumer remain synchronized through two-way binding");
        model.Error = "Application field error"; await WaitForCondition(() => Part<TextBlock>(field, "PART_Error") is { Visibility: Visibility.Visible } error && error.Text == model.Error, token);
        Require(peer.GetHelpText().Contains(model.Error) && peer.GetItemStatus() == model.Error && input.Visibility == Visibility.Visible, "Error semantics lost or editor hidden");
        Mark("field errors are textual and exposed through help and item status without hiding the editor");
        model.Error = ""; await WaitForCondition(() => Part<TextBlock>(field, "PART_Error")?.Visibility == Visibility.Collapsed, token);
        Require(peer.GetHelpText() == field.Description && field.GetBindingExpression(IndustrialFormField.ErrorProperty) is not null, "Clearing error lost description or binding");
        Mark("clearing a bound error restores description and keeps its binding");
        model.Required = false; await WaitForCondition(() => Part<TextBlock>(field, "PART_Required")?.Visibility == Visibility.Collapsed, token); Require(peer.GetItemStatus() == "" && !FrameworkElementAutomationPeer.CreatePeerForElement(input).IsRequiredForForm(), "Optional field still reports required");
        Mark("optional state clears the visual and accessible required indication");
        Require(field.FocusEditor() && ReferenceEquals(FocusManager.GetFocusedElement(root.XamlRoot), input), "Field did not focus the native editor");
        Mark("field focus helper reaches the enabled native editor");
        field.IsEnabled = false; Require(!field.FocusEditor() && !input.IsEnabled, "Disabled field allowed focus"); field.IsEnabled = true;
        Mark("disabled form fields do not move editor focus");
        Require(!string.IsNullOrWhiteSpace(summary.EffectiveTitle) && FrameworkElementAutomationPeer.CreatePeerForElement(summary).GetAutomationControlType() == AutomationControlType.Group && FrameworkElementAutomationPeer.CreatePeerForElement(List()).GetAutomationControlType() == AutomationControlType.List && List().SelectionMode == ListViewSelectionMode.None && List().IsItemClickEnabled, "Summary native semantics lost");
        Mark("summary retains localized title and a native nonselecting invokable list");
        Require(List().Items.Count == 2 && List().ContainerFromIndex(1) is ListViewItem, "Validation messages not realized");
        Mark("summary displays application-owned validation messages");
        int calls = 0; object? invoked = null; summary.ErrorInvoked += (_, item) => { calls++; invoked = item; };
        void InvokeError()
        {
            var list = List(); var item = new ListViewItemDataAutomationPeer(model.Errors[0], (ListViewBaseAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(list));
            var invoke = item.GetPattern(PatternInterface.Invoke) ?? FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)list.ContainerFromIndex(0)).GetPattern(PatternInterface.Invoke);
            Require(invoke is IInvokeProvider, "Summary row does not expose native invocation"); ((IInvokeProvider)invoke!).Invoke();
        }
        InvokeError(); await WaitForCondition(() => calls == 1, token); Require(Equals(invoked, model.Errors[0]), "Error activation changed the source item");
        Mark("native summary activation forwards the original validation item once");
        model.Errors.RemoveAt(1); model.Errors.Add("Updated error"); await WaitForCondition(() => List().Items.Count == 2 && Equals(List().Items[1], "Updated error"), token);
        Require(summary.GetBindingExpression(IndustrialValidationSummary.ItemsSourceProperty) is not null, "Collection update removed source binding");
        Mark("observable message updates retain summary source binding");
        model.SummaryTitle = "Check these fields"; await WaitForCondition(() => summary.EffectiveTitle == model.SummaryTitle, token);
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(summary).GetName() == model.SummaryTitle, "Bound summary title not exposed");
        AutomationProperties.SetName(field, "Explicit field name"); Require(peer.GetName() == "Explicit field name", "Consumer automation name overwritten"); field.ClearValue(AutomationProperties.NameProperty);
        Mark("bound summary titles and consumer automation overrides remain authoritative");
        field.Width = 320; model.Label = "A long application-owned field label that must wrap inside a compact editor";
        await WaitForCondition(() => Part<TextBlock>(field, "PART_Label") is { } label && label.ActualWidth <= 320 && label.ActualHeight > 30, token);
        Require(field.FocusEditor(), "Compact label layout broke editor focus"); field.ClearValue(FrameworkElement.WidthProperty); model.Label = "Device name";
        Mark("long field labels wrap within a 320-DIP presenter without losing editor focus");
        var originalSummary = summary.Template; var oldList = List();
        summary.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialValidationSummary"><ListView x:Name="PART_Errors" ItemsSource="{TemplateBinding ItemsSource}" ItemTemplate="{TemplateBinding ItemTemplate}" SelectionMode="None" IsItemClickEnabled="True"/></ControlTemplate>
            """); summary.ApplyTemplate();
        await WaitForCondition(() => !ReferenceEquals(oldList, List()) && List().ContainerFromIndex(0) is ListViewItem, token);
        Require(oldList.ItemsSource is null && oldList.GetBindingExpression(ListView.ItemsSourceProperty) is null && !oldList.IsEnabled, "Old summary retained live source");
        Mark("replacement summary templates detach old sources bindings and interactions");
        typeof(IndustrialValidationSummary).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(summary, null);
        InvokeError(); await WaitForCondition(() => calls == 2, token);
        Mark("same-template summary application keeps one invocation handler");
        summary.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialValidationSummary"><TextBlock Text="Optional parts omitted"/></ControlTemplate>
            """); summary.ApplyTemplate(); summary.Template = originalSummary; summary.ApplyTemplate();
        await WaitForCondition(() => List() is { IsLoaded: true } restored && restored.ContainerFromIndex(0) is ListViewItem, token);
        Mark("summary tolerates missing parts and restores its bound messages");
        var originalField = field.Template;
        field.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialFormField"><ContentPresenter Content="{TemplateBinding Content}"/></ControlTemplate>
            """); field.ApplyTemplate(); await WaitForCondition(() => input.IsLoaded, token);
        Require(input.GetBindingExpression(TextBox.TextProperty) is not null && input.Text == model.Value && field.FocusEditor(), "Field replacement changed editor binding or focus");
        Mark("field retemplating preserves native content value and focus behavior");
        field.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialFormField"><TextBlock Text="No editor presenter"/></ControlTemplate>
            """); field.ApplyTemplate(); await WaitForCondition(() => !input.IsLoaded, token); Require(!field.FocusEditor(), "Omitted editor remained focusable");
        field.Template = originalField; field.ApplyTemplate(); await WaitForCondition(() => input.IsLoaded, token);
        Mark("missing editor presenters fail focus safely and default templates recover");
        field.Content = "Template editor";
        field.ContentTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TextBox Text="{Binding}"/></DataTemplate>
            """);
        await WaitForCondition(() => Descendants(field).OfType<TextBox>().Any(editor => editor.IsLoaded && editor.Text == "Template editor"), token);
        Require(field.FocusEditor() && FocusManager.GetFocusedElement(root.XamlRoot) is TextBox templateEditor && templateEditor.Text == "Template editor", "ContentTemplate editor could not receive focus");
        field.ContentTemplate = null; field.Content = input; await WaitForCondition(() => input.IsLoaded, token);
        Mark("data-template editors receive focus through the default presenter");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => field.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(field.Foreground, "field") == BrushColor(DfuiThemeResources.GetBrush(field, "DfInk"), "ink") && BrushColor(summary.Background, "summary") == BrushColor(DfuiThemeResources.GetBrush(summary, "DfSurface"), "surface"), "Form palette lost theme roles");
            await CaptureSystemPalette(summary, mode+" form",field);
            Mark(mode + " form field and summary use theme resources");
        }
        root.Children.Remove(summary); root.Children.Remove(field); await WaitForCondition(() => !summary.IsLoaded && !field.IsLoaded, token); await Task.Delay(100, token); Require(!field.FocusEditor(), "Unloaded editor accepted focus");
        root.Children.Add(field); root.Children.Add(summary); await WaitForCondition(() => summary.IsLoaded && input.IsLoaded && List().ContainerFromIndex(0) is ListViewItem, token);
        InvokeError(); await WaitForCondition(() => calls == 3, token);
        Mark("unload and reload release editor focus and restore one summary handler");
        summary.IsEnabled = false; Require(!List().IsEnabled && !FrameworkElementAutomationPeer.CreatePeerForElement(summary).IsEnabled(), "Disabled summary retained enabled interactions"); summary.IsEnabled = true;
        Mark("disabled summaries expose disabled native interaction semantics");
        return checks.ToArray();
    }
    /// <summary>
    /// 在 FormChecks 中隔离 FormModel 的表单输入与校验。
    /// <para>Isolates form input and validation for FormModel within FormChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class FormModel : ObservableObject
    {
        private string _value = "Initial", _label = "Device name", _error = "", _summary = ""; private bool _required = true;
        /// <summary>
        /// 由当前实例的 <c>_value; set =&gt; SetProperty(ref _value, value); }</c> 计算，读取时以 FormModel 的状态为准。
        /// <para>Derived from <c>_value; set =&gt; SetProperty(ref _value, value); }</c> in the current FormModel context.</para>
        /// </summary>
        public string Value { get => _value; set => SetProperty(ref _value, value); }
        /// <summary>
        /// 由当前实例的 <c>_label; set =&gt; SetProperty(ref _label, value); }</c> 计算，读取时以 FormModel 的状态为准。
        /// <para>Derived from <c>_label; set =&gt; SetProperty(ref _label, value); }</c> in the current FormModel context.</para>
        /// </summary>
        public string Label { get => _label; set => SetProperty(ref _label, value); }
        /// <summary>
        /// 由当前实例的 <c>_error; set =&gt; SetProperty(ref _error, value); }</c> 计算，读取时以 FormModel 的状态为准。
        /// <para>Derived from <c>_error; set =&gt; SetProperty(ref _error, value); }</c> in the current FormModel context.</para>
        /// </summary>
        public string Error { get => _error; set => SetProperty(ref _error, value); }
        /// <summary>
        /// 由当前实例的 <c>_summary; set =&gt; SetProperty(ref _summary, value); }</c> 计算，读取时以 FormModel 的状态为准。
        /// <para>Derived from <c>_summary; set =&gt; SetProperty(ref _summary, value); }</c> in the current FormModel context.</para>
        /// </summary>
        public string SummaryTitle { get => _summary; set => SetProperty(ref _summary, value); }
        /// <summary>
        /// 供 FormModel 在处理 Required 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for required in FormModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Required { get => _required; set => SetProperty(ref _required, value); }
        /// <summary>
        /// 记录 FormModel 场景中的 Errors，用于核对预期和实际行为。
        /// <para>Captures errors for comparing expected and observed behavior in FormModel.</para>
        /// </summary>
        public ObservableCollection<string> Errors { get; } = ["Name is required", "Code is already used"];
    }
}
#endif
