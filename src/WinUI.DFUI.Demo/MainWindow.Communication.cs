// ============================================================================
// 文件名称 / File Name   : MainWindow.Communication.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 MainWindow.Communication 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for MainWindow.Communication in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 MainWindow.Communication。
//                          Map view data and interaction results to MainWindow.Communication.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Demo.Pages;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 MainWindow.Communication 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for MainWindow.Communication in Demo.</para>
/// </summary>
public sealed partial class MainWindow
{
    private void InitializeCommunicationNavigation()
    {
        var item = new IndustrialNavigationRailItem
        {
            RouteKey = WorkbenchRoutes.Communication,
            Content = DemoText.Get("CommunicationNav"),
            LabelAutomationId = "CommunicationNavLabel",
            IconData = CreateCommunicationIcon()
        };
        if (Root.Resources["WorkbenchRailItem"] is Style style)
            item.Style = style;
        AutomationProperties.SetName(item, DemoText.Get("CommunicationNav"));
        AutomationProperties.SetAutomationId(item, "CommunicationNav");
        NavRail.MenuItems.Insert(2, item);
    }

    private static Geometry CreateCommunicationIcon()
    {
        var geometry = new GeometryGroup();
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(2, 4, 20, 16) });
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(8, 1, 8, 3) });
        geometry.Children.Add(new RectangleGeometry { Rect = new Rect(8, 20, 8, 3) });
        return geometry;
    }
}
