// ============================================================================
// 文件名称 / File Name   : CommunicationSessionOwnerOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSessionOwner.cs 拆分 / Extracted from CommunicationSessionOwner.cs
// 功能说明 / Description : 为 CommunicationSessionOwner 提供 ArgumentOutOfRangeException 操作，调用范围由 CommunicationSessionOwnerOptions 限定。
//                          Provides ArgumentOutOfRangeException operations for CommunicationSessionOwner through CommunicationSessionOwnerOptions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSessionOwner 的数据边界。
//                          Coordinates data exchanged with CommunicationSessionOwner in Communication.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationSessionOwner 中隔离 CommunicationSessionOwnerOptions 的会话所有权。
/// <para>Isolates session ownership for CommunicationSessionOwnerOptions within CommunicationSessionOwner.</para>
/// </summary>
public sealed class CommunicationSessionOwnerOptions
{
    /// <summary>
    /// 为 CommunicationSessionOwnerOptions 绑定本次使用的依赖与初始条件（openTimeout, stopGracePeriod, factoryTimeout）。
    /// <para>Initializes CommunicationSessionOwnerOptions with the supplied openTimeout, stopGracePeriod, factoryTimeout context.</para>
    /// </summary>
    /// <param name="openTimeout">本次处理的 openTimeout 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for open timeout, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="stopGracePeriod">本次处理的 stopGracePeriod 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for stop grace period, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="factoryTimeout">本次处理的 factoryTimeout 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for factory timeout, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>FactoryTimeout &lt;= TimeSpan.Zero || FactoryTimeout &gt; TimeSpan.FromMinutes(10)</c>, <c>OpenTimeout &lt;= TimeSpan.Zero || OpenTimeout &gt; TimeSpan.FromMinutes(10)</c>, <c>StopGracePeriod &lt; TimeSpan.Zero || StopGracePeriod &gt; TimeSpan.FromMinutes(1)</c>。 / Rejected when a guard holds, including <c>FactoryTimeout &lt;= TimeSpan.Zero || FactoryTimeout &gt; TimeSpan.FromMinutes(10)</c>, <c>OpenTimeout &lt;= TimeSpan.Zero || OpenTimeout &gt; TimeSpan.FromMinutes(10)</c>, <c>StopGracePeriod &lt; TimeSpan.Zero || StopGracePeriod &gt; TimeSpan.FromMinutes(1)</c>.</exception>
    public CommunicationSessionOwnerOptions(TimeSpan? openTimeout = null, TimeSpan? stopGracePeriod = null, TimeSpan? factoryTimeout = null)
    {
        FactoryTimeout = factoryTimeout ?? TimeSpan.FromSeconds(10);
        if (FactoryTimeout <= TimeSpan.Zero || FactoryTimeout > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(factoryTimeout));
        OpenTimeout = openTimeout ?? TimeSpan.FromSeconds(10);
        StopGracePeriod = stopGracePeriod ?? TimeSpan.FromSeconds(2);
        if (OpenTimeout <= TimeSpan.Zero || OpenTimeout > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(openTimeout));
        if (StopGracePeriod < TimeSpan.Zero || StopGracePeriod > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(stopGracePeriod));
    }
    /// <summary>
    /// 用于 CommunicationSessionOwnerOptions 的 Factory Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for CommunicationSessionOwnerOptions factory timeout. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan FactoryTimeout { get; }
    /// <summary>
    /// 用于 CommunicationSessionOwnerOptions 的 Open Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for CommunicationSessionOwnerOptions open timeout. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan OpenTimeout { get; }
    /// <summary>
    /// 用于 CommunicationSessionOwnerOptions 的 Stop Grace Period 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for CommunicationSessionOwnerOptions stop grace period. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan StopGracePeriod { get; }
}
