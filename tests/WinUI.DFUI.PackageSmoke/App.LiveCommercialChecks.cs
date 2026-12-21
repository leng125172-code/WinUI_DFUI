// ============================================================================
// 文件名称 / File Name   : App.LiveCommercialChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 LiveCommercialChecks.cs / Renamed from LiveCommercialChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查多窗口交互场景。
//                          Checks multi-window interaction in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 LiveCommercial 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for LiveCommercial.</para>
/// </summary>
public partial class App
{
    private sealed class LiveCommercialScene(App app, Window main)
    {
        private readonly Frame _frame = new();
        private readonly StackPanel _body = new() { Spacing = 8 };
        private readonly ShortcutProbeState _state = new();
        private readonly Guid _rootIdentity = Guid.NewGuid();
        private readonly Dictionary<Guid, object> _bindings = [];
        private Window? _secondary;
        private IndustrialPageLayout? _surface;
        private IDfuiNavigationService? _navigation;
        private ShortcutProbePage? _cached, _born;
        private object? _cachedGaugeBinding;

        /// <summary>
        /// 在 LiveCommercialScene 中执行 Start，等待 WaitForCondition 返回后再继续后续处理。
        /// <para>Coordinates start in LiveCommercialScene, awaiting WaitForCondition before continuing.</para>
        /// </summary>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start(CancellationToken token)
        {
            _body.Children.Add(new TextBlock { Text = "Retained window and real route cache" }); _body.Children.Add(_frame);
            _surface = CreateWindowSystemSurface(new ScrollViewer { Content = _body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            _secondary = new Window { Title = "DFUI Live Route Window", Content = _surface };
            _secondary.Closed += (_, _) => _secondary = null;
            var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(main.AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
            _secondary.AppWindow.MoveAndResize(new(area.X + 64, area.Y + 64, 700, 600));
            app._lifecycle.WindowManager.OpenSecondary(_secondary);
            await WaitForCondition(() => _surface.IsLoaded, token);
            _navigation = app._lifecycle.GetRequiredService<IDfuiNavigationServiceFactory>().Create(_frame);
            await _navigation.NavigateAsync("ShortcutA", _state);
            _cached = (ShortcutProbePage)_navigation.CurrentView!;
            await WaitForCondition(() => _cached.IsLoaded && _cached.LiveGauge?.IsLoaded == true, token);
            _cachedGaugeBinding = _cached.LiveGauge!.GetBindingExpression(IndustrialRadialGauge.ValueProperty);
            _bindings[_cached.LiveIdentity] = _cached.LiveEditor!.GetBindingExpression(TextBox.TextProperty)!;
        }

        /// <summary>
        /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
        /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Detach()
        {
            Require(_navigation?.CurrentView == _cached, "Live cached route was replaced before detach");
            _body.Children.Remove(_frame);
            await WaitForCondition(() => !_cached!.IsLoaded, CancellationToken.None);
        }

        /// <summary>
        /// 在 LiveCommercialScene 中执行 Observe，等待 WaitForCondition 返回后再继续后续处理。
        /// <para>Coordinates observe in LiveCommercialScene, awaiting WaitForCondition before continuing.</para>
        /// </summary>
        /// <param name="phase">传给 Observe 的 string 输入。 / string input to Observe.</param>
        /// <returns>异步完成后提供 Observe 的处理结果。 / Await for the result of observe.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Observe 所要求的操作。 / The current state prevents completion of observe.</exception>
        public async Task<object> Observe(string phase)
        {
            var cached = _cached ?? throw new InvalidOperationException("Live scene was not started.");
            if (!_body.Children.Contains(_frame)) _body.Children.Add(_frame);
            await WaitForCondition(() => cached!.IsLoaded, CancellationToken.None);
            var views = new List<object>();
            if (phase != "baseline")
            {
                Require(await _navigation!.NavigateAsync("ShortcutB", _state), "Live new route did not navigate");
                var page = (ShortcutProbePage)_navigation.CurrentView!;
                await WaitForCondition(() => page.IsLoaded && page.LiveGauge?.IsLoaded == true, CancellationToken.None);
                if (_born is null)
                {
                    _born = page;
                    _bindings[page.LiveIdentity] = page.LiveEditor!.GetBindingExpression(TextBox.TextProperty)!;
                }
                Require(ReferenceEquals(page, _born) && page.LiveIdentity != cached!.LiveIdentity, "Live born route identity changed");
                views.Add(await ReadPage(page, "born"));
                Require(_navigation.GoBack(), "Live route history did not return");
                await WaitForCondition(() => cached!.IsLoaded, CancellationToken.None);
            }
            Require(ReferenceEquals(_navigation!.CurrentView, cached) && ReferenceEquals(_cachedGaugeBinding, cached!.LiveGauge!.GetBindingExpression(IndustrialRadialGauge.ValueProperty)), "Live route cache or gauge binding was recreated");
            views.Add(await ReadPage(cached!, "cached"));
            Require(cached.LiveEditor!.Text == "Retained route draft" && _state.Error == "", "Live route state changed");
            return new { RootIdentity = _rootIdentity, Main = ReadWindow(main, (FrameworkElement)main.Content), Secondary = ReadWindow(_secondary!, _surface!),
                CachedIdentity = cached.LiveIdentity, BornIdentity = _born?.LiveIdentity, Route = _navigation.Current!.Key,
                State = _state.Snapshot(), Views = views.ToArray() };
        }

        private async Task<object> ReadPage(ShortcutProbePage page, string kind)
        {
            // Observe the current template after OS delivery; never call SetTheme or replace brushes here.
            await Task.Delay(500);
            var gauge = page.LiveGauge!;
            Require(ReferenceEquals(_bindings[page.LiveIdentity], page.LiveEditor!.GetBindingExpression(TextBox.TextProperty)) && page.LiveEditor.Text == "Retained route draft", "Live editor binding/value changed");
            Require(gauge.Value == 65 && gauge.Status == IndustrialStatus.Attention && gauge.GetBindingExpression(IndustrialRadialGauge.ValueProperty) is not null, "Live gauge reading or semantics changed");
            var background = BrushColor(gauge.Background, "live gauge background"); var ink = BrushColor(gauge.Foreground, "live gauge ink");
            bool high = new AccessibilitySettings().HighContrast;
            Require(background == BrushColor(DfuiThemeResources.GetBrush(gauge, "DfSurface"), "live surface") && ink == BrushColor(DfuiThemeResources.GetBrush(gauge, "DfInk"), "live ink"), "Live gauge resources stale");
            var ui = new UISettings();
            Require(!high || background == ui.UIElementColor(UIElementType.Window) && ink == ui.UIElementColor(UIElementType.WindowText), "Live gauge did not follow actual HC roles");
            var texts = Descendants(gauge).OfType<TextBlock>().Where(t => t.IsLoaded && t.ActualWidth > 0 && !string.IsNullOrWhiteSpace(t.Text)).Select(t =>
            {
                var bounds = new Windows.Foundation.Rect(0, 0, t.ActualWidth, t.ActualHeight);
                var inGauge = t.TransformToVisual(gauge).TransformBounds(bounds);
                var inRoot = t.TransformToVisual(_surface).TransformBounds(bounds);
                bool visible = inGauge.X >= -1 && inGauge.Y >= -1 && inGauge.Right <= gauge.ActualWidth + 1 && inGauge.Bottom <= gauge.ActualHeight + 1
                    && inRoot.X >= -1 && inRoot.Y >= -1 && inRoot.Right <= _surface!.ActualWidth + 1 && inRoot.Bottom <= _surface.ActualHeight + 1;
                return new { t.Text, Contrast = RenderedSystemContrast(t), Width = t.ActualWidth, Height = t.ActualHeight, Visible = visible, InGauge = inGauge, InRoot = inRoot };
            }).ToArray();
            Require(texts.Length > 0 && (!high || texts.All(t => t.Contrast >= 4.5)), "Live gauge text unreadable");
            Require(texts.All(t => t.Visible) && new[] { gauge.Label, gauge.ValueText, gauge.Unit, gauge.StatusText, gauge.RangeText, gauge.LegendText }.All(text => texts.Any(t => t.Text == text)), "Live gauge text clipped or missing");
            return new { Kind = kind, page.LiveIdentity, page.LiveCreatedHighContrast, page.LiveCreatedScale, Scale = gauge.XamlRoot.RasterizationScale,
                SystemHighContrast = high, Mode = gauge.Mode.ToString(), gauge.Value, Status = gauge.Status.ToString(), EditorText = page.LiveEditor.Text,
                Background = background.ToString(), Ink = ink.ToString(), Texts = texts, Bound = true };
        }

        private static object ReadWindow(Window window, FrameworkElement root) => new { ProcessId = Environment.ProcessId,
            Hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window).ToInt64(), WindowId = window.AppWindow.Id.Value,
            Scale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast, ActualTheme = root.ActualTheme.ToString(),
            Width = root.ActualWidth, Height = root.ActualHeight };

        /// <summary>
        /// LiveCommercialScene 处理 Close 时使用 Dispose，结果受本次调用上下文约束。
        /// <para>Uses Dispose in the LiveCommercialScene path for close.</para>
        /// </summary>
        public void Close()
        {
            _navigation?.Dispose(); _secondary?.Close();
        }
    }
}
#endif
