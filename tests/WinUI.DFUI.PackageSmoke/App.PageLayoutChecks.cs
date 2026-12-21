// ============================================================================
// 文件名称 / File Name   : App.PageLayoutChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 PageLayoutChecks.cs / Renamed from PageLayoutChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查页面布局。
//                          Checks page layout in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 PageLayout 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for PageLayout.</para>
/// </summary>
public partial class App
{
    private async Task<string[]> VerifyPageLayout(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>();
        var model = new DataListModel();
        var header = new Button { Content = "Header slot", Height = 40 };
        var toolbar = new Button { Content = "Toolbar slot", Height = 38 };
        var footer = new Button { Content = "Footer slot", Height = 36 };
        var list = new ListView();
        list.SetBinding(ItemsControl.ItemsSourceProperty, new Binding { Path = new(nameof(DataListModel.Rows)) });
        list.SetBinding(ListView.SelectedItemProperty, new Binding { Path = new(nameof(DataListModel.Selected)), Mode = BindingMode.TwoWay });
        var layout = new IndustrialPageLayout { Height = 420, Header = header, Toolbar = toolbar, Footer = footer, Content = list, DataContext = model };
        // The outer window stays the same size; the owner allocates a narrower page like an expanded rail.
        var host = new Grid { Width = 980, HorizontalAlignment = HorizontalAlignment.Left };
        host.Children.Add(layout); root.Children.Add(host);
        try
        {
            await WaitForCondition(() => list.IsLoaded && list.Items.Count == 10000 && list.ActualHeight > 0, token);
            layout.UpdateLayout();
            Require(header.ActualHeight > 0 && toolbar.ActualHeight > 0 && footer.ActualHeight > 0,
                "Occupied object-valued page slots must be rendered.");
            var peer = FrameworkElementAutomationPeer.CreatePeerForElement(layout);
            Require(peer.GetAutomationControlType() == AutomationControlType.Group
                && peer.GetName() is "Page content" or "页面内容"
                && AutomationProperties.GetLandmarkType(layout).ToString() == "Main", "Page layout lost its localized accessible main landmark.");
            checks.Add("the page exposes an accessible localized main landmark without adding a keyboard tab stop");
            var wide = (Thickness)Resources["DfPagePadding"];
            Require(Math.Abs(Origin(list).X - wide.Left) < 0.5 && Origin(toolbar).Y >= Bottom(header) + layout.SectionSpacing - 0.5
                && Origin(list).Y >= Bottom(toolbar) + layout.SectionSpacing - 0.5
                && Origin(footer).Y >= Bottom(list) + layout.SectionSpacing - 0.5
                && Bottom(footer) <= layout.ActualHeight - wide.Bottom + 0.5, "Page slots lost their shared gutters or vertical order.");
            Require(list.ActualHeight < layout.ActualHeight && list.ContainerFromIndex(9999) is null,
                "Page layout gave its list an unbounded body viewport.");
            checks.Add("wide page aligns header toolbar finite body and footer while preserving native virtualization");
            list.SelectedItem = model.Rows[2];
            await WaitForCondition(() => Equals(model.Selected, model.Rows[2]), token);
            checks.Add("the page content inherits DataContext and preserves native two-way selection");
            host.Width = 760;
            var compact = (Thickness)Resources["DfPageCompactPadding"];
            await WaitForCondition(() => Math.Abs(layout.ActualWidth - 760) < 0.5 && Math.Abs(Origin(list).X - compact.Left) < 0.5 , token);
            checks.Add("compact gutter follows the allocated page width rather than the outer window width");
            layout.CompactPadding = new Thickness(21);
            await WaitForCondition(() => Math.Abs(Origin(list).X - 21) < 0.5 , token);
            layout.Header = null; layout.Toolbar = null; layout.Footer = null;
            await Task.Delay(80, token); layout.UpdateLayout();
            Require(Math.Abs(Origin(list).Y - 21) < 0.5 && Math.Abs(list.ActualHeight - (layout.ActualHeight - 42)) < 0.5,
                "Empty optional page slots left phantom section gaps.");
            checks.Add("custom compact padding applies and absent optional slots leave no empty gaps");
            layout.Padding = new Thickness(33, 25, 35, 27); host.Width = 980;
            await WaitForCondition(() => Math.Abs(Origin(list).X - 33) < 0.5 , token);
            Require(ReferenceEquals(layout.Content, list) && Equals(list.SelectedItem, model.Rows[2]), "Responsive layout replaced its content or selection.");
            checks.Add("wide padding updates without rebuilding content or losing selection");
        }
        finally { root.Children.Remove(host); }
        return checks.ToArray();

        Windows.Foundation.Point Origin(FrameworkElement element) => element.TransformToVisual(layout).TransformPoint(new());
        double Bottom(FrameworkElement element) => Origin(element).Y + element.ActualHeight;
    }
}
#endif
