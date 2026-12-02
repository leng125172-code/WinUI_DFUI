using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using Windows.UI;
using Windows.UI.ViewManagement;
using System.Text.Json;

namespace WinUI.DFUI.Demo;

// Opt-in acceptance-only code. It observes the actual MainWindow navigation and
// singleton Demo pages; it never changes a theme or refreshes a visual resource.
internal static class CachedThemeObserver
{
    private sealed record Field(FrameworkElement Control, DependencyProperty Property, string Path, BindingMode Mode);
    private sealed record Saved(FrameworkElement Page, object Model, object Source, Guid Identity, Dictionary<string,Field> Fields, Dictionary<string,FrameworkElement> Visuals);
    internal static void Attach(MainWindow window)
    {
        string? folder=Environment.GetEnvironmentVariable("DFUI_DEMO_ACCEPTANCE_RESULTS");
        if(string.IsNullOrWhiteSpace(folder))return;
        Directory.CreateDirectory(folder);
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        var saved=new Dictionary<string,Saved>();string last="";bool busy=false;
        timer.Tick+=async(_,_)=>
        {
            string request=Path.Combine(folder,"request.txt");if(busy||!File.Exists(request))return;
            string command=File.ReadAllText(request).Trim();if(command==last)return;
            busy=true;last=command;
            try
            {
                var frame=Descendants(window.Content).OfType<Frame>().Single(f=>AutomationProperties.GetAutomationId(f)=="WorkspaceFrame");
                var navigation=App.GetService<IDfuiNavigationServiceFactory>().Create(frame);
                if (command == "interactions-cancel-reentry")
                {
                    Write(command, await InteractionLifecycleObserver.ObserveAsync(window, navigation));
                    return;
                }
                if (command.StartsWith("settings-", StringComparison.Ordinal))
                {
                    Write(command, await SettingsRegressionObserver.ObserveAsync(command, window, navigation.CurrentView));
                    return;
                }
                string kind=command.Split('-')[0];bool input=kind=="inputs";
                var checks=new Dictionary<string,bool>();var colors=new Dictionary<string,object?>();
                var theme=App.GetService<IDfuiThemeService>();
                void Check(string name,bool condition)=>checks[name]=condition;
                if(command.Contains("detached",StringComparison.Ordinal))
                {
                    var old=saved[kind];Check("actual Settings route is displayed",navigation.CurrentView is SettingsPage);
                    Check("retained singleton page is unloaded",!old.Page.IsLoaded&&old.Page.Parent is null);
                    Check("original DataContext remains attached",ReferenceEquals(old.Page.DataContext,old.Model));
                    Check("Settings changed theme while original page was detached",theme.CurrentMode==(command.EndsWith("dark",StringComparison.Ordinal)?DfuiThemeMode.Dark:DfuiThemeMode.Light));
                    Write(command,new{Result=checks.Values.All(v=>v)?"PASS":"FAIL",ProcessId=Environment.ProcessId,Command=command,Identity=old.Identity,Checks=checks,Theme=theme.CurrentMode.ToString(),Route=navigation.Current?.Key});return;
                }
                var page=navigation.CurrentView??throw new Exception("No actual routed page.");
                if(input&&page is not InputGalleryPage||!input&&page is not FeedbackGalleryPage)throw new Exception("Unexpected actual route: "+page.GetType());
                var model=page.DataContext??throw new Exception("Missing DataContext.");
                if(command.EndsWith("model",StringComparison.Ordinal)){((InputGalleryViewModel)model).Station="ST-05";await Task.Delay(200);}
                await Task.Delay(350);
                Dictionary<string,Field> fields=input?new()
                {
                    ["GalleryTextBox"]=Bind("GalleryTextBox",TextBox.TextProperty,"Station",BindingMode.TwoWay),
                    ["GalleryNumberBox"]=Bind("GalleryNumberBox",NumberBox.ValueProperty,"Quantity",BindingMode.TwoWay),
                    ["GalleryComboBox"]=Bind("GalleryComboBox",ComboBox.SelectedIndexProperty,"ModeIndex",BindingMode.TwoWay),
                    ["GalleryToggleSwitch"]=Bind("GalleryToggleSwitch",ToggleSwitch.IsOnProperty,"Automatic",BindingMode.TwoWay),
                    ["GallerySlider"]=Bind("GallerySlider",Slider.ValueProperty,"Speed",BindingMode.TwoWay),
                    ["GalleryCheckBox"]=Bind("GalleryCheckBox",CheckBox.IsCheckedProperty,"Inspection",BindingMode.TwoWay)
                }:new()
                {
                    ["FeedbackLoadedContent"]=Bind("FeedbackLoadedContent",TextBox.TextProperty,"Note",BindingMode.TwoWay),
                    ["FeedbackProgressBar"]=Bind("FeedbackProgressBar",ProgressBar.ValueProperty,"Percent",BindingMode.OneWay)
                };
                object source=input?((InputGalleryViewModel)model).Devices:((FeedbackGalleryViewModel)model).ReloadCommand;
                string[] visualIds=input?["InputGalleryTitle","InputGallerySummary","GalleryCheckBox","GalleryDisabledTextBox"]:["FeedbackGalleryTitle","FeedbackInformation","FeedbackSuccess","FeedbackWarning","FeedbackError"];
                var visuals=visualIds.ToDictionary(id=>id,id=>Find<FrameworkElement>(page,id));
                if(command.EndsWith("baseline",StringComparison.Ordinal))saved.Add(kind,new(page,model,source,Guid.NewGuid(),fields,visuals));
                var baseline=saved[kind];
                Check("same actual singleton page",ReferenceEquals(page,baseline.Page)&&page.IsLoaded);
                Check("same actual ViewModel and source",ReferenceEquals(model,baseline.Model)&&ReferenceEquals(source,baseline.Source));
                foreach(var (id,field) in fields)
                {
                    var binding=field.Control.GetBindingExpression(field.Property)?.ParentBinding;
                    Check(id+" control and binding source/path/mode retained",ReferenceEquals(field.Control,baseline.Fields[id].Control)
                        &&ReferenceEquals(field.Control.DataContext,model)&&binding is not null&&binding.Path.Path==field.Path&&binding.Mode==field.Mode&&binding.Source is null&&binding.RelativeSource is null&&string.IsNullOrEmpty(binding.ElementName));
                }
                foreach(var (id,visual) in visuals)Check(id+" rendered object retained",ReferenceEquals(visual,baseline.Visuals[id]));
                var canvas=((Grid)window.Content).Background;
                var heading=(TextBlock)visuals[input?"InputGalleryTitle":"FeedbackGalleryTitle"];
                Check("actual heading and canvas roles remain readable",Matches(heading.Foreground,page,"DfInk")&&Matches(canvas,page,"DfCanvas")&&Contrast(canvas,heading.Foreground)>=4.5);
                colors["headingInk"]=Describe(heading.Foreground);colors["canvas"]=Describe(canvas);
                var expected=command.Contains("dark",StringComparison.Ordinal)?ElementTheme.Dark:ElementTheme.Light;
                Check("actual page inherits chosen theme",page.ActualTheme==expected&&theme.CurrentMode==(expected==ElementTheme.Dark?DfuiThemeMode.Dark:DfuiThemeMode.Light));
                Check("actual system remains non-HC at96DPI",!new AccessibilitySettings().HighContrast&&page.XamlRoot.RasterizationScale==1);
                foreach(var text in Descendants(page).OfType<TextBlock>().Where(t=>t.Style is not null&&t.Text.Length>0))
                    colors["text:"+text.Text]=Describe(text.Foreground);
                var editor=(TextBox)fields[input?"GalleryTextBox":"FeedbackLoadedContent"].Control;
                Check("editor actual ink follows DfInk",Matches(editor.Foreground,page,"DfInk"));
                colors["editorInk"]=Describe(editor.Foreground);colors["editorBackground"]=Describe(editor.Background);
                colors["nativeEditorHosts"]=Descendants(editor).OfType<FrameworkElement>().Where(x=>x.Name.Length>0).Select(x=>new{x.Name,Type=x.GetType().FullName,Ink=Describe((x as Control)?.Foreground),Surface=Describe(x is Border b?b.Background:(x as Panel)?.Background),x.Opacity}).ToArray();
                colors["editorTemplateBackground"]=Describe(Part<Border>(editor,"BorderElement")?.Background);
                if(input)
                {
                    var m=(InputGalleryViewModel)model;string station=command.EndsWith("model",StringComparison.Ordinal)?"ST-05":command.EndsWith("edit",StringComparison.Ordinal)?"ST-04":"ST-03";
                    Check("edited draft and model remain synchronized",m.Station==station&&editor.Text==station&&m.Quantity==45&&m.Speed==75&&m.ModeIndex==1&&m.Automatic&&m.Inspection==true);
                    Check("quantity and selection controls retain model values",((NumberBox)fields["GalleryNumberBox"].Control).Value==45&&((Slider)fields["GallerySlider"].Control).Value==75&&((ComboBox)fields["GalleryComboBox"].Control).SelectedIndex==1&&((ToggleSwitch)fields["GalleryToggleSwitch"].Control).IsOn&&((CheckBox)fields["GalleryCheckBox"].Control).IsChecked==true&&!((Control)visuals["GalleryDisabledTextBox"]).IsEnabled);
                    var summary=Find<TextBlock>(page,"InputGallerySummary");Check("bound summary remains current",summary.Text==m.Summary&&Matches(summary.Foreground,page,"DfQuiet")&&Contrast(canvas,summary.Foreground)>=4.5);
                    colors["summaryInk"]=Describe(summary.Foreground);colors["summary"]=summary.Text;
                }
                else
                {
                    var m=(FeedbackGalleryViewModel)model;
                    Check("edited content and progress preserved",m.Note=="ST-09 retained"&&editor.Text==m.Note&&m.Percent==70&&((ProgressBar)fields["FeedbackProgressBar"].Control).Value==70&&m.State==IndustrialViewState.Content&&!m.ReloadCommand.IsRunning);
                    foreach(string severity in new[]{"Information","Success","Warning","Error"})
                    {
                        var bar=Find<InfoBar>(page,"Feedback"+severity);var bg=Part<Border>(bar,"ContentRoot")?.Background;
                        var titleNode=Part<TextBlock>(bar,"Title");var messageNode=Descendants(bar).OfType<TextBlock>().SingleOrDefault(t=>t.Text==bar.Message);
                        var title=titleNode?.Foreground;var message=messageNode?.Foreground;double titleContrast=RenderedContrast(titleNode),messageContrast=RenderedContrast(messageNode);
                        string role="InfoBar"+(severity=="Information"?"Informational":severity)+"SeverityBackgroundBrush";
                        Check(severity+" native surface follows current role",Matches(bg,bar,role)&&bar.IsOpen&&bar.Severity==Enum.Parse<InfoBarSeverity>(severity=="Information"?"Informational":severity));
                        Check(severity+" actual text contrast",titleContrast>=4.5&&messageContrast>=4.5);
                        colors[severity]=new{Surface=Describe(bg),Title=Describe(title),Message=Describe(message),Role=Describe(DfuiThemeResources.GetBrush(bar,role)),Severity=bar.Severity.ToString(),TitleContrast=titleContrast,MessageContrast=messageContrast};
                    }
                }
                colors["values"]=input?(object)new{((InputGalleryViewModel)model).Station,((InputGalleryViewModel)model).Quantity,((InputGalleryViewModel)model).Speed,Editor=editor.Text}:new{((FeedbackGalleryViewModel)model).Note,((FeedbackGalleryViewModel)model).Percent,State=((FeedbackGalleryViewModel)model).State.ToString(),Editor=editor.Text};
                Write(command,new{Result=checks.Values.All(v=>v)?"PASS":"FAIL",ProcessId=Environment.ProcessId,Command=command,Identity=baseline.Identity,Checks=checks,Colors=colors,Theme=theme.CurrentMode.ToString(),ActualTheme=page.ActualTheme.ToString(),Route=navigation.Current?.Key,PageType=page.GetType().FullName,ModelType=model.GetType().FullName,RasterizationScale=page.XamlRoot.RasterizationScale});
                Field Bind(string id,DependencyProperty property,string path,BindingMode mode)=>new(Find<FrameworkElement>(page,id),property,path,mode);
            }
            catch(Exception error){Write(command,new{Result="FAIL",ProcessId=Environment.ProcessId,Command=command,Error=error.ToString()});}
            finally{busy=false;}
        };
        window.Closed+=(_,_)=>timer.Stop();timer.Start();
        void Write(string command,object value){string path=Path.Combine(folder,command+".json");File.WriteAllText(path+".tmp",JsonSerializer.Serialize(value,new JsonSerializerOptions{WriteIndented=true}));File.Move(path+".tmp",path,true);}
    }
    private static T Find<T>(DependencyObject page,string id)where T:FrameworkElement=>Descendants(page).OfType<T>().Single(x=>AutomationProperties.GetAutomationId(x)==id);
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {yield return root;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in Descendants(VisualTreeHelper.GetChild(root,i)))yield return child;}
    private static T? Part<T>(DependencyObject root,string name)where T:FrameworkElement=>Descendants(root).OfType<T>().FirstOrDefault(x=>x.Name==name);
    private static object? Describe(Brush? b)=>b is SolidColorBrush c?new{Color=c.Color.ToString(),c.Opacity}:null;
    private static bool Matches(Brush? b,FrameworkElement owner,string key)=>b is SolidColorBrush c&&DfuiThemeResources.GetBrush(owner,key)is SolidColorBrush e&&c.Color==e.Color&&c.Opacity==e.Opacity;
    // Compose actual visual Border/Panel layers; native InfoBar inks/surfaces may
    // be translucent. Control.Background is not itself another rendered layer.
    private static double RenderedContrast(TextBlock? text)
    {
        if(text?.Foreground is not SolidColorBrush ink||text.Opacity!=1)return 0;
        var layers=new List<SolidColorBrush>();DependencyObject? node=VisualTreeHelper.GetParent(text);bool opaque=false;
        while(node is not null)
        {
            if(node is FrameworkElement element&&element.Opacity!=1)return 0;
            Brush? brush=node is Border b?b.Background:node is Panel p?p.Background:null;
            if(brush is SolidColorBrush solid&&solid.Color.A>0&&solid.Opacity>0)
            {layers.Add(solid);if(solid.Color.A==255&&solid.Opacity==1){opaque=true;break;}}
            node=VisualTreeHelper.GetParent(node);
        }
        if(!opaque)return 0;
        static double[] Over(SolidColorBrush fg,double[] bg){double a=fg.Color.A/255d*fg.Opacity;return[fg.Color.R/255d*a+bg[0]*(1-a),fg.Color.G/255d*a+bg[1]*(1-a),fg.Color.B/255d*a+bg[2]*(1-a)];}
        double[] surface=[0,0,0];for(int i=layers.Count-1;i>=0;i--)surface=Over(layers[i],surface);double[] foreground=Over(ink,surface);
        static double L(double[] c){static double F(double v)=>v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);return .2126*F(c[0])+.7152*F(c[1])+.0722*F(c[2]);}
        double x=L(surface),y=L(foreground);return(Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
    private static double Contrast(Brush? first,Brush? second)
    {
        if(first is not SolidColorBrush bg||second is not SolidColorBrush fg||bg.Color.A!=255||fg.Color.A!=255||bg.Opacity!=1||fg.Opacity!=1)return 0;
        static double L(Color c){static double F(byte b){double v=b/255d;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}return .2126*F(c.R)+.7152*F(c.G)+.0722*F(c.B);}
        double x=L(bg.Color),y=L(fg.Color);return(Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}
