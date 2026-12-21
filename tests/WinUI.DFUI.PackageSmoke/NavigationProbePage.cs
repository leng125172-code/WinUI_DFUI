// ============================================================================
// 文件名称 / File Name   : NavigationProbePage.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 App.xaml.cs 拆分 / Extracted from App.xaml.cs
// 功能说明 / Description : 为 App 提供 OnNavigatedTo, OnNavigatedFrom 操作，调用范围由 NavigationProbePage 限定。
//                          Provides OnNavigatedTo, OnNavigatedFrom operations for App through NavigationProbePage.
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
/// 在 PackageSmoke App 中隔离 NavigationProbePage 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for NavigationProbePage within PackageSmoke App.</para>
/// </summary>
public sealed class NavigationProbePage : Page, IDfuiNavigationAware
{
    private readonly NavigationProbeLog _log;

    /// <summary>
    /// 为 NavigationProbePage 绑定本次使用的依赖与初始条件（log）。
    /// <para>Initializes NavigationProbePage with the supplied log context.</para>
    /// </summary>
    /// <param name="log">传给 NavigationProbePage 的 NavigationProbeLog 输入。 / NavigationProbeLog input to NavigationProbePage.</param>
    public NavigationProbePage(NavigationProbeLog log)
    {
        _log = log;
        Content = Input;
    }

    /// <summary>
    /// 记录 NavigationProbePage 场景中的 Input，用于核对预期和实际行为。
    /// <para>Captures input for comparing expected and observed behavior in NavigationProbePage.</para>
    /// </summary>
    public TextBox Input { get; } = new();

    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) => _log.Events.Add($"enter:{context.Parameter}");
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context)
    {
        _log.Events.Add($"leave:{context.Parameter}");
        _log.Leaving?.Invoke(context);
    }
}
