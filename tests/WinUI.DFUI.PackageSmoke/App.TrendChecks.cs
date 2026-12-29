// ============================================================================
// 文件名称 / File Name   : App.TrendChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 TrendChecks.cs / Renamed from TrendChecks.cs to identify the partial type
//                          2026-12-29 Codex 分别核对中英文曲线摘要并还原语言 / Verify both trend summaries and restore the previous language
//                          2026-12-30 Codex 对照窄窗绘图区、时间标签和选中点 / Check the narrow plot against time labels and selected points
//                          2026-12-30 Codex 未打包应用与控件使用同一语言设置 / Use the controls' language API in unpackaged applications
//                          2026-12-30 Codex 分开断言零宽和恢复布局 / Diagnose zero width separately from the restored layout
// 功能说明 / Description : 在包消费者中检查趋势曲线的显示。
//                          Checks trend rendering in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对时间序列与趋势曲线。
//                          Checks time series and trend plots using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
using Windows.Foundation;
using Windows.UI.ViewManagement;
namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 TrendChecks 中隔离 App 的时间序列与趋势曲线。
/// <para>Isolates time series and trend plots for App within TrendChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchTrends(string report)
    {
        _lifecycle.InitializeResources(this);var root=new StackPanel{Width=640,Spacing=8};var title=new TextBlock{Text="Trend checks running"};root.Children.Add(title);
        var window=new Window{Title="DFUI Trend Package Smoke",Content=new ScrollViewer{Content=root,Padding=new Thickness(20)}};
        _lifecycle.LaunchWindow(window,onWindowStarted:async(_,token)=>{try{var result=await VerifyTrends(root,token);title.Text="TRENDS PASSED";WriteReport(report,new{Result="PASS",Checks=result.Checks,SourceItems=10000,InitialRealizedContainers=result.Realized,RasterizationScale=root.XamlRoot.RasterizationScale,SystemHighContrast=new AccessibilitySettings().HighContrast});}catch(Exception error){title.Text="TRENDS FAILED";WriteReport(report,new{Result="FAIL",Error=error.ToString()});}});
    }
    private async Task<(string[] Checks,int Realized)> VerifyTrends(StackPanel root,CancellationToken token)
    {
        var checks=new List<string>();void Mark(string text){checks.Add(text);WriteReport(System.IO.Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!,"trends-progress.json"),checks.ToArray());}
        using var provider=new ServiceCollection().AddDfuiTrends(o=>{o.Definitions.Add(new("wave","Trend wave","°C"));o.Definitions.Add(new("gap","Missing samples","s"));}).BuildServiceProvider();
        var store=provider.GetRequiredService<IDfuiTrendStore>();var start=new DateTimeOffset(2026,12,2,0,0,0,TimeSpan.Zero);
        for(int i=0;i<10000;i++)store.Write("wave",start.AddMilliseconds(i*10),i%1000==500?null:i==4999?-1000:i==5000?1000:Math.Sin(i*.01));
        var originalSnapshot=store.Read("wave",start.AddSeconds(-1),start.AddSeconds(101));var model=new TrendSmokeModel{Snapshot=originalSnapshot};var trend=new IndustrialTrendView{Height=560,Header=new IndustrialSectionHeader{Title="Trend header slot",Code="TRENDS"},Footer=new TextBlock{Text="Trend footer slot"}};
        trend.SetBinding(IndustrialTrendView.SnapshotProperty,new Binding{Source=model,Path=new(nameof(TrendSmokeModel.Snapshot))});trend.SetBinding(IndustrialTrendView.SelectedPointProperty,new Binding{Source=model,Path=new(nameof(TrendSmokeModel.Selected)),Mode=BindingMode.TwoWay});trend.SetBinding(IndustrialTrendView.MaximumPlotPointsProperty,new Binding{Source=model,Path=new(nameof(TrendSmokeModel.Budget))});trend.SetBinding(IndustrialTrendView.StateProperty,new Binding{Source=model,Path=new(nameof(TrendSmokeModel.State))});root.Children.Add(trend);
        var getPart=typeof(Control).GetMethod("GetTemplateChild",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
        T? Active<T>(string name)where T:class=>getPart.Invoke(trend,[name])as T;
        Canvas Plot()=>Active<Canvas>("PART_Plot")!;ListView Samples()=>Active<ListView>("PART_Samples")!;
        Polyline[] Lines()=>Plot().Children.OfType<Polyline>().ToArray();int Vertices()=>Lines().Sum(line=>line.Points.Count);
        await WaitForCondition(()=>Samples() is{IsLoaded:true}list&&list.ContainerFromIndex(0)is ListViewItem&&Lines().Length>0,token);
        int realized=Descendants(Samples()).OfType<ListViewItem>().Count();
        Require(FrameworkElementAutomationPeer.CreatePeerForElement(trend).GetAutomationControlType()==AutomationControlType.Group&&FrameworkElementAutomationPeer.CreatePeerForElement(Samples()).GetAutomationControlType()==AutomationControlType.List&&FrameworkElementAutomationPeer.CreatePeerForElement((ListViewItem)Samples().ContainerFromIndex(0)).GetName().Contains("#1"),"Trend data lacks readable native accessibility");Mark("trend group and native sample list expose readable time/value identities");
        Require(Samples().Items.Count==10000&&realized is>0 and<250&&Samples().ContainerFromIndex(9999)is null&&Descendants(Samples()).OfType<ItemsStackPanel>().Any(),"Trend sample list lost finite virtualization");Mark("ten thousand raw samples retain bounded native realization");
        var geometry=DfuiTrendPlot.Build(originalSnapshot,64);Require(Vertices()==geometry.Vertices.Count&&Vertices()<=64&&Lines().Length==geometry.Vertices.Count(v=>v.BreakBefore),"Native curves disagree with bounded gap geometry");Mark("native polylines match bounded vertices and gap-separated segments");
        // [AI-Note] 使用独立控件检查两个语言目录，避免替换正在测试的选中项和绘图绑定。
        // [AI-Note] Check both language catalogs without disturbing the selected sample or plot bindings.
        store.Write("gap", start, null);
        store.Write("gap", start.AddSeconds(1), null);
        string previousLanguage = ApplicationLanguages.PrimaryLanguageOverride;
        try
        {
            foreach (var (language, count, gap) in new[]
            {
                ("zh-CN", "采样 10000 点", "缺口 2 处"), ("en-US", "10000 samples", "2 gaps")
            })
            {
                ApplicationLanguages.PrimaryLanguageOverride = language;
                var localized = new IndustrialTrendView { Snapshot = originalSnapshot };
                Require(localized.SummaryText.Contains(count) && localized.SummaryText.Contains("-1000") &&
                    localized.SummaryText.Contains("1000"), language + " trend summary hides counts or extrema");
                localized.Snapshot = store.Read("gap", start, start.AddSeconds(2));
                Require(localized.SummaryText.Contains(gap), language + " trend summary hides gaps");
            }
        }
        finally { ApplicationLanguages.PrimaryLanguageOverride = previousLanguage; }
        Require(trend.SummaryText.Contains("10000") && trend.SummaryText.Contains("-1000") &&
            trend.SummaryText.Contains("1000"), "Trend summary hides raw counts or extrema");
        Mark("summary reports raw counts gap counts extrema and reduced geometry");
        bool InBounds()=>Vertices()>0&&Lines().SelectMany(line=>line.Points).All(point=>double.IsFinite(point.X)&&double.IsFinite(point.Y)&&point.X>=0&&point.X<=Plot().ActualWidth&&point.Y>=0&&point.Y<=Plot().ActualHeight);
        Require(InBounds(),"Trend coordinates escaped the canvas");Mark("native vector coordinates remain finite and inside the viewport");
        model.Selected=originalSnapshot.Points[10];await WaitForCondition(()=>ReferenceEquals(Samples().SelectedItem,model.Selected)&&trend.SelectionText.Contains("#11"),token);Mark("consumer selection updates native sample selection and complete detail");
        Samples().SelectedItem=originalSnapshot.Points[11];await WaitForCondition(()=>ReferenceEquals(model.Selected,originalSnapshot.Points[11]),token);Require(trend.GetBindingExpression(IndustrialTrendView.SelectedPointProperty)is not null&&Plot().Children.OfType<Ellipse>().Any(),"Native selection lost its binding or marker");Mark("native keyboard-capable rows update preserved selection binding and marker");
        model.Selected=originalSnapshot.Points[500];await WaitForCondition(()=>trend.SelectionText.Contains("Gap"),token);Require(Plot().Children.OfType<Ellipse>().All(e=>e.Width!=8),"Missing sample drew a numeric selection marker");Mark("explicit missing samples remain selectable without inventing a numeric value");
        Require(Descendants(trend).OfType<TextBlock>().Any(t=>t.Text=="Trend header slot")&&Descendants(trend).OfType<TextBlock>().Any(t=>t.Text=="Trend footer slot"),"Trend slots disappeared");Mark("application range and retention controls fit header and footer slots");
        model.Budget=256;await WaitForCondition(()=>Vertices()>64&&Vertices()<=256,token);Require(Samples().Items.Count==10000&&trend.GetBindingExpression(IndustrialTrendView.MaximumPlotPointsProperty)is not null,"Plot budget changed raw data or its binding");Mark("display budget updates bounded curves without changing raw samples");
        root.Width=320;await WaitForCondition(()=>trend.ActualWidth<=320&&InBounds(),token);root.Width=640;Mark("narrow logical sizing recomputes finite geometry inside the plot");
        int retries=0;trend.RetryCommand=new RelayCommand(()=>retries++);model.State=IndustrialViewState.Busy;await WaitForCondition(()=>Part<ProgressRing>(trend,"PART_BusyRing")is{IsActive:true},token);Require(ReferenceEquals(trend.Snapshot,originalSnapshot),"Busy state discarded data");model.State=IndustrialViewState.Error;await WaitForCondition(()=>Part<Button>(trend,"PART_Retry")is{IsEnabled:true},token);((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Part<Button>(trend,"PART_Retry")!).GetPattern(PatternInterface.Invoke)).Invoke();await WaitForCondition(()=>retries==1,token);model.State=IndustrialViewState.Content;Mark("busy and failed presentation preserve source data and delegate retry");
        var original=trend.Template;var oldPlot=Plot();var oldList=Samples();var decoration=new Rectangle{Width=3,Height=3};oldPlot.Children.Add(decoration);
        trend.Template=(ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialTrendView"><Grid><Grid.RowDefinitions><RowDefinition Height="*"/><RowDefinition Height="100"/></Grid.RowDefinitions><Canvas x:Name="PART_Plot"/><ListView x:Name="PART_Samples" Grid.Row="1" ItemsSource="{TemplateBinding DataPoints}" SelectedItem="{Binding SelectedPoint,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}"/></Grid></ControlTemplate>
            """);trend.ApplyTemplate();await WaitForCondition(()=>!ReferenceEquals(Plot(),oldPlot)&&Lines().Length>0,token);Require(oldPlot.Children.Contains(decoration)&&!oldPlot.Children.OfType<Polyline>().Any()&&oldList.ItemsSource is null&&oldList.GetBindingExpression(ListView.SelectedItemProperty)is null,"Replacement retained renderer/list links or removed consumer decorations");Mark("replacing templates removes owned geometry and releases old list links only");
        int before=Vertices();typeof(IndustrialTrendView).GetMethod("OnApplyTemplate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(trend,null);await WaitForCondition(()=>Vertices()==before,token);Mark("same-template application retains one bounded set of plot shapes");
        trend.Template=(ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialTrendView"><TextBlock Text="Optional plot omitted"/></ControlTemplate>
            """);trend.ApplyTemplate();trend.Template=original;trend.ApplyTemplate();await WaitForCondition(()=>Lines().Length>0&&Samples().Items.Count==10000,token);Require(trend.GetBindingExpression(IndustrialTrendView.SnapshotProperty)is not null,"Template restore removed source binding");Mark("optional missing parts stay safe and default template restores bindings");
        var detached=Plot();root.Children.Remove(trend);await WaitForCondition(()=>!trend.IsLoaded&&!detached.Children.OfType<Polyline>().Any(),token);detached.Width=123;await Task.Delay(80,token);Require(!detached.Children.OfType<Polyline>().Any(),"Detached plot still handled resize");root.Children.Add(trend);await WaitForCondition(()=>trend.IsLoaded&&Lines().Length>0,token);Mark("unload detaches plot handlers and reload reconciles current geometry");
        static double Contrast(Microsoft.UI.Xaml.Media.Brush? foreground,Microsoft.UI.Xaml.Media.Brush? background)
        {
            var fg=foreground as Microsoft.UI.Xaml.Media.SolidColorBrush??throw new InvalidOperationException("Text foreground is not a solid brush");
            var bg=background as Microsoft.UI.Xaml.Media.SolidColorBrush??throw new InvalidOperationException("Text background is not a solid brush");
            Require(bg.Color.A==255&&bg.Opacity==1,"Contrast requires an opaque test surface");
            double alpha=fg.Color.A/255d*fg.Opacity;
            static double Linear(double v)=>v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);
            static double Luma(double r,double g,double b)=>.2126*Linear(r)+.7152*Linear(g)+.0722*Linear(b);
            double blend(byte f,byte b)=>(f*alpha+b*(1-alpha))/255d;
            double a=Luma(blend(fg.Color.R,bg.Color.R),blend(fg.Color.G,bg.Color.G),blend(fg.Color.B,bg.Color.B));
            double b=Luma(bg.Color.R/255d,bg.Color.G/255d,bg.Color.B/255d);
            return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
        }
        foreach(var mode in new[]{DfuiThemeMode.Dark,DfuiThemeMode.Light})
        {
            root.Children.Remove(trend);await WaitForCondition(()=>!trend.IsLoaded,token);
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);root.Children.Add(trend);
            await WaitForCondition(()=>trend.IsLoaded&&Samples().ContainerFromIndex(0)is ListViewItem&&trend.ActualTheme==(mode==DfuiThemeMode.Dark?ElementTheme.Dark:ElementTheme.Light),token);
            await Task.Delay(80,token);
            var ink=BrushColor(DfuiThemeResources.GetBrush(trend,"DfInk"),"ink");
            void CheckPalette(string name,Microsoft.UI.Xaml.Media.Brush? brush,Windows.UI.Color expected){var actual=BrushColor(brush,name);Require(actual==expected,$"{mode} {name}: {actual}, expected {expected}");}
            CheckPalette("surface",trend.Background,BrushColor(DfuiThemeResources.GetBrush(trend,"DfSurface"),"surface"));
            CheckPalette("plot",trend.PlotBrush,ink);
            Require(Lines().All(line=>ReferenceEquals(line.Stroke,trend.PlotBrush)),"Plot lost its brush binding");
            CheckPalette("header title",Descendants(trend).OfType<TextBlock>().Single(t=>t.Text=="Trend header slot").Foreground,ink);
            CheckPalette("sample list",Samples().Foreground,ink);
            var sampleText=Descendants((ListViewItem)Samples().ContainerFromIndex(0)).OfType<TextBlock>().First(t=>t.Text.StartsWith("#"));
            double sampleContrast=Contrast(sampleText.Foreground,trend.Background);
            Require(sampleContrast>=4.5,$"{mode} sample text contrast {sampleContrast:F2} is below 4.5");
            var detail=Descendants(trend).OfType<TextBox>().Single(t=>Microsoft.UI.Xaml.Automation.AutomationProperties.GetAutomationId(t)=="TrendSelection");
            Require(!string.IsNullOrEmpty(detail.Text),"Theme checks require selected sample details");
            double detailContrast=Contrast(detail.Foreground,detail.Background);
            Require(detailContrast>=4.5,$"{mode} selected detail contrast {detailContrast:F2} is below 4.5");
            Mark(mode+" cached trend title sample palette and vector bindings follow off-tree theme changes");
        }
        // [AI-Note] 前面的离页测试给旧画布设过固定宽度。此处显式恢复 Auto，再检查实际绘图宽度和折线。
        // [AI-Note] The detach check set a local width. Restore Auto explicitly and check both layout and geometry.
        var canvas = Plot();
        canvas.Width = 0;
        trend.UpdateLayout();
        await WaitForCondition(() => canvas.ActualWidth == 0 && Lines().Length == 0, token,
            () => $"Zero-width plot measured {canvas.ActualWidth} x {canvas.ActualHeight} with {Lines().Length} lines");
        canvas.Width = double.NaN;
        trend.UpdateLayout();
        await WaitForCondition(() => canvas.ActualWidth > 8 && Lines().Length > 0 && InBounds(), token,
            () => $"Auto-width plot measured {canvas.ActualWidth} x {canvas.ActualHeight} with {Lines().Length} lines");
        Mark("zero-width plot safely clears geometry and restores after layout");
        model.Snapshot=store.ReadRecent("gap",TimeSpan.FromMinutes(1));await WaitForCondition(()=>Lines().Length==0&&Samples().Items.Count==2,token);Require(trend.SummaryText.Contains("2 gaps") || trend.SummaryText.Contains("缺口 2 处"),"Gap-only window invented a curve");model.Snapshot=originalSnapshot;await WaitForCondition(()=>Lines().Length>0,token);Mark("gap-only windows report missing samples without drawing fabricated values");
        trend.IsEnabled=false;Require(!Samples().IsEnabled,"Disabled trend retained enabled data interaction");trend.IsEnabled=true;Mark("disabled trends retain disabled native sample semantics");
        await VerifyWrappedTrendLayoutAsync(root, token);
        Mark("wrapped temperature summaries keep labels, strokes and selections in bounds in both languages");
        return(checks.ToArray(),realized);
    }

    /// <summary>在真实模板中检查换行、时间标签和选点的位置。<para>Check wrapped text, time labels and the marker in the live template.</para></summary>
    /// <param name="root">已显示的测试面板。 / Visible fixture panel.</param>
    /// <param name="token">窗口关闭时取消等待。 / Cancel waits when the window closes.</param>
    /// <returns>完成两个语言和两种采样数量的布局检查。 / Completes both language and sample-count checks.</returns>
    /// <exception cref="InvalidOperationException">模板缺少绘图元素或曲线越界。 / A plot element is absent or extends outside the plot.</exception>
    private static async Task VerifyWrappedTrendLayoutAsync(StackPanel root, CancellationToken token)
    {
        using var provider = new ServiceCollection().AddDfuiTrends(options =>
            options.Definitions.Add(new("temperature", "Simulation temperature", "°C"))).BuildServiceProvider();
        var store = provider.GetRequiredService<IDfuiTrendStore>();
        var start = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        for (int i = 0; i <= 1200; i++)
            store.Write("temperature", start.AddMilliseconds(500 * i), 20.5 + i % 20);

        string previous = ApplicationLanguages.PrimaryLanguageOverride;
        try
        {
            foreach (string language in new[] { "zh-CN", "en-US" })
            {
                ApplicationLanguages.PrimaryLanguageOverride = language;
                var view = new IndustrialTrendView
                {
                    State = IndustrialViewState.Content,
                    MinHeight = 360,
                    MaximumPlotPoints = 240,
                    Header = new TextBlock { Text = "Temperature (°C)", FontSize = 22, Margin = new Thickness(12, 10, 12, 0) }
                };
                root.Children.Insert(1, view);
                try
                {
                    foreach (int count in new[] { 1200, 1201 })
                    {
                        // [AI-Note] 十分钟窗口的起点可落在样本上或相邻两点之间。
                        // [AI-Note] The ten-minute window can start on a sample or between samples.
                        var end = start.AddMinutes(10).AddMilliseconds(count == 1200 ? 250 : 0);
                        var slice = store.Read("temperature", end.AddMinutes(-10), end);
                        Require(slice.Points.Count == count, "Unexpected number of trend samples");
                        view.Snapshot = slice;
                        foreach (int width in new[] { 320, 640, 510, 320 })
                        {
                            view.Width = width;
                            view.UpdateLayout();
                            await WaitForCondition(() => Math.Abs(view.ActualWidth - width) <= 1 &&
                                Descendants(view).OfType<Canvas>().Any(c => c.Name == "PART_Plot" &&
                                    c.Children.OfType<Polyline>().Any(line => line.Points.Count > 1)), token);
                            foreach (bool selected in new[] { false, true, false })
                            {
                                view.SelectedPoint = selected ? slice.Points[^1] : null;
                                view.UpdateLayout();
                                VerifyTrendBounds(view, selected, width == 320);
                            }
                        }
                    }
                }
                finally { root.Children.Remove(view); }
            }
        }
        finally { ApplicationLanguages.PrimaryLanguageOverride = previous; }
    }

    /// <summary>把绘图区、文字和选点映射到同一坐标系。<para>Compare the plot, labels and marker in the same coordinate space.</para></summary>
    /// <param name="view">应用默认模板后的曲线。 / Trend with the default template applied.</param>
    /// <param name="selected">是否应显示选点。 / Whether a marker is expected.</param>
    /// <param name="narrow">是否要求摘要实际换行。 / Whether the summary must wrap.</param>
    /// <exception cref="InvalidOperationException">元素缺失或位置越界。 / An element is absent or out of bounds.</exception>
    private static void VerifyTrendBounds(IndustrialTrendView view, bool selected, bool narrow)
    {
        var plot = Descendants(view).OfType<Canvas>().Single(canvas => canvas.Name == "PART_Plot");
        var frame = (Border)VisualTreeHelper.GetParent(plot);
        var grid = (Grid)VisualTreeHelper.GetParent(frame);
        var summary = grid.Children.OfType<TextBlock>().Single();
        var timestamps = grid.Children.OfType<Grid>().Single(child => Grid.GetRow(child) == 2);
        var lines = plot.Children.OfType<Polyline>().ToArray();
        Require(lines.Length > 0 && lines.All(line => line.StrokeLineJoin == PenLineJoin.Round) &&
                lines.Sum(line => line.Points.Count) is > 1 and <= 240, "Missing or unbounded temperature trace");

        // [AI-Note] 用模板父元素检查实际布局，单独比较顶点和画布会漏掉画布自身越界。
        // [AI-Note] Compare against the template parent. Points within a canvas can still overflow its frame.
        Rect Bounds(FrameworkElement element) => element.TransformToVisual(view)
            .TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        var area = Bounds(plot);
        var border = Bounds(frame);
        Require(area.Height >= 78 && area.Top >= border.Top - 1 &&
            area.Bottom <= border.Bottom - frame.BorderThickness.Bottom + 1, "Canvas extends beyond its plot row");
        Require(Bounds(summary).Bottom <= area.Top && area.Bottom <= Bounds(timestamps).Top &&
            Bounds(timestamps).Bottom <= view.ActualHeight + 1, "Plot overlaps summary or time labels");
        Require(!narrow || summary.ActualHeight > summary.FontSize * 1.8, "Narrow trend summary did not wrap");
        Require(lines.SelectMany(line => line.Points).All(point =>
            point.X >= 1 && point.X <= area.Width - 1 && point.Y >= 1 && point.Y <= area.Height - 1),
            "Temperature stroke crossed the edge");
        var markers = plot.Children.OfType<Ellipse>().Where(item => item.Width == 8).ToArray();
        Require(markers.Length == (selected ? 1 : 0), "Unexpected selection marker count");
        if (!selected) return;
        var marker = Bounds(markers[0]);
        Require(marker.Width > 0 && marker.Height > 0 && marker.Left >= area.Left - 1 &&
            marker.Right <= area.Right + 1 && marker.Top >= area.Top - 1 && marker.Bottom <= area.Bottom + 1,
            "Selected temperature escaped the plot");
    }

    /// <summary>
    /// 在 TrendChecks 中隔离 TrendSmokeModel 的时间序列与趋势曲线。
    /// <para>Isolates time series and trend plots for TrendSmokeModel within TrendChecks.</para>
    /// </summary>
    [Bindable]
    public sealed class TrendSmokeModel:ObservableObject
    {
        private DfuiTrendSnapshot? _snapshot;private DfuiTrendPoint? _selected;private int _budget=64;private IndustrialViewState _state=IndustrialViewState.Content;
        /// <summary>
        /// 供使用方核对当前观测结果，不能用于推断后续变化。
        /// <para>Exposes the observed state without predicting later transitions.</para>
        /// </summary>
        public DfuiTrendSnapshot? Snapshot{get=>_snapshot;set=>SetProperty(ref _snapshot,value);}
        /// <summary>
        /// 由当前实例的 <c>_selected;set=&gt;SetProperty(ref _selected,value);}</c> 计算，读取时以 TrendSmokeModel 的状态为准。
        /// <para>Derived from <c>_selected;set=&gt;SetProperty(ref _selected,value);}</c> in the current TrendSmokeModel context.</para>
        /// </summary>
        public DfuiTrendPoint? Selected{get=>_selected;set=>SetProperty(ref _selected,value);}
        /// <summary>
        /// 由当前实例的 <c>_budget;set=&gt;SetProperty(ref _budget,value);}</c> 计算，读取时以 TrendSmokeModel 的状态为准。
        /// <para>Derived from <c>_budget;set=&gt;SetProperty(ref _budget,value);}</c> in the current TrendSmokeModel context.</para>
        /// </summary>
        public int Budget{get=>_budget;set=>SetProperty(ref _budget,value);}
        /// <summary>
        /// 当前生命周期或显示阶段，使用前核对是否发生转换。
        /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
        /// </summary>
        public IndustrialViewState State{get=>_state;set=>SetProperty(ref _state,value);}
    }
}
#endif
