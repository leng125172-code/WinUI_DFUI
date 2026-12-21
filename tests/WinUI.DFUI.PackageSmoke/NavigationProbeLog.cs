// ============================================================================
// 文件名称 / File Name   : NavigationProbeLog.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 App.xaml.cs 拆分 / Extracted from App.xaml.cs
// 功能说明 / Description : 将 Events, Leaving 等关联数据传给 App，保持同一份上下文。
//                          Groups Events, Leaving in a single NavigationProbeLog context for App.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;
using Rectangle = Microsoft.UI.Xaml.Shapes.Rectangle;
using Windows.UI;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
#if SMOKE_DIAGNOSTICS
using WinUI.DFUI.Diagnostics;
#endif
using Windows.Foundation;
using Windows.Storage.Streams;
#if SMOKE_CONTROLS
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Controls;
#endif

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 PackageSmoke App 中隔离 NavigationProbeLog 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for NavigationProbeLog within PackageSmoke App.</para>
/// </summary>
public sealed class NavigationProbeLog
{
    /// <summary>
    /// 记录 NavigationProbeLog 场景中的 Events，用于核对预期和实际行为。
    /// <para>Captures events for comparing expected and observed behavior in NavigationProbeLog.</para>
    /// </summary>
    public List<string> Events { get; } = [];
    /// <summary>
    /// 记录 NavigationProbeLog 场景中的 Leaving，用于核对预期和实际行为。
    /// <para>Captures leaving for comparing expected and observed behavior in NavigationProbeLog.</para>
    /// </summary>
    public Action<DfuiNavigationContext>? Leaving { get; set; }
}
