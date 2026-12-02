#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Controls;
namespace WinUI.DFUI.PackageSmoke;
public partial class App
{
    private static bool SystemAcceptance=>Environment.GetEnvironmentVariable("DFUI_SMOKE_SYSTEM_ACCEPTANCE")=="true";
    private static readonly List<object> SystemPalettes=[];
    private static void PrepareSystemAcceptance(Window window)
    {
        if(!SystemAcceptance)return;
        var canvas=(Grid)XamlReader.Load("""<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Background="{ThemeResource DfCanvas}"/>""");
        var content=window.Content;window.Content=null;canvas.Children.Add(content);window.Content=canvas;
    }
    private static async Task CaptureSystemPalette(Control surface,string label,Control? inkOwner=null)
    {
        if(!SystemAcceptance)return;
        await Task.Delay(200);inkOwner??=surface;
        var bg=BrushColor(surface.Background,label+" surface");var fg=BrushColor(inkOwner.Foreground,label+" ink");
        var expectedBg=BrushColor(DfuiThemeResources.GetBrush(surface,"DfSurface"),"surface role");
        var expectedFg=BrushColor(DfuiThemeResources.GetBrush(inkOwner,"DfInk"),"ink role");
        var ui=new UISettings();bool hc=new AccessibilitySettings().HighContrast;
        var texts=Descendants(inkOwner).OfType<TextBlock>().Where(t=>t.IsLoaded&&t.ActualWidth>0&&t.ActualHeight>0&&t.Foreground is SolidColorBrush).ToArray();
        int matches=texts.Count(t=>BrushColor(t.Foreground,"rendered text")==fg);
        bool border=Descendants(surface).OfType<Border>().Any(b=>b.IsLoaded&&b.ActualWidth>0&&b.Background is SolidColorBrush solid&&solid.Color==bg&&solid.Opacity==1);
        bool roles=bg==expectedBg&&fg==expectedFg;
        bool system=!hc||(bg==ui.UIElementColor(UIElementType.Window)&&fg==ui.UIElementColor(UIElementType.WindowText));
        bool readable=FeedbackContrast(bg,fg)>=4.5&&texts.Length>0&&(!hc||matches>0);
        bool nativeNotice=true,taskReadable=true,noticeStatusReadable=true;object? noticeData=null;object? taskData=null;
        if(surface is IndustrialNotificationCenter)
        {
            var bar=Descendants(surface).OfType<InfoBar>().FirstOrDefault(b=>b.IsOpen)??throw new Exception("Loaded native notification InfoBar missing");
            var nativeBg=BrushColor(Part<Border>(bar,"ContentRoot")?.Background,"native notification background");
            var title=Part<TextBlock>(bar,"Title");
            var nativeInk=BrushColor(title?.Foreground,"native notification title");
            double nativeContrast=RenderedSystemContrast(title);
            nativeNotice=nativeContrast>=4.5&&(!hc||(nativeBg==ui.UIElementColor(UIElementType.Window)&&nativeInk==ui.UIElementColor(UIElementType.WindowText)));
            var card=Descendants(surface).OfType<IndustrialNotificationCard>().First(c=>c.IsLoaded);
            var status=Descendants(card).OfType<TextBlock>().Single(t=>Grid.GetRow(t)==1&&t.Text==card.StatusText);
            double statusContrast=RenderedSystemContrast(status);noticeStatusReadable=statusContrast>=4.5;
            noticeData=new{Status=card.StatusText,StatusContrast=statusContrast,StatusInk=BrushColor(status.Foreground,"notification status").ToString(),bar.Title,Severity=bar.Severity.ToString(),bar.IsOpen,Background=nativeBg.ToString(),Foreground=nativeInk.ToString(),Contrast=nativeContrast};
        }
        if(inkOwner is IndustrialTaskCard task)
        {
            var snapshot=task.Snapshot??throw new Exception("Task snapshot missing");
            var id=Descendants(task).OfType<TextBlock>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TaskExecutionId");
            var state=Descendants(task).OfType<TextBlock>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TaskState");
            Require(Guid.TryParse(id.Text,out var actualId)&&actualId==snapshot.ExecutionId&&state.Text==task.StatusText,"Actual task labels lost execution identity/state");
            double idContrast=RenderedSystemContrast(id),stateContrast=RenderedSystemContrast(state);
            var retry=Descendants(task).OfType<TextBlock>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TaskRetrySource");
            double? retryContrast=snapshot.RetryOfExecutionId is not null?RenderedSystemContrast(retry):null;
            taskReadable=idContrast>=4.5&&stateContrast>=4.5&&(retryContrast is null||retryContrast>=4.5);
            taskData=new{IdContrast=idContrast,StateContrast=stateContrast,RetrySourceContrast=retryContrast,IdInk=BrushColor(id.Foreground,"execution id").ToString(),ExecutionId=id.Text,State=snapshot.State.ToString(),StatusText=state.Text,snapshot.Progress};
        }
        var entry=new{Label=label,SystemHighContrast=hc,Scheme=new AccessibilitySettings().HighContrastScheme,Scale=surface.XamlRoot.RasterizationScale,
            Background=bg.ToString(),Foreground=fg.ToString(),ExpectedBackground=expectedBg.ToString(),ExpectedForeground=expectedFg.ToString(),
            SystemWindow=ui.UIElementColor(UIElementType.Window).ToString(),SystemWindowText=ui.UIElementColor(UIElementType.WindowText).ToString(),
            TemplateTextCount=texts.Length,MatchingInkTextCount=matches,Contrast=FeedbackContrast(bg,fg),Checks=new{roles,system,readable,renderedBorder=border,nativeNotice,taskReadable,noticeStatusReadable},NativeNotification=noticeData,Task=taskData,
            Texts=texts.Select(t=>new{t.Name,t.Text,Color=BrushColor(t.Foreground,"rendered text").ToString()}).ToArray()};
        SystemPalettes.Add(entry);WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!,"system-palettes.json"),SystemPalettes.ToArray());
        Require(roles&&system&&readable&&border&&nativeNotice&&taskReadable&&noticeStatusReadable,label+" actual palette/template failed system presentation checks");
    }
    private static double RenderedSystemContrast(TextBlock? text)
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
}
#endif
