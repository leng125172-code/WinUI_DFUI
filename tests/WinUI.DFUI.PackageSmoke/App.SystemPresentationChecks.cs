// ============================================================================
// 文件名称 / File Name   : App.SystemPresentationChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 SystemPresentationChecks.cs / Renamed from SystemPresentationChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查系统配色下的界面呈现。
//                          Checks rendering with system colors in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Controls;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 验证 SystemPresentation 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for SystemPresentation.</para>
/// </summary>
public partial class App
{
    private static bool SystemAcceptance=>Environment.GetEnvironmentVariable("DFUI_SMOKE_SYSTEM_ACCEPTANCE")=="true";
    private static readonly List<object> SystemPalettes=[];
    private static readonly List<object> IndustrialPresentations=[];
    private static async Task CaptureIndustrialPresentation(Control surface,string label,string surfaceRole="DfSurface")
    {
        if(!SystemAcceptance)return;
        await CaptureSystemPalette(surface,label,surfaceRole:surfaceRole);
        bool highContrast=new AccessibilitySettings().HighContrast;
        static bool Presented(TextBlock text)
        {
            if(!text.IsLoaded||text.ActualWidth<=0||text.ActualHeight<=0||string.IsNullOrWhiteSpace(text.Text))return false;
            // InfoBar draws one symbol over another glyph. Its foreground mark is
            // measured against that sibling shape by the A1 icon check, not the page.
            if(text.Name is "StandardIcon" or "IconBackground")
                for(DependencyObject? parent=VisualTreeHelper.GetParent(text);parent is not null;parent=VisualTreeHelper.GetParent(parent))
                    if(parent is InfoBar)return false;
            for(DependencyObject? node=text;node is not null;node=VisualTreeHelper.GetParent(node))
            {
                if(node is FrameworkElement element&&element.Visibility!=Visibility.Visible)return false;
                if(node is Control control&&!control.IsEnabled)return false;
            }
            return true;
        }
        var texts=Descendants(surface).OfType<TextBlock>().Where(Presented).ToArray();
        var observations=texts.Select(t=>new{t.Name,t.Text,Contrast=RenderedSystemContrast(t),Width=t.ActualWidth,Height=t.ActualHeight}).ToArray();
        var state=surface switch
        {
            IndustrialAlarmBanner banner=>banner.MessageText+" | "+banner.SeverityText+" | "+banner.PositionText,
            IndustrialConfirmAction action=>action.Label+" | "+action.StatusText+" | "+action.HintText,
            IndustrialNumPad pad=>pad.DisplayText,
            IndustrialRadialGauge gauge=>gauge.Label+" | "+gauge.ValueText+" | "+gauge.Unit+" | "+gauge.StatusText,
            IndustrialStepIndicator steps=>steps.SummaryText,
            IndustrialWorkspaceTabs workspace=>workspace.SummaryText,
            _=>surface.GetType().Name
        };
        // Disabled native actions use their system disabled palette and are deliberately
        // excluded above. Enabled text is measured against its actual visual background.
        bool readable=!highContrast||observations.All(t=>t.Contrast>=4.5);
        IndustrialPresentations.Add(new{Label=label,SystemHighContrast=highContrast,Scheme=new AccessibilitySettings().HighContrastScheme,
            Scale=surface.XamlRoot.RasterizationScale,Type=surface.GetType().Name,State=state,EnabledTextCount=texts.Length,EnabledTextReadable=readable,Texts=observations});
        WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!,"industrial-system-presentations.json"),IndustrialPresentations.ToArray());
        Require(texts.Length>0&&!string.IsNullOrWhiteSpace(state)&&readable,label+" enabled text/state failed actual system contrast checks");
    }
    internal static void PrepareSystemAcceptance(Window window)
    {
        if(!SystemAcceptance)return;
        var canvas=(Grid)XamlReader.Load("""<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Background="{ThemeResource DfCanvas}"/>""");
        var content=window.Content;window.Content=null;canvas.Children.Add(content);window.Content=canvas;
    }
    private static async Task CaptureSystemPalette(Control surface,string label,Control? inkOwner=null,string surfaceRole="DfSurface")
    {
        if(!SystemAcceptance)return;
        await Task.Delay(200);inkOwner??=surface;
        var bg=BrushColor(surface.Background,label+" surface");var fg=BrushColor(inkOwner.Foreground,label+" ink");
        var expectedBg=BrushColor(DfuiThemeResources.GetBrush(surface,surfaceRole),"surface role");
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
            Brush? brush=node is Border b?b.Background:node is Panel p?p.Background:node is ContentPresenter c?c.Background:null;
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
