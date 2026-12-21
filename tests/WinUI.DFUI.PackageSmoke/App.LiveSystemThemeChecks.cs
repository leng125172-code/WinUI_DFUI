// ============================================================================
// 文件名称 / File Name   : App.LiveSystemThemeChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 LiveSystemThemeChecks.cs / Renamed from LiveSystemThemeChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查运行期间的系统主题变化。
//                          Checks system theme changes at runtime in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口主题与资源。
//                          Checks window theme resources using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
using Windows.UI;
using Windows.UI.ViewManagement;
using Path = System.IO.Path;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 LiveSystemTheme 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for LiveSystemTheme.</para>
/// </summary>
public partial class App
{
    // The external controller changes Settings through UI Automation. This consumer
    // only observes those changes; it never toggles RequestedTheme to force refresh.
    private void LaunchLiveSystemTheme(string report)
    {
        _lifecycle.InitializeResources(this);
        string folder=Path.GetDirectoryName(report)!;
        bool dpiMode=Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_DPI")=="true";
        bool commercial=Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_COMMERCIAL")=="true";
        var root=new StackPanel{Width=760,Spacing=8};
        var status=new TextBlock{Text="Live system theme waiting",FontSize=20};
        var model=new NativeInputModel{Text="Retained device draft"};
        TextBox Editor()
        {
            var box=new TextBox{Style=(Style)Resources["DfTextBox"]};
            box.SetBinding(TextBox.TextProperty,new Binding{Source=model,Path=new(nameof(NativeInputModel.Text)),Mode=BindingMode.TwoWay});
            return box;
        }
        InfoBar Notice(string name)=>new(){Style=(Style)Resources["DfInfoBar"],Title=name,Message="Device remains in error",Severity=InfoBarSeverity.Error,IsOpen=true};
        var editor=Editor();var cachedEditor=Editor();
        var notice=Notice("Loaded alarm");var cachedNotice=Notice("Cached alarm");
        var disabled=new TextBox{Style=(Style)Resources["DfTextBox"],Text="Disabled device",IsEnabled=false};
        var check=new CheckBox{Style=(Style)Resources["DfCheckBox"],Content="Enabled",IsChecked=true};
        var toggle=new ToggleSwitch{Style=(Style)Resources["DfToggleSwitch"],IsOn=true};
        var slider=new Slider{Style=(Style)Resources["DfSlider"],Value=60,MinWidth=220};
        var selectors=new StackPanel{Orientation=Orientation.Horizontal,Spacing=24};
        CheckBox? bornCheck=null;ToggleSwitch? bornToggle=null;Slider? bornSlider=null;
        selectors.Children.Add(check);selectors.Children.Add(toggle);selectors.Children.Add(slider);
        var cached=new StackPanel{Spacing=6};cached.Children.Add(cachedEditor);cached.Children.Add(cachedNotice);
        using var temporary=new ServiceCollection().AddDfuiTrends(o=>o.Definitions.Add(new("live","Live curve","s"))).BuildServiceProvider();
        var store=temporary.GetRequiredService<IDfuiTrendStore>();var start=new DateTimeOffset(2026,12,2,0,0,0,TimeSpan.Zero);
        for(int i=0;i<5;i++)store.Write("live",start.AddSeconds(i),i);
        var snapshot=store.Read("live",start.AddSeconds(-1),start.AddSeconds(5));
        var trend=new IndustrialTrendView{Height=260,Snapshot=snapshot,State=IndustrialViewState.Content};
        root.Children.Add(status);root.Children.Add(trend);root.Children.Add(editor);root.Children.Add(disabled);root.Children.Add(selectors);
        root.Children.Add(notice);root.Children.Add(cached);
        var scroll=new ScrollViewer{Content=root,Padding=new Thickness(20)};
        var frame=(Grid)Microsoft.UI.Xaml.Markup.XamlReader.Load("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="{ThemeResource DfCanvas}">
                <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="*"/></Grid.RowDefinitions>
                <TitleBar x:Name="LiveTitleBar" Title="DFUI Live System Theme"/>
            </Grid>
            """);
        Grid.SetRow(scroll,1);frame.Children.Add(scroll);
        var window=new Window{Title="DFUI Live System Theme",Content=frame,ExtendsContentIntoTitleBar=true};
        window.SetTitleBar((TitleBar)frame.FindName("LiveTitleBar"));
        if(commercial)
        {
            var area=Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(window.AppWindow.Id,Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
            window.AppWindow.MoveAndResize(new(area.X+16,area.Y+16,1100,610));
        }
        LiveCommercialScene? scene=null;
        var phases=new List<object>();var allFailures=new List<string>();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(80)};
        string last="";bool busy=false;Guid identity=Guid.NewGuid();int actualThemeEvents=0,preferenceEvents=0,baselinePreferenceEvents=0,rootChanges=0,baselineRootChanges=0;
        root.ActualThemeChanged+=(_,_)=>actualThemeEvents++;
        var theme=_lifecycle.GetRequiredService<IDfuiThemeService>();
        EventHandler<ElementTheme> themePreference=(_,_)=>preferenceEvents++;
        EventHandler<Color> accentPreference=(_,_)=>preferenceEvents++;
        var originalBinding=editor.GetBindingExpression(TextBox.TextProperty);
        var originalCachedBinding=cachedEditor.GetBindingExpression(TextBox.TextProperty);
        timer.Tick+=async(_,_) =>
        {
            string path=Path.Combine(folder,"request.txt");
            if(busy||!File.Exists(path))return;
            string command=File.ReadAllText(path).Trim();if(command==last)return;
            busy=true;last=command;
            try
            {
                if(command.StartsWith("detach-",StringComparison.Ordinal))
                {
                    root.Children.Remove(cached);
                    await WaitForCondition(()=>!cached.IsLoaded,CancellationToken.None);
                    if(scene is not null)await scene.Detach();
                    WriteReport(Path.Combine(folder,command+".json"),new{Result="DETACHED",Identity=identity,ProcessId=Environment.ProcessId});
                }
                else
                {
                    await Task.Delay(500);
                    if(command=="night"||(dpiMode&&command=="scaled"))
                    {
                        bornCheck=new CheckBox{Style=(Style)Resources["DfCheckBox"],Content="Created during HC",IsChecked=true};
                        bornToggle=new ToggleSwitch{Style=(Style)Resources["DfToggleSwitch"],IsOn=true};
                        bornSlider=new Slider{Style=(Style)Resources["DfSlider"],Value=60,MinWidth=220};
                        var added=new StackPanel{Orientation=Orientation.Horizontal,Spacing=24};
                        added.Children.Add(bornCheck);added.Children.Add(bornToggle);added.Children.Add(bornSlider);root.Children.Add(added);
                        await WaitForCondition(()=>bornCheck.IsLoaded&&bornToggle.IsLoaded&&bornSlider.IsLoaded,CancellationToken.None);
                        await Task.Delay(200);
                    }
                    var before=ReadColors();
                    root.Children.Add(cached);
                    await WaitForCondition(()=>cached.IsLoaded,CancellationToken.None);
                    await Task.Delay(300);
                    await Capture(command,before);
                    if(command=="restored")
                    {
                        timer.Stop();status.Text=allFailures.Count==0?"LIVE THEME PASSED":"LIVE THEME FAILED";
                        WriteReport(report,new{Result=allFailures.Count==0?"PASS":"FAIL",Identity=identity,ProcessId=Environment.ProcessId,Phases=phases,Failures=allFailures});
                    }
                }
            }
            catch(Exception error){allFailures.Add(command+": "+error);WriteReport(Path.Combine(folder,command+".json"),new{Result="FAIL",Error=error.ToString()});WriteReport(report,new{Result="FAIL",Error=error.ToString(),Failures=allFailures});}
            finally{busy=false;}
        };
        window.Closed+=(_,_)=>{timer.Stop();theme.ThemeChanged-=themePreference;theme.AccentColorChanged-=accentPreference;scene?.Close();};
        _lifecycle.LaunchWindow(window,onWindowStarted:async(_,token)=>
        {
            try
            {
                theme.SetTheme(DfuiThemeMode.Dark);theme.RegisterElement(cached);
                if(commercial){scene=new(this,window);await scene.Start(token);}
                Require(theme.AccentColor==DfuiAccentPresets.SignalYellow,"The fixed bright-accent fixture requires SignalYellow.");
                theme.ThemeChanged+=themePreference;theme.AccentColorChanged+=accentPreference;
                await WaitForCondition(()=>notice.IsLoaded&&trend.IsLoaded&&cached.IsLoaded,token);
                root.XamlRoot.Changed+=(_,_)=>rootChanges++;
                await Task.Delay(300,token);
                await Capture("baseline",ReadColors());
                timer.Start();
            }
            catch(Exception error){WriteReport(report,new{Result="FAIL",Error=error.ToString()});}
        });

        Dictionary<string,object?> ReadColors()
        {
            var titleBar=window.AppWindow.TitleBar;
            var colors=new Dictionary<string,Color?>
            {
                ["DfuiCaptionBackground"]=titleBar.ButtonBackgroundColor,["DfuiCaptionInactiveBackground"]=titleBar.ButtonInactiveBackgroundColor,
                ["DfuiCaptionForeground"]=titleBar.ButtonForegroundColor,["DfuiCaptionHoverForeground"]=titleBar.ButtonHoverForegroundColor,
                ["DfuiCaptionPressedForeground"]=titleBar.ButtonPressedForegroundColor,["DfuiCaptionHoverBackground"]=titleBar.ButtonHoverBackgroundColor,
                ["DfuiCaptionPressedBackground"]=titleBar.ButtonPressedBackgroundColor,["DfuiCaptionInactiveForeground"]=titleBar.ButtonInactiveForegroundColor
            };
            var ui=new UISettings();
            return new()
            {
                ["caption"]=colors.ToDictionary(x=>x.Key,x=>(object?)x.Value?.ToString()),
                ["editorInk"]=Describe(editor.Foreground),["cachedEditorInk"]=Describe(cachedEditor.Foreground),
                ["noticeSurface"]=Describe(Part<Border>(notice,"ContentRoot")?.Background),["noticeInk"]=Describe(Part<TextBlock>(notice,"Title")?.Foreground),
                ["cachedNoticeSurface"]=Describe(Part<Border>(cachedNotice,"ContentRoot")?.Background),
                ["cachedNoticeInk"]=Describe(Part<TextBlock>(cachedNotice,"Title")?.Foreground),
                ["checkFill"]=Describe(Part<Rectangle>(check,"NormalRectangle")?.Fill),
                ["toggleFill"]=Describe(Part<Rectangle>(toggle,"SwitchKnobBounds")?.Fill),
                ["sliderFill"]=Describe(Part<Rectangle>(slider,"HorizontalDecreaseRect")?.Fill),
                ["bornCheckFill"]=bornCheck is null?null:Describe(Part<Rectangle>(bornCheck,"NormalRectangle")?.Fill),
                ["bornToggleFill"]=bornToggle is null?null:Describe(Part<Rectangle>(bornToggle,"SwitchKnobBounds")?.Fill),
                ["bornSliderFill"]=bornSlider is null?null:Describe(Part<Rectangle>(bornSlider,"HorizontalDecreaseRect")?.Fill),
                ["disabledInk"]=Describe(disabled.Foreground),["disabledSurface"]=Describe(disabled.Background),
                ["plot"]=Describe(trend.PlotBrush),["surface"]=Describe(trend.Background),
                ["plotLayout"]=new{Samples=trend.DataPoints.Count,Width=Part<Canvas>(trend,"PART_Plot")?.ActualWidth,Height=Part<Canvas>(trend,"PART_Plot")?.ActualHeight,Lines=Descendants(trend).OfType<Polyline>().Count()},
                ["layout"]=new{EditorWidth=editor.ActualWidth,EditorHeight=editor.ActualHeight,RootWidth=root.ActualWidth,FrameWidth=frame.ActualWidth,
                    TitleBarWidth=((TitleBar)frame.FindName("LiveTitleBar")).ActualWidth,TitleBarHeight=((TitleBar)frame.FindName("LiveTitleBar")).ActualHeight,
                    Scale=root.XamlRoot.RasterizationScale,RootChanges=rootChanges},
                ["systemHighlight"]=ui.UIElementColor(UIElementType.Highlight).ToString(),
                ["systemHighlightText"]=ui.UIElementColor(UIElementType.HighlightText).ToString(),
                ["systemWindow"]=ui.UIElementColor(UIElementType.Window).ToString(),
                ["systemWindowText"]=ui.UIElementColor(UIElementType.WindowText).ToString(),
                ["actualTheme"]=root.ActualTheme.ToString(),["requestedTheme"]=frame.RequestedTheme.ToString()
            };
        }
        async Task Capture(string phase,Dictionary<string,object?> before)
        {
            if(phase=="baseline"){baselinePreferenceEvents=preferenceEvents;baselineRootChanges=rootChanges;}
            var checks=new Dictionary<string,bool>();var accessibility=new AccessibilitySettings();bool high=accessibility.HighContrast;
            void Check(string name,bool passed){checks[name]=passed;if(!passed)allFailures.Add(phase+": "+name);}
            bool Matches(Brush? brush,FrameworkElement owner,string key)=>brush is SolidColorBrush actual
                &&DfuiThemeResources.GetBrush(owner,key)is SolidColorBrush expected&&actual.Color==expected.Color&&actual.Opacity==expected.Opacity;
            Check("actual system contrast matches external phase",high==(phase is "night" or "desert"
                ||phase=="baseline"&&Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_START_HC")=="true"));
            Check("application theme remains explicitly dark",theme.CurrentMode==DfuiThemeMode.Dark&&frame.RequestedTheme==ElementTheme.Dark);
            if(dpiMode)
            {
                double scale=root.XamlRoot.RasterizationScale,expected=phase=="scaled"?1.25:1;
                Check("actual XamlRoot scale matches the external system change",Math.Abs(scale-expected)<.001);
                Check("DIP editor size survives physical-pixel rounding",Math.Abs((editor.ActualWidth-760)*scale)<=.51
                    &&Math.Abs((editor.ActualHeight-36)*scale)<=.51&&Math.Abs((root.ActualWidth-760)*scale)<=.51);
                var nativeTitle=(TitleBar)frame.FindName("LiveTitleBar");
                Check("native TitleBar remains inside the current viewport",nativeTitle.ActualWidth>0&&nativeTitle.ActualHeight>0
                    &&nativeTitle.ActualWidth<=frame.ActualWidth+.51/scale);
                if(phase!="baseline")Check("XamlRoot reports a change without replacing the view",rootChanges>baselineRootChanges);
            }
            Check("OS changes do not emit application preference events",preferenceEvents==baselinePreferenceEvents);
            Check("loaded editor binding and value retained",ReferenceEquals(originalBinding,editor.GetBindingExpression(TextBox.TextProperty))&&editor.Text==model.Text);
            Check("cached editor binding and value retained",ReferenceEquals(originalCachedBinding,cachedEditor.GetBindingExpression(TextBox.TextProperty))&&cachedEditor.Text==model.Text&&cached.IsLoaded);
            Check("loaded editor follows current ink",Matches(editor.Foreground,editor,"DfInk"));
            Check("reattached editor follows current ink",Matches(cachedEditor.Foreground,cachedEditor,"DfInk"));
            Check("loaded InfoBar follows native severity surface",Matches(Part<Border>(notice,"ContentRoot")?.Background,notice,"InfoBarErrorSeverityBackgroundBrush"));
            Check("cached InfoBar follows native severity surface",Matches(Part<Border>(cachedNotice,"ContentRoot")?.Background,cachedNotice,"InfoBarErrorSeverityBackgroundBrush"));
            Check("InfoBar state and error semantics retained",notice.IsOpen&&cachedNotice.IsOpen&&notice.Severity==InfoBarSeverity.Error&&cachedNotice.Severity==InfoBarSeverity.Error);
            bool NoticeContrast(InfoBar bar)=>Part<Border>(bar,"ContentRoot")?.Background is SolidColorBrush bg
                &&Part<TextBlock>(bar,"Title")?.Foreground is SolidColorBrush fg&&bg.Color.A==255&&fg.Color.A==255&&bg.Opacity==1&&fg.Opacity==1
                &&FeedbackContrast(bg.Color,fg.Color)>=4.5;
            Check("loaded and cached InfoBar retain text contrast",NoticeContrast(notice)&&NoticeContrast(cachedNotice));
            // Static native aliases cannot be validated by the DFUI general-purpose
            // resource walker: compare actual selected fills with the system role.
            // This fixture fixes a bright yellow accent and explicit Dark mode.
            var selectionColor=high?new UISettings().UIElementColor(UIElementType.Highlight):theme.AccentColor;
            bool SelectionFill(Brush? brush)=>brush is SolidColorBrush fill&&fill.Color==selectionColor&&fill.Opacity==1;
            Check("checked native fill follows current role",SelectionFill(Part<Rectangle>(check,"NormalRectangle")?.Fill));
            Check("toggled native fill follows current role",SelectionFill(Part<Rectangle>(toggle,"SwitchKnobBounds")?.Fill));
            Check("slider native fill follows current role",SelectionFill(Part<Rectangle>(slider,"HorizontalDecreaseRect")?.Fill));
            if(bornCheck is not null)
                Check(dpiMode?"controls created at the new scale retain native selection fills":"controls created during HC follow current role after every transition",
                    SelectionFill(Part<Rectangle>(bornCheck,"NormalRectangle")?.Fill)&&SelectionFill(Part<Rectangle>(bornToggle!,"SwitchKnobBounds")?.Fill)&&SelectionFill(Part<Rectangle>(bornSlider!,"HorizontalDecreaseRect")?.Fill));
            Check("native selection and disabled states retained",check.IsChecked==true&&toggle.IsOn&&slider.Value==60&&!disabled.IsEnabled);
            Check("trend snapshot identity and plot palette retained",ReferenceEquals(trend.Snapshot,snapshot)&&Matches(trend.PlotBrush,trend,"DfInk"));
            var lines=Descendants(trend).OfType<Polyline>().ToArray();
            Check("actual trend vectors retain their stroke bindings",lines.Length>0&&lines.All(line=>ReferenceEquals(line.Stroke,trend.PlotBrush)&&line.GetBindingExpression(Shape.StrokeProperty)is not null));
            var caption=(Dictionary<string,object?>)before["caption"]!;
            Check("caption colors follow active system ownership",high?caption.Values.All(x=>x is null):caption.All(x=>x.Value is string actual&&DfuiThemeResources.GetBrush(scroll,x.Key)is SolidColorBrush expected&&actual==expected.Color.ToString()));
            var expectedRoles=new Dictionary<string,object?>();
            foreach(var key in new[]{"DfInk","DfSurface","InfoBarErrorSeverityBackgroundBrush","CheckBoxCheckBackgroundFillChecked","ToggleSwitchFillOn","SliderTrackValueFill"})expectedRoles[key]=Describe(DfuiThemeResources.GetBrush(editor,key));
            object? integrated=scene is not null?await scene.Observe(phase):null;
            var value=new{Result=checks.Values.All(x=>x)?"PASS":"FAIL",Phase=phase,Identity=identity,ProcessId=Environment.ProcessId,MainHwnd=WinRT.Interop.WindowNative.GetWindowHandle(window).ToInt64(),Commercial=integrated,SystemHighContrast=high,Scheme=accessibility.HighContrastScheme,ActualThemeEvents=actualThemeEvents,PreferenceEvents=preferenceEvents,RasterizationScale=root.XamlRoot.RasterizationScale,Checks=checks,BeforeReattach=before,AfterReattach=ReadColors(),ResolvedResources=expectedRoles,ExpectedSelectedFill=selectionColor.ToString(),DpiMode=dpiMode,XamlRootChanges=rootChanges};
            phases.Add(value);WriteReport(Path.Combine(folder,phase+".json"),value);status.Text="Live phase: "+phase;
        }
        static object? Describe(Brush? brush)=>brush is SolidColorBrush solid?new{Color=solid.Color.ToString(),solid.Opacity}:null;
    }
}
#endif
