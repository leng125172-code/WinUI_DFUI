// ============================================================================
// 文件名称 / File Name   : StationDisplay.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 MainWindow.xaml.cs 拆分 / Extracted from MainWindow.xaml.cs
// 功能说明 / Description : 为 MainWindow 提供 From, new 操作，调用范围由 StationDisplay 限定。
//                          Provides From, new operations for MainWindow through StationDisplay.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Demo MainWindow。
//                          Map view data and interaction results to Demo MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using Windows.Graphics;
using Windows.Storage.Streams;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 Demo MainWindow 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for Demo MainWindow in Demo.</para>
/// </summary>
/// <param name="Code">本次调用的 Code 输入，按 string 约定处理。 / string input for code in this operation.</param>
/// <param name="Heading">本次调用的 Heading 输入，按 string 约定处理。 / string input for heading in this operation.</param>
/// <param name="Detail">本次调用的 Detail 输入，按 string 约定处理。 / string input for detail in this operation.</param>
/// <param name="Status">本次调用的 Status 输入，按 IndustrialStatus 约定处理。 / IndustrialStatus input for status in this operation.</param>
/// <param name="Label">本次调用的 Label 输入，按 string 约定处理。 / string input for label in this operation.</param>
public sealed record StationDisplay(string Code, string Heading, string Detail, IndustrialStatus Status, string Label)
{
    /// <summary>
    /// StationDisplay 处理 From 时使用 var，结果受本次调用上下文约束。
    /// <para>Uses var in the StationDisplay path for from.</para>
    /// </summary>
    /// <param name="station">传给 From 的 Station 输入。 / Station input to From.</param>
    /// <returns>供调用方继续处理的 StationDisplay 结果。 / StationDisplay result for the caller of from.</returns>
    public static StationDisplay From(Station station)
    {
        var (status, label) = station.State switch
        {
            StationState.Running => (IndustrialStatus.Ready, DemoText.Get("StationRunning")),
            StationState.Attention => (IndustrialStatus.Attention, DemoText.Get("StationAttention")),
            StationState.Fault => (IndustrialStatus.Fault, DemoText.Get("StationFault")),
            StationState.Idle => (IndustrialStatus.Neutral, DemoText.Get("StationIdle")),
            _ => (IndustrialStatus.Neutral, DemoText.Get("StationOffline"))
        };
        return new(station.Code, $"{station.Code}  {station.Name}", station.Detail, status, label);
    }
}
