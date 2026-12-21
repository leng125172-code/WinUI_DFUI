// ============================================================================
// 文件名称 / File Name   : ShutdownWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 App.xaml.cs 拆分 / Extracted from App.xaml.cs
// 功能说明 / Description : 为 App 提供 Attach, Detach, Dispose 操作，调用范围由 ShutdownWindowContribution 限定。
//                          Provides Attach, Detach, Dispose operations for App through ShutdownWindowContribution.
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

internal sealed class ShutdownWindowContribution : IDfuiWindowContribution, IDisposable
{
    private bool _disposed;
    /// <summary>
    /// 记录 ShutdownWindowContribution 场景中的 Events，用于核对预期和实际行为。
    /// <para>Captures events for comparing expected and observed behavior in ShutdownWindowContribution.</para>
    /// </summary>
    public List<string> Events { get; } = [];
    /// <summary>
    /// 供 ShutdownWindowContribution 在处理 Detach On Ui 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for detach on ui in ShutdownWindowContribution. Re-evaluate after a state change.</para>
    /// </summary>
    public bool DetachOnUi { get; private set; } = true;

    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Attach(Window window, FrameworkElement root) => Events.Add($"attach:{root.Tag}");

    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Detach(Window window, FrameworkElement root)
    {
        DetachOnUi &= window.DispatcherQueue.HasThreadAccess;
        Events.Add($"detach:{root.Tag}");
        ObjectDisposedException.ThrowIf(_disposed, this);
        root.IsHitTestVisible = false;
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        _disposed = true;
        Events.Add("dispose");
    }
}
