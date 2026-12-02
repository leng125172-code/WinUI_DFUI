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
        bool nativeNotice=true;object? noticeData=null;object? taskData=null;
        if(surface is IndustrialNotificationCenter)
        {
            var bar=Descendants(surface).OfType<InfoBar>().FirstOrDefault(b=>b.IsOpen)??throw new Exception("Loaded native notification InfoBar missing");
            var nativeBg=BrushColor(Part<Border>(bar,"ContentRoot")?.Background,"native notification background");
            var nativeInk=BrushColor(Part<TextBlock>(bar,"Title")?.Foreground,"native notification title");
            nativeNotice=FeedbackContrast(nativeBg,nativeInk)>=4.5&&(!hc||(nativeBg==ui.UIElementColor(UIElementType.Window)&&nativeInk==ui.UIElementColor(UIElementType.WindowText)));
            noticeData=new{bar.Title,Severity=bar.Severity.ToString(),bar.IsOpen,Background=nativeBg.ToString(),Foreground=nativeInk.ToString()};
        }
        if(inkOwner is IndustrialTaskCard task)
        {
            var snapshot=task.Snapshot??throw new Exception("Task snapshot missing");
            var id=Descendants(task).OfType<TextBlock>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TaskExecutionId");
            var state=Descendants(task).OfType<TextBlock>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TaskState");
            Require(Guid.TryParse(id.Text,out var actualId)&&actualId==snapshot.ExecutionId&&state.Text==task.StatusText,"Actual task labels lost execution identity/state");
            taskData=new{ExecutionId=id.Text,State=snapshot.State.ToString(),StatusText=state.Text,snapshot.Progress};
        }
        var entry=new{Label=label,SystemHighContrast=hc,Scheme=new AccessibilitySettings().HighContrastScheme,Scale=surface.XamlRoot.RasterizationScale,
            Background=bg.ToString(),Foreground=fg.ToString(),ExpectedBackground=expectedBg.ToString(),ExpectedForeground=expectedFg.ToString(),
            SystemWindow=ui.UIElementColor(UIElementType.Window).ToString(),SystemWindowText=ui.UIElementColor(UIElementType.WindowText).ToString(),
            TemplateTextCount=texts.Length,MatchingInkTextCount=matches,Contrast=FeedbackContrast(bg,fg),Checks=new{roles,system,readable,renderedBorder=border,nativeNotice},NativeNotification=noticeData,Task=taskData,
            Texts=texts.Select(t=>new{t.Name,t.Text,Color=BrushColor(t.Foreground,"rendered text").ToString()}).ToArray()};
        SystemPalettes.Add(entry);WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!,"system-palettes.json"),SystemPalettes.ToArray());
        Require(roles&&system&&readable&&border&&nativeNotice,label+" actual palette/template failed system presentation checks");
    }
}
#endif
