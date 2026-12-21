// ============================================================================
// 文件名称 / File Name   : PlacementChildWindow.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PlacementChecks.cs 拆分 / Extracted from PlacementChecks.cs
// 功能说明 / Description : 将 SystemSurface 等关联数据传给 PlacementChecks，保持同一份上下文。
//                          Groups SystemSurface in a single PlacementChildWindow context for PlacementChecks.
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
/// 在 PlacementChecks 中隔离 PlacementChildWindow 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for PlacementChildWindow within PlacementChecks.</para>
/// </summary>
public sealed class PlacementChildWindow : Window
{
#if SMOKE_CONTROLS
    /// <summary>
    /// 记录 PlacementChildWindow 场景中的 SystemSurface，用于核对预期和实际行为。
    /// <para>Captures system surface for comparing expected and observed behavior in PlacementChildWindow.</para>
    /// </summary>
    public WinUI.DFUI.Controls.IndustrialPageLayout? SystemSurface { get; }
#endif
    /// <summary>
    /// 建立 PlacementChildWindow 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial PlacementChildWindow state for component calls and data flow.</para>
    /// </summary>
    public PlacementChildWindow()
    {
        Title = "DFUI owned placement child";
        Content = new TextBlock { Text = "Keyed placement fixture", Margin = new Thickness(20) };
#if SMOKE_CONTROLS
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_SYSTEM_ACCEPTANCE") == "true")
        {
            var content = Content; Content = null;
            SystemSurface = App.CreateWindowSystemSurface(content!); Content = SystemSurface;
            App.PrepareSystemAcceptance(this);
        }
#endif
        AppWindow.Resize(new SizeInt32(500, 350));
    }
}
