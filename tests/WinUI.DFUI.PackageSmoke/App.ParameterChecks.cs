// ============================================================================
// 文件名称 / File Name   : App.ParameterChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 ParameterChecks.cs / Renamed from ParameterChecks.cs to identify the partial type
//                          2026-12-29 Codex 验证固定只读参数与可写草稿 / Check fixed read-only parameters and writable drafts
// 功能说明 / Description : 在包消费者中检查参数编辑。
//                          Checks parameter editing in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对参数编辑、校验与提交。
//                          Checks parameter editing, validation and submission using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Parameters;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 ParameterChecks 中隔离 App 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for App within ParameterChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchParameters(string report)
    {
        _lifecycle.InitializeResources(this);var root=new StackPanel{Width=640,Spacing=8};var title=new TextBlock{Text="Parameter checks running"};root.Children.Add(title);
        var window=new Window{Title="DFUI Parameter Package Smoke",Content=new ScrollViewer{Content=root,Padding=new Thickness(20)}};
        _lifecycle.LaunchWindow(window,onWindowStarted:async(_,token)=>{try{var checks=await VerifyParameters(root,token);title.Text="PARAMETERS PASSED";WriteReport(report,new{Result="PASS",Checks=checks,RasterizationScale=root.XamlRoot.RasterizationScale,SystemHighContrast=new AccessibilitySettings().HighContrast});}catch(Exception error){title.Text="PARAMETERS FAILED";WriteReport(report,new{Result="FAIL",Error=error.ToString()});}});
    }
    private async Task<string[]> VerifyParameters(StackPanel root,CancellationToken token)
    {
        var checks=new List<string>();void Mark(string text){checks.Add(text);WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!,"parameters-progress.json"),checks.ToArray());}
        var adapter=new ParameterSmokeAdapter();bool allowed=true;using var session=new DfuiParameterEditSession(adapter,"SIM",()=>allowed,()=>"Engineer");await session.ReadAsync();
        var model=new ParameterSmokeModel{Session=session};var editor=new IndustrialParameterEditor{Height=620,Header=new TextBlock{Text="Parameter header slot"},Footer=new TextBlock{Text="Parameter footer slot"}};
        editor.SetBinding(IndustrialParameterEditor.SessionProperty,new Binding{Source=model,Path=new(nameof(ParameterSmokeModel.Session))});root.Children.Add(editor);
        var getPart=typeof(Control).GetMethod("GetTemplateChild",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
        T? Active<T>(string name)where T:class=>getPart.Invoke(editor,[name])as T;
        ListView Rows()=>Active<ListView>("PART_Parameters")!;IndustrialValidationSummary Summary()=>Active<IndustrialValidationSummary>("PART_Validation")!;
        Button Button(string name)=>Active<Button>("PART_"+name)!;
        async Task<T> Input<T>(string key)where T:FrameworkElement
        {
            var row=session.Rows.Single(x=>x.Definition.Key==key);Rows().ScrollIntoView(row);
            T? Get()=>Rows().ContainerFromItem(row)is DependencyObject container?Descendants(container).OfType<T>().FirstOrDefault(x=>AutomationProperties.GetAutomationId(x)==key):null;
            await WaitForCondition(()=>Get()is{IsLoaded:true},token);return Get()!;
        }
        await WaitForCondition(()=>Rows()is{IsLoaded:true}list&&list.Items.Count==6,token);
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(editor).GetAutomationControlType()==AutomationControlType.Group&&FrameworkElementAutomationPeer.CreatePeerForElement(Rows()).GetAutomationControlType()==AutomationControlType.List&&Rows().SelectionMode==ListViewSelectionMode.None&&Summary().Visibility==Visibility.Collapsed,"Parameter group/list semantics are missing");Mark("parameter editor retains native group and nonselecting list semantics");
        var cycle=await Input<TextBox>("cycle");var pressure=await Input<TextBox>("pressure");var toggle=await Input<ToggleSwitch>("enabled");var choice=await Input<ComboBox>("mode");var serial=await Input<TextBox>("serial");
        Require(serial.IsReadOnly&&serial.IsEnabled&&serial.Text=="SIM-0001"&&choice.Items.Count==2&&toggle.IsOn,"Typed selectors or readonly editor failed");Mark("typed templates create text boolean choice editors and selectable readonly identity");
        // [AI-Note] 只检查选区，避免替换操作员剪贴板中的内容。
        // [AI-Note] Verify the selection without replacing the operator's clipboard contents.
        serial.SelectAll();
        Require(serial.SelectedText == "SIM-0001", "Read-only identity cannot be selected for copying");
        var count = await Input<TextBox>("points");
        count.SelectAll();
        Require(count.IsEnabled && count.IsReadOnly && count.Text == "2" && count.SelectedText == "2" &&
            count.BorderThickness == new Thickness(0) &&
            count.Background is Microsoft.UI.Xaml.Media.SolidColorBrush { Color.A: 0 } &&
            FrameworkElementAutomationPeer.CreatePeerForElement(count).GetName() == "Point count" &&
            !session.IsDirty && !session.CanSave, "Read-only count lost selection, accessible name or immutable display");
        cycle=await Input<TextBox>("cycle");Require(FrameworkElementAutomationPeer.CreatePeerForElement(cycle).GetName()=="Cycle"&&cycle.GetBindingExpression(TextBox.TextProperty)is not null,"Native text accessibility/binding lost");cycle.Text="35";await WaitForCondition(()=>session.Rows.Single(x=>x.Definition.Key=="cycle").Text=="35",token);session.Rows.Single(x=>x.Definition.Key=="cycle").Text="36";await WaitForCondition(()=>cycle.Text=="36",token);Mark("native text editors preserve readable names and two-way draft binding");
        pressure=await Input<TextBox>("pressure");pressure.Text="NaN";await session.SaveAsync();await WaitForCondition(()=>session.Errors.Count==1&&Summary().Visibility==Visibility.Visible&&Summary().ItemsSource is not null,token);Require(adapter.Writes==0&&session.Rows.Single(x=>x.Definition.Key=="pressure").Error.Length>0,"Invalid numeric draft reached device");Mark("numeric validation retains the invalid draft and blocks adapter dispatch");
        await WaitForCondition(()=>Part<ListView>(Summary(),"PART_Errors") is {IsLoaded:true} list && list.ContainerFromIndex(0)is ListViewItem,token);var errors=Part<ListView>(Summary(),"PART_Errors")!;var errorPeer=new ListViewItemDataAutomationPeer(session.Errors[0],(ListViewBaseAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(errors));var invoke=errorPeer.GetPattern(PatternInterface.Invoke)??FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)errors.ContainerFromIndex(0)).GetPattern(PatternInterface.Invoke);Require(invoke is IInvokeProvider,"Error is not invokable");((IInvokeProvider)invoke!).Invoke();await WaitForCondition(()=>FocusManager.GetFocusedElement(root.XamlRoot)is TextBox focused&&AutomationProperties.GetAutomationId(focused)=="pressure",token);Mark("native error-summary invocation focuses the corresponding parameter editor");
        pressure=await Input<TextBox>("pressure");pressure.Text="1.23";await session.SaveAsync();await WaitForCondition(()=>!session.IsDirty&&session.Baseline?.Revision==2,token);Require(adapter.Last!.Changes.Count==2&&adapter.Last.Changes["pressure"].NumericValue==1.23m,"Applied write lost typed dirty fields");Mark("device confirmation alone advances baseline and replaces numeric drafts");
        toggle=await Input<ToggleSwitch>("enabled");toggle.IsOn=false;choice=await Input<ComboBox>("mode");choice.SelectedValue="auto";await WaitForCondition(()=>session.Rows.Single(x=>x.Definition.Key=="mode").ChoiceKey=="auto",token);await session.SaveAsync();Require(adapter.Last!.Changes["enabled"].BooleanValue==false&&adapter.Last.Changes["mode"].TextValue=="auto","Boolean/choice binding failed");Mark("native toggles and choices submit typed values without string inference");
        adapter.Next=DfuiParameterWriteStatus.Rejected;cycle=await Input<TextBox>("cycle");cycle.Text="42";await session.SaveAsync();Require(session.CanSave&&session.IsDirty&&cycle.Text=="42"&&!session.NeedsReadback,"Known rejection destroyed retryable draft");Mark("known device rejection retains a retryable draft and confirmed baseline");
        adapter.Next=DfuiParameterWriteStatus.Conflict;await session.SaveAsync();Require(session.NeedsReadback&&!session.CanSave&&session.IsDirty,"Conflict permitted blind retry");await session.ReadAsync();Require(session.IsDirty,"Ordinary read silently discarded conflicted draft");Mark("source conflicts block resubmission and ordinary reads preserve the draft");
        await session.ReadAsync(true);Require(!session.NeedsReadback&&!session.IsDirty,"Explicit reconciliation failed");Mark("explicit discard-and-read replaces baseline and clears reconciled uncertainty");
        adapter.LoseReply=true;cycle=await Input<TextBox>("cycle");cycle.Text="43";await session.SaveAsync();Require(session.NeedsReadback&&!session.CanSave&&session.IsDirty,"Lost confirmation was reported as safe success");await session.ReadAsync(true);Require(session.Baseline!.Values["cycle"].NumericValue==43m&&!session.NeedsReadback,"Readback missed applied values");Mark("lost confirmation remains unconfirmed until ordered authoritative readback");
        allowed=false;session.RefreshAccess();cycle=await Input<TextBox>("cycle");toggle=await Input<ToggleSwitch>("enabled");choice=await Input<ComboBox>("mode");Require(cycle.IsReadOnly&&!toggle.IsEnabled&&!choice.IsEnabled&&!Button("Save").IsEnabled,"Permission denial left native writers enabled");int writes=adapter.Writes;await session.SaveAsync();Require(adapter.Writes==writes,"Direct session save bypassed denied access");Mark("permission changes preserve readable text while disabling native writes and direct save");
        allowed=true;session.RefreshAccess();cycle=await Input<TextBox>("cycle");await WaitForCondition(()=>!cycle.IsReadOnly,token);cycle.Text="44";Require(session.CanSave,"Permission restore lost draft editing");Mark("permission restoration reconciles native editor state without discarding values");
        root.Children.Remove(editor);await WaitForCondition(()=>!editor.IsLoaded,token);Require(session.IsDirty&&adapter.Writes==writes,"Unload implicitly wrote or reset session");root.Children.Add(editor);await WaitForCondition(()=>editor.IsLoaded&&Rows().Items.Count==6,token);Require(session.Rows.Single(x=>x.Definition.Key=="cycle").Text=="44","Reload destroyed draft");Mark("unload and reload retain application-owned session and never implicitly write");
        Require(Descendants(editor).OfType<TextBlock>().Any(x=>x.Text=="Parameter header slot")&&Descendants(editor).OfType<TextBlock>().Any(x=>x.Text=="Parameter footer slot"),"Consumer slots missing");Mark("application-owned header and footer slots survive lifecycle changes");
        var original=editor.Template;var oldRows=Rows();var oldSave=Button("Save");var oldSummary=Summary();
        editor.Template=(ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialParameterEditor"><ListView x:Name="PART_Parameters" ItemsSource="{Binding Session.Rows,RelativeSource={RelativeSource TemplatedParent}}"/></ControlTemplate>
            """);editor.ApplyTemplate();await WaitForCondition(()=>!ReferenceEquals(Rows(),oldRows),token);Require(oldRows.ItemsSource is null&&oldSave.Command is null&&!oldSave.IsEnabled&&oldSummary.ItemsSource is null,"Old template state: rows="+(oldRows.ItemsSource is null)+", command="+(oldSave.Command is null)+", disabled="+!oldSave.IsEnabled+", errors="+(oldSummary.ItemsSource is null));Mark("replacing parameter templates releases obsolete row error and command links");
        editor.Template=original;editor.ApplyTemplate();await WaitForCondition(()=>Rows().Items.Count==6&&Button("Save").IsLoaded,token);typeof(IndustrialParameterEditor).GetMethod("OnApplyTemplate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(editor,null);writes=adapter.Writes;((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Button("Save")).GetPattern(PatternInterface.Invoke)).Invoke();await WaitForCondition(()=>adapter.Writes==writes+1&&!session.IsBusy,token);Require(!session.IsDirty,"Same-template command duplicated or failed");Mark("same-template application retains one native save request");
        editor.Template=(ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialParameterEditor"><TextBlock Text="Optional parameters omitted"/></ControlTemplate>
            """);editor.ApplyTemplate();editor.Template=original;editor.ApplyTemplate();await WaitForCondition(()=>Rows().Items.Count==6,token);Require(editor.GetBindingExpression(IndustrialParameterEditor.SessionProperty)is not null,"Template restore lost session binding");Mark("optional missing parts are safe and default templates restore the session binding");
        foreach(var mode in new[]{DfuiThemeMode.Dark,DfuiThemeMode.Light})
        {
            root.Children.Remove(editor);await WaitForCondition(()=>!editor.IsLoaded,token);_lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);root.Children.Add(editor);await WaitForCondition(()=>editor.IsLoaded&&editor.ActualTheme==(mode==DfuiThemeMode.Dark?ElementTheme.Dark:ElementTheme.Light),token);cycle=await Input<TextBox>("cycle");await Task.Delay(80,token);Require(BrushColor(editor.Background,"editor")==BrushColor(DfuiThemeResources.GetBrush(editor,"DfSurface"),"surface")&&ParameterTextContrast(cycle.Foreground,cycle.Background)>=4.5,"Cached parameter theme made native text unreadable");Mark(mode+" cached parameter surfaces and actual native text remain readable");
        }
        root.Width=320;await WaitForCondition(()=>editor.ActualWidth<=320&&Button("Save").ActualWidth>0,token);Require(Button("Save").ActualWidth<320&&Button("Reload").ActualWidth<=320,"Narrow parameter commands overflowed");root.Width=640;Mark("320-DIP layout keeps parameter command rows within the presenter");
        using var replacement=new DfuiParameterEditSession(adapter,"SIM",()=>false,()=>"Reader");await replacement.ReadAsync();model.Session=replacement;await WaitForCondition(()=>ReferenceEquals(Rows().Items[0],replacement.Rows[0]),token);Require(editor.GetBindingExpression(IndustrialParameterEditor.SessionProperty)is not null&&session.Baseline is not null,"Session swap disposed consumer state");Mark("consumer session replacement updates rows without disposing the old session");
        editor.IsEnabled=false;Require(!Rows().IsEnabled&&!Button("Read").IsEnabled,"Disabled parameter editor retained enabled native interactions");editor.IsEnabled=true;Mark("disabled editor exposes disabled native row and command semantics");
        model.Session=null;await WaitForCondition(()=>Rows().Items.Count==0,token);Require(session.Baseline is not null&&replacement.Baseline is not null,"Null source destroyed owned sessions");model.Session=session;await WaitForCondition(()=>Rows().Items.Count==6,token);Mark("clearing and restoring the source never resets or disposes application sessions");
        return checks.ToArray();
    }
    private static double ParameterTextContrast(Microsoft.UI.Xaml.Media.Brush? foreground,Microsoft.UI.Xaml.Media.Brush? background)
    {
        var fg=foreground as Microsoft.UI.Xaml.Media.SolidColorBrush??throw new InvalidOperationException("Non-solid text");var bg=background as Microsoft.UI.Xaml.Media.SolidColorBrush??throw new InvalidOperationException("Non-solid background");Require(bg.Color.A==255&&bg.Opacity==1,"Contrast needs an opaque editor surface");
        double alpha=fg.Color.A/255d*fg.Opacity;static double Linear(double c)=>c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);static double Luma(double r,double g,double b)=>.2126*Linear(r)+.7152*Linear(g)+.0722*Linear(b);double Blend(byte f,byte b)=>(f*alpha+b*(1-alpha))/255;double a=Luma(Blend(fg.Color.R,bg.Color.R),Blend(fg.Color.G,bg.Color.G),Blend(fg.Color.B,bg.Color.B)),b=Luma(bg.Color.R/255d,bg.Color.G/255d,bg.Color.B/255d);return(Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
    }
    /// <summary>
    /// 在 ParameterChecks 中隔离 ParameterSmokeModel 的参数编辑、校验与提交。
    /// <para>Isolates parameter editing, validation and submission for ParameterSmokeModel within ParameterChecks.</para>
    /// </summary>
    [Bindable] public sealed class ParameterSmokeModel:ObservableObject
    {private DfuiParameterEditSession? _session;
    /// <summary>
    /// 由当前实例的 <c>_session;set=&gt;SetProperty(ref _session,value);}</c> 计算，读取时以 ParameterSmokeModel 的状态为准。
    /// <para>Derived from <c>_session;set=&gt;SetProperty(ref _session,value);}</c> in the current ParameterSmokeModel context.</para>
    /// </summary>
    public DfuiParameterEditSession? Session{get=>_session;set=>SetProperty(ref _session,value);}}
    private sealed class ParameterSmokeAdapter:IDfuiParameterAdapter
    {
        private DfuiParameterSnapshot _snapshot = new("SIM", 1,
        [
            new("cycle", "Cycle", DfuiParameterKind.Integer, "s", 1, 3600, 1),
            new("pressure", "Pressure", DfuiParameterKind.Decimal, "MPa", 0, 1.6m, .01m),
            new("enabled", "Inspection", DfuiParameterKind.Boolean),
            new("mode", "Mode", DfuiParameterKind.Choice, options: [new("manual", "Manual"), new("auto", "Auto")]),
            new("serial", "Serial", DfuiParameterKind.Text, isReadOnly: true, readOnlyReason: "Factory identity"),
            new("points", "Point count", DfuiParameterKind.Integer, minimum: 2, maximum: 2, step: 1,
                isReadOnly: true, readOnlyReason: "Profile")
        ], new Dictionary<string, DfuiParameterValue>
        {
            ["cycle"] = DfuiParameterValue.Number(30),
            ["pressure"] = DfuiParameterValue.Number(.5m),
            ["enabled"] = DfuiParameterValue.Boolean(true),
            ["mode"] = DfuiParameterValue.Choice("manual"),
            ["serial"] = DfuiParameterValue.Text("SIM-0001"),
            ["points"] = DfuiParameterValue.Number(2)
        });
        /// <summary>
        /// 记录 ParameterSmokeAdapter 场景中的 Writes，用于核对预期和实际行为。
        /// <para>Captures writes for comparing expected and observed behavior in ParameterSmokeAdapter.</para>
        /// </summary>
        public int Writes;
        /// <summary>
        /// 记录 ParameterSmokeAdapter 场景中的 Last，用于核对预期和实际行为。
        /// <para>Captures last for comparing expected and observed behavior in ParameterSmokeAdapter.</para>
        /// </summary>
        public DfuiParameterWriteRequest? Last;
        /// <summary>
        /// 记录 ParameterSmokeAdapter 场景中的 Next，用于核对预期和实际行为。
        /// <para>Captures next for comparing expected and observed behavior in ParameterSmokeAdapter.</para>
        /// </summary>
        public DfuiParameterWriteStatus Next=DfuiParameterWriteStatus.Applied;
        /// <summary>
        /// 供 ParameterSmokeAdapter 在处理 Lose Reply 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for lose reply in ParameterSmokeAdapter. Re-evaluate after a state change.</para>
        /// </summary>
        public bool LoseReply;
        /// <inheritdoc />
        /// <remarks>
        /// 在 ParameterSmokeAdapter 中调度 Read，调用方需要观察异步结果及异常。
        /// <para>Coordinates read in ParameterSmokeAdapter. Observe completion and failures through the returned operation.</para>
        /// </remarks>
        public Task<DfuiParameterSnapshot> ReadAsync(string deviceId,CancellationToken cancellationToken)=>Task.FromResult(_snapshot);
        /// <inheritdoc />
        /// <remarks>
        /// 在 ParameterSmokeAdapter 中调度 Write，调用方需要观察异步结果及异常。
        /// <para>Coordinates write in ParameterSmokeAdapter. Observe completion and failures through the returned operation.</para>
        /// </remarks>
        /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>LoseReply</c>。 / Rejected when a guard holds, including <c>LoseReply</c>.</exception>
        public Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request,CancellationToken cancellationToken)
        {
            Writes++;Last=request;var outcome=Next;Next=DfuiParameterWriteStatus.Applied;if(outcome!=DfuiParameterWriteStatus.Applied)return Task.FromResult(new DfuiParameterWriteResult(outcome));
            var values=_snapshot.Values.ToDictionary(x=>x.Key,x=>x.Value);foreach(var p in request.Changes)values[p.Key]=p.Value;_snapshot=new("SIM",_snapshot.Revision+1,_snapshot.Definitions,values);if(LoseReply){LoseReply=false;throw new IOException("Lost confirmation after application");}return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Applied,_snapshot));
        }
    }
}
#endif
