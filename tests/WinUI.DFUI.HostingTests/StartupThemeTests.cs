// ============================================================================
// 文件名称 / File Name   : StartupThemeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 StartupTheme 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for StartupTheme.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对启动过程。
//                          Checks startup sequencing using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Windows.UI;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 StartupTheme 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for StartupTheme.</para>
/// </summary>
[TestClass]
public sealed class StartupThemeTests
{
    /// <summary>
    /// 验证 StartupThemeTests 的场景 CustomCommittedSnapshotIsAppliedBeforeResourceLoadingAndOnlyReadOnce，核对触发条件和可观察结果。
    /// <para>Checks that custom Committed Snapshot Is Applied Before Resource Loading And Only Read Once.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CustomCommittedSnapshotIsAppliedBeforeResourceLoadingAndOnlyReadOnce()
    {
        var order = new List<string>();
        var store = new StartupStore(order);
        var theme = new ThemeProbe(order);
        await using var lifecycle = Create(store, theme);
        Assert.AreEqual(DfuiThemeMode.Light, store.Snapshot.ThemeMode);
        lifecycle.InitializeResources().InitializeResources();
        CollectionAssert.AreEqual(new[] { "read", "theme", "accent", "resources" }, order);
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.ProtocolCyan, theme.AccentColor);
        Assert.AreEqual(1, store.Reads);
        Assert.IsFalse(lifecycle.IsHostStarted);
        Assert.IsNull(lifecycle.MainWindow);
    }

    /// <summary>
    /// 在 StartupTheme 场景下核对 <c>theme.AccentColor</c>，期望结果为 <c>DfuiAccentPresets.ProtocolCyan</c>。
    /// <para>Checks that Existing Custom Store Uses Default Interface Snapshot by comparing <c>theme.AccentColor</c> with <c>DfuiAccentPresets.ProtocolCyan</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExistingCustomStoreUsesDefaultInterfaceSnapshot()
    {
        var store = new LegacyStore(new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "#FF00D9F5" });
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme, loadResources: false);
        lifecycle.InitializeResources();
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.ProtocolCyan, theme.AccentColor);
    }

    /// <summary>
    /// 在 StartupTheme 场景下核对 <c>theme.AccentColor</c>，期望结果为 <c>DfuiAccentPresets.SignalYellow</c>。
    /// <para>Checks that Disabled Automatic Preferences Do Not Read Or Apply Startup Settings by comparing <c>theme.AccentColor</c> with <c>DfuiAccentPresets.SignalYellow</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisabledAutomaticPreferencesDoNotReadOrApplyStartupSettings()
    {
        var store = new StartupStore([]);
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme, persist: false);
        lifecycle.InitializeResources();
        Assert.AreEqual(0, store.Reads);
        Assert.AreEqual(DfuiThemeMode.Light, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    /// <summary>
    /// 在 StartupTheme 场景下核对 <c>theme.AccentColor</c>，期望结果为 <c>DfuiAccentPresets.SignalYellow</c>。
    /// <para>Checks that Expected Startup Read Failure Retains Defaults And Still Initializes Resources by comparing <c>theme.AccentColor</c> with <c>DfuiAccentPresets.SignalYellow</c>.</para>
    /// </summary>
    /// <param name="kind">用于初始化 Failure 的 int 值。 / int value used to initialize Failure.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task ExpectedStartupReadFailureRetainsDefaultsAndStillInitializesResources(int kind)
    {
        var order = new List<string>();
        var store = new StartupStore(order) { Failure = kind switch
        {
            0 => new IOException("startup read fixture"),
            1 => new UnauthorizedAccessException("startup access fixture"),
            _ => new InvalidDataException("startup data fixture")
        } };
        var theme = new ThemeProbe(order);
        await using var lifecycle = Create(store, theme);
        lifecycle.InitializeResources();
        CollectionAssert.AreEqual(new[] { "read", "resources" }, order);
        Assert.AreEqual(DfuiThemeMode.Light, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    /// <summary>
    /// 在 StartupTheme 场景下核对 <c>theme.AccentColor</c>，期望结果为 <c>DfuiAccentPresets.SignalYellow</c>。
    /// <para>Checks that Invalid Saved Accent Does Not Prevent Saved Mode Restoration by comparing <c>theme.AccentColor</c> with <c>DfuiAccentPresets.SignalYellow</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidSavedAccentDoesNotPreventSavedModeRestoration()
    {
        var store = new StartupStore([]) { Saved = new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "invalid" } };
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme);
        lifecycle.InitializeResources();
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    private static DfuiHostLifecycle Create(IDfuiConfigStore store, ThemeProbe theme, bool persist = true, bool loadResources = true)
    {
        var builder = DfuiHost.CreateApplicationBuilder(configure: options => options.AutoLoadThemeResources = loadResources);
        builder.Logging.ClearProviders();
        builder.Services.ConfigureDfuiStorage(options => options.AutoPersistPreferences = persist);
        builder.Services.Replace(ServiceDescriptor.Singleton(store));
        builder.Services.Replace(ServiceDescriptor.Singleton<IDfuiThemeService>(theme));
        return new(builder.Build());
    }

    // This implementation predates ReadStartupSnapshot and deliberately relies on its default.
    private class LegacyStore(DfuiAppSettings settings) : IDfuiConfigStore
    {
        /// <summary>
        /// 记录 LegacyStore 场景中的 Settings，用于核对预期和实际行为。
        /// <para>Captures settings for comparing expected and observed behavior in LegacyStore.</para>
        /// </summary>
        protected DfuiAppSettings Settings = settings;
        /// <summary>
        /// 记录 LegacyStore 场景中的 FilePath，用于核对预期和实际行为。
        /// <para>Captures file path for comparing expected and observed behavior in LegacyStore.</para>
        /// </summary>
        public string FilePath => "unused-custom-config";
        /// <summary>
        /// 由当前实例的 <c>Settings</c> 计算，读取时以 LegacyStore 的状态为准。
        /// <para>Derived from <c>Settings</c> in the current LegacyStore context.</para>
        /// </summary>
        public DfuiAppSettings Current => Settings;
        /// <summary>
        /// 在 LegacyStore 的 Settings Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies LegacyStore subscribers of Settings Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        /// <summary>
        /// 在 LegacyStore 中核对 Load 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the load scenario in LegacyStore within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
        public Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Current);
        /// <summary>
        /// 在 LegacyStore 中核对 Save 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the save scenario in LegacyStore within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        /// <summary>
        /// 在 LegacyStore 中核对 Update 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the update scenario in LegacyStore within the supplied test conditions.</para>
        /// </summary>
        /// <param name="mutate">本次调用使用的 mutate 委托，由调用方提供。 / Caller-provided delegate for mutate.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 UpdateAsync 所要求的操作。 / The current state prevents completion of update async.</exception>
        public Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        /// <summary>
        /// 在 LegacyStore 中核对 Get Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the get section scenario in LegacyStore within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 GetSection 所用的 T 类型。 / Type used for the T contract in GetSection.</typeparam>
        /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="defaultValue">找不到有效配置项时由调用方指定的回退值。 / Caller-provided fallback when no usable setting is found.</param>
        /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get section.</returns>
        public T GetSection<T>(string key, T defaultValue) => defaultValue;
        /// <summary>
        /// 在 LegacyStore 中核对 Set Section 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the set section scenario in LegacyStore within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="T">约束 SetSectionAsync 所用的 T 类型。 / Type used for the T contract in SetSectionAsync.</typeparam>
        /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
        /// <param name="value">本次调用的 value 输入，按 T 约定处理。 / T input for value in this operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 SetSectionAsync 所要求的操作。 / The current state prevents completion of set section async.</exception>
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class StartupStore(List<string> order) : LegacyStore(new() { ThemeMode = DfuiThemeMode.Light }), IDfuiConfigStore
    {
        /// <summary>
        /// 供使用方核对当前观测结果，不能用于推断后续变化。
        /// <para>Exposes the observed state without predicting later transitions.</para>
        /// </summary>
        public DfuiAppSettingsSnapshot Snapshot => Settings.ToSnapshot();
        /// <summary>
        /// 记录 StartupStore 场景中的 Reads，用于核对预期和实际行为。
        /// <para>Captures reads for comparing expected and observed behavior in StartupStore.</para>
        /// </summary>
        public int Reads { get; private set; }
        /// <summary>
        /// 记录 StartupStore 场景中的 Failure，用于核对预期和实际行为。
        /// <para>Captures failure for comparing expected and observed behavior in StartupStore.</para>
        /// </summary>
        public Exception? Failure { get; init; }
        /// <summary>
        /// 记录 StartupStore 场景中的 Saved，用于核对预期和实际行为。
        /// <para>Captures saved for comparing expected and observed behavior in StartupStore.</para>
        /// </summary>
        public DfuiAppSettings Saved { get; init; } = new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "#FF00D9F5" };
        /// <summary>
        /// 在 StartupStore 中核对 Read Startup Snapshot 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read startup snapshot scenario in StartupStore within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 DfuiAppSettingsSnapshot 结果。 / DfuiAppSettingsSnapshot result for the caller of read startup snapshot.</returns>
        public DfuiAppSettingsSnapshot ReadStartupSnapshot()
        {
            Reads++; order.Add("read");
            if (Failure is { } error) throw error;
            Settings = Saved;
            return Snapshot;
        }
    }

    private sealed class ThemeProbe(List<string> order) : IDfuiThemeService
    {
        /// <summary>
        /// 记录 ThemeProbe 场景中的 CurrentMode，用于核对预期和实际行为。
        /// <para>Captures current mode for comparing expected and observed behavior in ThemeProbe.</para>
        /// </summary>
        public DfuiThemeMode CurrentMode { get; private set; } = DfuiThemeMode.Light;
        /// <summary>
        /// 由当前实例的 <c>CurrentMode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light</c> 计算，读取时以 ThemeProbe 的状态为准。
        /// <para>Derived from <c>CurrentMode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light</c> in the current ThemeProbe context.</para>
        /// </summary>
        public ElementTheme ActualTheme => CurrentMode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light;
        /// <summary>
        /// 记录 ThemeProbe 场景中的 AccentColor，用于核对预期和实际行为。
        /// <para>Captures accent color for comparing expected and observed behavior in ThemeProbe.</para>
        /// </summary>
        public Color AccentColor { get; private set; } = DfuiAccentPresets.SignalYellow;
        /// <summary>
        /// 在 ThemeProbe 的 Theme Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies ThemeProbe subscribers of Theme Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<ElementTheme>? ThemeChanged { add { } remove { } }
        /// <summary>
        /// 在 ThemeProbe 的 Accent Color Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies ThemeProbe subscribers of Accent Color Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<Color>? AccentColorChanged { add { } remove { } }
        /// <summary>
        /// 在 ThemeProbe 中核对 Set Theme 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the set theme scenario in ThemeProbe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="mode">用于初始化 CurrentMode 的 DfuiThemeMode 值。 / DfuiThemeMode value used to initialize CurrentMode.</param>
        public void SetTheme(DfuiThemeMode mode) { CurrentMode = mode; order.Add("theme"); }
        /// <summary>
        /// 在 ThemeProbe 中核对 Set Accent Color 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the set accent color scenario in ThemeProbe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="color">用于初始化 AccentColor 的 Color 值。 / Color value used to initialize AccentColor.</param>
        public void SetAccentColor(Color color) { AccentColor = color; order.Add("accent"); }
        /// <summary>
        /// 在 ThemeProbe 中核对 Ensure Resources Loaded 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the ensure resources loaded scenario in ThemeProbe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="application">传给 EnsureResourcesLoaded 的 Application? 输入。省略时为 <c>null</c>。 / Application? input to EnsureResourcesLoaded. Defaults to <c>null</c>.</param>
        public void EnsureResourcesLoaded(Application? application = null) => order.Add("resources");
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
        /// <param name="root">限定查找范围的根对象。省略时为 <c>null</c>。 / Root that bounds the lookup. Defaults to <c>null</c>.</param>
        /// <exception cref="NotSupportedException">当前状态无法完成 AttachWindow 所要求的操作。 / The current state prevents completion of attach window.</exception>
        public void AttachWindow(Window window, FrameworkElement? root = null) => throw new NotSupportedException();
        /// <summary>
        /// 在 ThemeProbe 中核对 Register Element 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the register element scenario in ThemeProbe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="element">承载附加属性或交互行为的目标元素。 / Target element that owns the attached value or behavior.</param>
        /// <exception cref="NotSupportedException">当前状态无法完成 RegisterElement 所要求的操作。 / The current state prevents completion of register element.</exception>
        public void RegisterElement(FrameworkElement element) => throw new NotSupportedException();
    }
}
