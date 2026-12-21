// ============================================================================
// 文件名称 / File Name   : PlacementProbeWindow.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PlacementChecks.cs 拆分 / Extracted from PlacementChecks.cs
// 功能说明 / Description : 将 SystemSurface, Status, FirstActivationBounds 等关联数据传给 PlacementChecks，保持同一份上下文。
//                          Groups SystemSurface, Status, FirstActivationBounds in a single PlacementProbeWindow context for PlacementChecks.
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
using System.Text.Json;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using Windows.Graphics;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 PlacementChecks 中隔离 PlacementProbeWindow 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for PlacementProbeWindow within PlacementChecks.</para>
/// </summary>
public sealed class PlacementProbeWindow : Window
{
#if SMOKE_CONTROLS
    /// <summary>
    /// 记录 PlacementProbeWindow 场景中的 SystemSurface，用于核对预期和实际行为。
    /// <para>Captures system surface for comparing expected and observed behavior in PlacementProbeWindow.</para>
    /// </summary>
    public WinUI.DFUI.Controls.IndustrialPageLayout? SystemSurface { get; }
#endif
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public TextBlock Status { get; } = new() { Text = "Placement checks running", Margin = new Thickness(20) };
    /// <summary>
    /// 记录 PlacementProbeWindow 场景中的 FirstActivationBounds，用于核对预期和实际行为。
    /// <para>Captures first activation bounds for comparing expected and observed behavior in PlacementProbeWindow.</para>
    /// </summary>
    public DfuiWindowBounds? FirstActivationBounds { get; private set; }
    /// <summary>
    /// 建立 PlacementProbeWindow 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial PlacementProbeWindow state for component calls and data flow.</para>
    /// </summary>
    public PlacementProbeWindow()
    {
        Title = "DFUI Placement Package Smoke";
        Content = Status;
        AutomationProperties.SetAutomationId(Status, "DfuiPlacementStatus");
#if SMOKE_CONTROLS
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_SYSTEM_ACCEPTANCE") == "true")
        {
            Content = null; SystemSurface = App.CreateWindowSystemSurface(Status); Content = SystemSurface;
            App.PrepareSystemAcceptance(this);
        }
#endif
        Activated += (_, _) => FirstActivationBounds ??= new(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
    }
}
