// ============================================================================
// 文件名称 / File Name   : CommunicationConfiguration.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 接入按需只读查询 / Integrate on-demand read-only queries
// 功能说明 / Description : 处理 CommunicationConfiguration 中的配置载入和保存。
//                          Handles configuration handling in CommunicationConfiguration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationConfiguration 的数据边界。
//                          Coordinates data exchanged with CommunicationConfiguration in Communication.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationConfiguration 中的配置载入和保存。
/// <para>An immutable, startup-validated catalog. It contains no live sessions or credentials service.</para>
/// </summary>
public sealed class CommunicationConfiguration
{
    internal CommunicationConfiguration(IEnumerable<CommunicationDeviceDefinition> devices,
        IEnumerable<CommunicationSessionCapability> capabilities, bool enableConnections,
        int maximumConcurrentStarts, CommunicationSessionOwnerOptions sessionOptions, CommunicationIoBudgetOptions ioBudget,
        bool enableWrites, CommunicationCommandQueueOptions commandQueue, CommunicationCommandCapacityOptions commandCapacity,
        CommunicationSampleHubOptions sampleHub, bool enablePolling, IEnumerable<CommunicationPollingDefinition> polling,
        bool enableMessages, IEnumerable<CommunicationMessageDefinition> messages, long maximumMessageReservedBytes,
        bool enablePublishing, IEnumerable<CommunicationPublishDefinition> publishers, long maximumPublishReservedBytes,
        CommunicationReconnectOptions reconnect, IEnumerable<CommunicationDevicePolicy> devicePolicies,
        bool enableQueries, IEnumerable<CommunicationQueryDefinition> queries)
    {
        Devices = new ReadOnlyDictionary<string, CommunicationDeviceDefinition>(
            devices.ToDictionary(d => d.DeviceId, StringComparer.Ordinal));
        SessionCapabilities = new ReadOnlyDictionary<string, CommunicationSessionCapability>(
            capabilities.ToDictionary(c => c.Id, StringComparer.Ordinal));
        EnableConnections = enableConnections; MaximumConcurrentStarts = maximumConcurrentStarts; SessionOptions = sessionOptions;
        IoBudget = ioBudget;
        EnableWrites = enableWrites; CommandQueue = commandQueue;
        CommandCapacity = commandCapacity;
        SampleHub = sampleHub;
        EnablePolling = enablePolling;
        Polling = new ReadOnlyDictionary<string, CommunicationPollingDefinition>(polling.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
        EnableMessages = enableMessages;
        Messages = new ReadOnlyDictionary<string, CommunicationMessageDefinition>(messages.ToDictionary(m => m.DeviceId, StringComparer.Ordinal));
        MaximumMessageReservedBytes = maximumMessageReservedBytes;
        EnableQueries = enableQueries;
        Queries = new ReadOnlyDictionary<string, CommunicationQueryDefinition>(
            queries.ToDictionary(q => q.DeviceId, StringComparer.Ordinal));
        EnablePublishing = enablePublishing;
        Publishers = new ReadOnlyDictionary<string, CommunicationPublishDefinition>(publishers.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
        MaximumPublishReservedBytes = maximumPublishReservedBytes;
        Reconnect = reconnect;
        DevicePolicies = new ReadOnlyDictionary<string, CommunicationDevicePolicy>(devicePolicies.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
    }

    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 Devices，按 IReadOnlyDictionary&lt;string, CommunicationDeviceDefinition&gt; 契约传递。
    /// <para>Carries devices as IReadOnlyDictionary&lt;string, CommunicationDeviceDefinition&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationDeviceDefinition> Devices { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 SessionCapabilities，按 IReadOnlyDictionary&lt;string, CommunicationSessionCapability&gt; 契约传递。
    /// <para>Carries session capabilities as IReadOnlyDictionary&lt;string, CommunicationSessionCapability&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationSessionCapability> SessionCapabilities { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 在处理 Enable Connections 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enable connections in CommunicationConfiguration. Re-evaluate after a state change.</para>
    /// </summary>
    public bool EnableConnections { get; }
    /// <summary>
    /// 用于 CommunicationConfiguration 的 Maximum Concurrent Starts 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum concurrent starts in CommunicationConfiguration. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumConcurrentStarts { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 SessionOptions，按 CommunicationSessionOwnerOptions 契约传递。
    /// <para>Carries session options as CommunicationSessionOwnerOptions for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public CommunicationSessionOwnerOptions SessionOptions { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 IoBudget，按 CommunicationIoBudgetOptions 契约传递。
    /// <para>Carries io budget as CommunicationIoBudgetOptions for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public CommunicationIoBudgetOptions IoBudget { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 在处理 Enable Writes 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enable writes in CommunicationConfiguration. Re-evaluate after a state change.</para>
    /// </summary>
    public bool EnableWrites { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 CommandQueue，按 CommunicationCommandQueueOptions 契约传递。
    /// <para>Carries command queue as CommunicationCommandQueueOptions for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public CommunicationCommandQueueOptions CommandQueue { get; }
    /// <summary>
    /// 用于 CommunicationConfiguration 的 Command Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds command capacity in CommunicationConfiguration. Check it before allocating or starting work.</para>
    /// </summary>
    public CommunicationCommandCapacityOptions CommandCapacity { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 SampleHub，按 CommunicationSampleHubOptions 契约传递。
    /// <para>Carries sample hub as CommunicationSampleHubOptions for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public CommunicationSampleHubOptions SampleHub { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 在处理 Enable Polling 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enable polling in CommunicationConfiguration. Re-evaluate after a state change.</para>
    /// </summary>
    public bool EnablePolling { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 Polling，按 IReadOnlyDictionary&lt;string, CommunicationPollingDefinition&gt; 契约传递。
    /// <para>Carries polling as IReadOnlyDictionary&lt;string, CommunicationPollingDefinition&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationPollingDefinition> Polling { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 在处理 Enable Messages 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enable messages in CommunicationConfiguration. Re-evaluate after a state change.</para>
    /// </summary>
    public bool EnableMessages { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 Messages，按 IReadOnlyDictionary&lt;string, CommunicationMessageDefinition&gt; 契约传递。
    /// <para>Carries messages as IReadOnlyDictionary&lt;string, CommunicationMessageDefinition&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationMessageDefinition> Messages { get; }
    /// <summary>
    /// 用于 CommunicationConfiguration 的 Maximum Message Reserved Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum message reserved bytes in CommunicationConfiguration. Check it before allocating or starting work.</para>
    /// </summary>
    public long MaximumMessageReservedBytes { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 在处理 Enable Publishing 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enable publishing in CommunicationConfiguration. Re-evaluate after a state change.</para>
    /// </summary>
    public bool EnablePublishing { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 Publishers，按 IReadOnlyDictionary&lt;string, CommunicationPublishDefinition&gt; 契约传递。
    /// <para>Carries publishers as IReadOnlyDictionary&lt;string, CommunicationPublishDefinition&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationPublishDefinition> Publishers { get; }
    /// <summary>
    /// 用于 CommunicationConfiguration 的 Maximum Publish Reserved Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum publish reserved bytes in CommunicationConfiguration. Check it before allocating or starting work.</para>
    /// </summary>
    public long MaximumPublishReservedBytes { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 Reconnect，按 CommunicationReconnectOptions 契约传递。
    /// <para>Carries reconnect as CommunicationReconnectOptions for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public CommunicationReconnectOptions Reconnect { get; }
    /// <summary>
    /// 供 CommunicationConfiguration 处理配置载入和保存时使用的 DevicePolicies，按 IReadOnlyDictionary&lt;string, CommunicationDevicePolicy&gt; 契约传递。
    /// <para>Carries device policies as IReadOnlyDictionary&lt;string, CommunicationDevicePolicy&gt; for configuration handling in CommunicationConfiguration.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationDevicePolicy> DevicePolicies { get; }

    /// <summary>
    /// 宿主启动时冻结的按需查询开关。
    /// <para>Query opt-in frozen at host startup.</para>
    /// </summary>
    public bool EnableQueries { get; }

    /// <summary>
    /// 以设备标识索引的只读操作清单。
    /// <para>Read-only operation lists indexed by device identity.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationQueryDefinition> Queries { get; }
}
