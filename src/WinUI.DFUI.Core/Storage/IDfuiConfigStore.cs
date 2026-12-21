// ============================================================================
// 文件名称 / File Name   : IDfuiConfigStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ConfigStore 中的配置载入和保存。
//                          Handles configuration handling in ConfigStore.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 ConfigStore 的数据边界。
//                          Coordinates data exchanged with ConfigStore in Storage.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 ConfigStore 中的配置载入和保存。
/// <para>Crash-safe, atomic local JSON configuration store for DFUI framework settings and consumer app sections.</para>
/// </summary>
public interface IDfuiConfigStore
{
    /// <summary>
    /// 供 IDfuiConfigStore 处理配置载入和保存时使用的 FilePath，按 string 契约传递。
    /// <para>Carries file path as string for configuration handling in IDfuiConfigStore.</para>
    /// </summary>
    string FilePath { get; }
    /// <summary>
    /// 供 IDfuiConfigStore 处理配置载入和保存时使用的 Current，按 DfuiAppSettings 契约传递。
    /// <para>Returns a detached copy for consumers of the existing mutable API.</para>
    /// </summary>
    DfuiAppSettings Current { get; }
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    DfuiAppSettingsSnapshot Snapshot => Current.ToSnapshot();
    /// <summary>
    /// 为 IDfuiConfigStore 约定 Read Startup Snapshot 的调用边界，依据配置载入和保存的当前状态处理。
    /// <para>Returns committed preferences before the first window and theme resources are created. The default uses <see cref="Snapshot"/> for existing custom stores. Persistent custom stores may synchronously load and commit their startup snapshot here; do not wait on work that requires the calling UI thread or raise UI notifications before attachment. Called once by each host lifecycle when automatic preferences are enabled.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiAppSettingsSnapshot 结果。 / DfuiAppSettingsSnapshot result for the caller of read startup snapshot.</returns>
    DfuiAppSettingsSnapshot ReadStartupSnapshot() => Snapshot;
    /// <summary>
    /// 在 IDfuiConfigStore 的 Settings Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiConfigStore subscribers of Settings Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<DfuiAppSettings>? SettingsChanged;

    /// <summary>
    /// 在 IDfuiConfigStore 中调度 Load，调用方需要观察异步结果及异常。
    /// <para>Coordinates load in IDfuiConfigStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
    Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiConfigStore 中调度 Save，调用方需要观察异步结果及异常。
    /// <para>Coordinates save in IDfuiConfigStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task SaveAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// 在 IDfuiConfigStore 中调度 Update，调用方需要观察异步结果及异常。
    /// <para>Coordinates update in IDfuiConfigStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="mutate">本次调用使用的 mutate 委托，由调用方提供。 / Caller-provided delegate for mutate.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default);
    /// <summary>
    /// 为 IDfuiConfigStore 约定 Get Section 的调用边界，依据配置载入和保存的当前状态处理。
    /// <para>Defines the get section operation for configuration handling within IDfuiConfigStore.</para>
    /// </summary>
    /// <typeparam name="T">约束 GetSection 所用的 T 类型。 / Type used for the T contract in GetSection.</typeparam>
    /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
    /// <param name="defaultValue">找不到有效配置项时由调用方指定的回退值。 / Caller-provided fallback when no usable setting is found.</param>
    /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get section.</returns>
    T GetSection<T>(string key, T defaultValue);
    /// <summary>
    /// 在 IDfuiConfigStore 中调度 Set Section，调用方需要观察异步结果及异常。
    /// <para>Coordinates set section in IDfuiConfigStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <typeparam name="T">约束 SetSectionAsync 所用的 T 类型。 / Type used for the T contract in SetSectionAsync.</typeparam>
    /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
    /// <param name="value">本次调用的 value 输入，按 T 约定处理。 / T input for value in this operation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default);
}
