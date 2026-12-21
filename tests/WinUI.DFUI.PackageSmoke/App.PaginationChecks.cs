// ============================================================================
// 文件名称 / File Name   : App.PaginationChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 PaginationChecks.cs / Renamed from PaginationChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查列表分页。
//                          Checks list pagination in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对分页与页码边界。
//                          Checks pagination and page limits using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;
/// <summary>
/// 在 PaginationChecks 中隔离 App 的分页与页码边界。
/// <para>Isolates pagination and page limits for App within PaginationChecks.</para>
/// </summary>
public partial class App
{
    private void LaunchPagination(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Width = 640, Spacing = 14 };
        var title = new TextBlock { Text = "Pagination checks running" }; root.Children.Add(title);
        var window = new Window { Title = "DFUI Pagination Package Smoke", Content = new ScrollViewer { Content = root, Padding = new Thickness(20) } };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                var checks = await VerifyPagination(root, token); title.Text = "PAGINATION PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { title.Text = "PAGINATION FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }
    private async Task<string[]> VerifyPagination(StackPanel root, CancellationToken token)
    {
        var checks = new List<string>(); var model = new PaginationModel();
        var pager = new IndustrialPagination(); root.Children.Add(pager);
        pager.SetBinding(IndustrialPagination.PageIndexProperty, new Binding { Source = model, Path = new(nameof(PaginationModel.Index)) });
        pager.SetBinding(IndustrialPagination.PageCountProperty, new Binding { Source = model, Path = new(nameof(PaginationModel.Count)) });
        pager.SetBinding(IndustrialPagination.IsBusyProperty, new Binding { Source = model, Path = new(nameof(PaginationModel.Busy)) });
        await WaitForCondition(() => Part<Button>(pager, "PART_Next") is { IsLoaded: true }, token);
        Button Previous() => Part<Button>(pager, "PART_Previous")!;
        Button Next() => Part<Button>(pager, "PART_Next")!;
        void Invoke(Button button) => ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(button).GetPattern(PatternInterface.Invoke)).Invoke();
        Require(!Previous().IsEnabled && !Next().IsEnabled && pager.StatusText.Length > 0, "Empty pager exposes a request");
        checks.Add("empty pager exposes native disabled buttons and a localized status");
        model.Count = 3; await Task.Delay(80, token);
        Require(!pager.CanNext && !pager.CanPrevious, "Pager without a recipient enabled requests");
        checks.Add("missing request recipient keeps page actions disabled");
        int events = 0, target = -1;
        EventHandler<int> handler = (_, index) => { events++; target = index; };
        pager.PageRequested += handler;
        await WaitForCondition(() => Next().IsEnabled, token); Invoke(Next());
        await WaitForCondition(() => events == 1, token);
        Require(target == 1 && model.Index == 0 && !Previous().IsEnabled && pager.GetBindingExpression(IndustrialPagination.PageIndexProperty) is not null, "Request changed consumer-owned page or binding");
        checks.Add("first-page native activation requests one target without modifying the source binding");
        model.Index = 1; await WaitForCondition(() => Previous().IsEnabled, token); Invoke(Previous());
        await WaitForCondition(() => events == 2, token); Require(target == 0 && model.Index == 1, "Previous target changed");
        checks.Add("middle-page previous request delivers its zero-based target once");
        model.Index = 2; await WaitForCondition(() => !Next().IsEnabled, token);
        Require(Previous().IsEnabled, "Last page previous disabled");
        checks.Add("last page disables forward navigation");
        model.Busy = true; await WaitForCondition(() => !Previous().IsEnabled, token);
        Require(!Next().IsEnabled && pager.GetBindingExpression(IndustrialPagination.IsBusyProperty) is not null, "Busy lost binding");
        model.Busy = false; await WaitForCondition(() => Previous().IsEnabled, token);
        checks.Add("busy state disables both actions and restores availability without losing its binding");
        model.Count = 1; await WaitForCondition(() => !pager.CanPrevious, token);
        Require(model.Index == 2 && !pager.CanNext, "Shrinking page count coerced the source");
        model.Index = -1; await Task.Delay(80, token); Require(!pager.CanPrevious && !pager.CanNext, "Invalid index enabled actions");
        checks.Add("invalid and shrunken ranges disable requests without coercing bound state");
        model.Count = int.MaxValue; model.Index = int.MaxValue - 2;
        await WaitForCondition(() => pager.CanNext, token); Invoke(Next()); await WaitForCondition(() => events == 3, token);
        Require(target == int.MaxValue - 1, "Large page target overflowed");
        checks.Add("large page ranges retain exact integer targets");
        var command = new PaginationCommand(); pager.RequestCommand = command;
        await WaitForCondition(() => !Next().IsEnabled, token);
        Require(command.Subscriptions == 1 && events == 3, "Command precedence or subscription changed");
        command.SetAllowed(true); await WaitForCondition(() => Next().IsEnabled, token); Invoke(Next());
        await WaitForCondition(() => command.Calls == 1, token);
        Require(command.Target == int.MaxValue - 1 && events == 3, "Command also raised fallback event");
        checks.Add("command CanExecute changes update native actions and command delivery takes precedence over events");
        var replacement = new PaginationCommand(); replacement.SetAllowed(true); pager.RequestCommand = replacement;
        Require(command.Subscriptions == 0 && replacement.Subscriptions == 1, "Old command subscription retained");
        checks.Add("command replacement removes the previous CanExecute subscription");
        var oldNext = Next(); var original = pager.Template;
        pager.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialPagination"><StackPanel><Button x:Name="PART_Previous"/><TextBlock Text="{TemplateBinding StatusText}"/><Button x:Name="PART_Next"/></StackPanel></ControlTemplate>
            """);
        pager.ApplyTemplate(); await WaitForCondition(() => Next().IsLoaded && !ReferenceEquals(oldNext, Next()), token);
        typeof(IndustrialPagination).GetMethod("OnApplyTemplate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(pager, null);
        Require(Next().IsEnabled, "Same template reapplication disabled its retained button");
        Require(oldNext.Command is null && !oldNext.IsEnabled, "Detached template button retained its command");
        Invoke(Next()); await WaitForCondition(() => replacement.Calls == 1, token);
        checks.Add("reapplied and replacement templates connect once while detached buttons lose their commands");
        pager.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:c="using:WinUI.DFUI.Controls" TargetType="c:IndustrialPagination"><TextBlock Text="{TemplateBinding StatusText}"/></ControlTemplate>
            """); pager.ApplyTemplate();
        Require(pager.GetBindingExpression(IndustrialPagination.PageIndexProperty) is not null, "Missing-part template removed bindings");
        checks.Add("templates without optional button parts remain safe and retain state bindings");
        pager.Template = original; pager.ApplyTemplate(); model.Count = 3; model.Index = 1;
        await WaitForCondition(() => Next().IsLoaded, token);
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(pager);
        Require(peer.GetAutomationControlType() == AutomationControlType.Group && peer.GetName() == pager.StatusText && Next().IsTabStop, "Pager accessibility changed");
        checks.Add("pagination group exposes its status and retains native keyboard-focusable buttons");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => pager.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            Require(BrushColor(pager.Background, "pager") == BrushColor(DfuiThemeResources.GetBrush(pager, "DfSurface"), "surface"), "Pager palette changed");
            await CaptureSystemPalette(pager, mode+" pagination");
            checks.Add(mode + " pagination palette uses theme resources");
        }
        pager.Width = 320; await Task.Delay(100, token); pager.UpdateLayout();
        Require(Next().ActualWidth > 0 && Previous().ActualWidth > 0 && Next().TransformToVisual(pager).TransformPoint(new()).X + Next().ActualWidth <= 321, "Pagination exceeds narrow layout");
        checks.Add("default pagination layout keeps its native actions within 320 logical pixels");
        root.Children.Remove(pager); await WaitForCondition(() => !pager.IsLoaded && replacement.Subscriptions == 0, token);
        Require(replacement.Subscriptions == 0, "Unloaded pager retained command subscription");
        checks.Add("unloading detaches command availability observation");
        root.Children.Add(pager); await WaitForCondition(() => pager.IsLoaded && replacement.Subscriptions == 1, token);
        checks.Add("reloading observes the current command exactly once");
        return checks.ToArray();
    }
    /// <summary>
    /// 在 PaginationChecks 中隔离 PaginationModel 的分页与页码边界。
    /// <para>Isolates pagination and page limits for PaginationModel within PaginationChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class PaginationModel : ObservableObject
    {
        private int _index, _count; private bool _busy;
        /// <summary>
        /// 由当前实例的 <c>_index; set =&gt; SetProperty(ref _index, value); }</c> 计算，读取时以 PaginationModel 的状态为准。
        /// <para>Derived from <c>_index; set =&gt; SetProperty(ref _index, value); }</c> in the current PaginationModel context.</para>
        /// </summary>
        public int Index { get => _index; set => SetProperty(ref _index, value); }
        /// <summary>
        /// 供 PaginationModel 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in PaginationModel. Read again after concurrent updates.</para>
        /// </summary>
        public int Count { get => _count; set => SetProperty(ref _count, value); }
        /// <summary>
        /// 供 PaginationModel 在处理 Busy 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for busy in PaginationModel. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Busy { get => _busy; set => SetProperty(ref _busy, value); }
    }
    private sealed class PaginationCommand : ICommand
    {
        private EventHandler? _changed; private bool _allowed;
        /// <summary>
        /// 记录 PaginationCommand 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in PaginationCommand.</para>
        /// </summary>
        public int Calls { get; private set; }
        /// <summary>
        /// 记录 PaginationCommand 场景中的 Target，用于核对预期和实际行为。
        /// <para>Captures target for comparing expected and observed behavior in PaginationCommand.</para>
        /// </summary>
        public int Target { get; private set; }
        /// <summary>
        /// 记录 PaginationCommand 场景中的 Subscriptions，用于核对预期和实际行为。
        /// <para>Captures subscriptions for comparing expected and observed behavior in PaginationCommand.</para>
        /// </summary>
        public int Subscriptions { get; private set; }
        /// <summary>
        /// 在 PaginationCommand 的 Can Execute Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies PaginationCommand subscribers of Can Execute Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged { add { _changed += value; Subscriptions++; } remove { _changed -= value; Subscriptions--; } }
        /// <inheritdoc />
        /// <remarks>
        /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
        /// <para>Checks command availability for the current context at the time of the call.</para>
        /// </remarks>
        public bool CanExecute(object? parameter) => _allowed;
        /// <inheritdoc />
        /// <remarks>
        /// 执行当前命令，调用前应核对参数和可执行状态。
        /// <para>Invokes the command with its current context after checking availability and input.</para>
        /// </remarks>
        public void Execute(object? parameter) { Calls++; Target = (int)parameter!; }
        /// <summary>
        /// PaginationCommand 处理 Set Allowed 时使用 Invoke，结果受本次调用上下文约束。
        /// <para>Uses Invoke in the PaginationCommand path for set allowed.</para>
        /// </summary>
        /// <param name="value">传给 SetAllowed 的 bool 输入。 / bool input to SetAllowed.</param>
        public void SetAllowed(bool value) { _allowed = value; _changed?.Invoke(this, EventArgs.Empty); }
    }
}
#endif
