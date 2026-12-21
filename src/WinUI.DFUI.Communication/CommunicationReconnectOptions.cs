// ============================================================================
// 文件名称 / File Name   : CommunicationReconnectOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationReconnectPolicy.cs 拆分 / Extracted from CommunicationReconnectPolicy.cs
// 功能说明 / Description : 将 Enabled, MaximumRetries, InitialDelay, MaximumDelay 等关联数据传给 CommunicationReconnectPolicy，保持同一份上下文。
//                          Groups Enabled, MaximumRetries, InitialDelay, MaximumDelay in a single CommunicationReconnectOptions context for CommunicationReconnectPolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationReconnectPolicy 的数据边界。
//                          Coordinates data exchanged with CommunicationReconnectPolicy in Communication.
// 关键约束 / Constraints : 旧会话释放前不得重复占用端口，不能自动重放写入。
//                          Release the prior session before reacquiring its port. Never replay writes implicitly.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationReconnectPolicy 中隔离 CommunicationReconnectOptions 的断线重连。
/// <para>Isolates connection recovery for CommunicationReconnectOptions within CommunicationReconnectPolicy.</para>
/// </summary>
public sealed class CommunicationReconnectOptions
{
    /// <summary>
    /// 为 CommunicationReconnectOptions 绑定本次使用的依赖与初始条件（enabled, maximumRetries, initialDelay, maximumDelay）。
    /// <para>Initializes CommunicationReconnectOptions with the supplied enabled, maximumRetries, initialDelay, maximumDelay context.</para>
    /// </summary>
    /// <param name="enabled">用于初始化 Enabled 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize Enabled. Defaults to <c>false</c>.</param>
    /// <param name="maximumRetries">用于初始化 MaximumRetries 的 int 值。省略时为 <c>3</c>。 / int value used to initialize MaximumRetries. Defaults to <c>3</c>.</param>
    /// <param name="initialDelay">本次处理的 initialDelay 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for initial delay, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="maximumDelay">本次处理的 maximumDelay 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for maximum delay, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="jitterFraction">用于初始化 JitterFraction 的 double 值。省略时为 <c>0.2</c>。 / double value used to initialize JitterFraction. Defaults to <c>0.2</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumRetries is &lt; 0 or &gt; 32</c>, <c>InitialDelay &lt; TimeSpan.FromMilliseconds(10) || InitialDelay &gt; TimeSpan.FromMinutes(5)</c>, <c>MaximumDelay &lt; InitialDelay || MaximumDelay &gt; TimeSpan.FromMinutes(5)</c>, <c>!double.IsFinite(jitterFraction) || jitterFraction is &lt; 0 or &gt; 1</c>。 / Rejected when a guard holds, including <c>maximumRetries is &lt; 0 or &gt; 32</c>, <c>InitialDelay &lt; TimeSpan.FromMilliseconds(10) || InitialDelay &gt; TimeSpan.FromMinutes(5)</c>, <c>MaximumDelay &lt; InitialDelay || MaximumDelay &gt; TimeSpan.FromMinutes(5)</c>, <c>!double.IsFinite(jitterFraction) || jitterFraction is &lt; 0 or &gt; 1</c>.</exception>
    public CommunicationReconnectOptions(bool enabled = false, int maximumRetries = 3,
        TimeSpan? initialDelay = null, TimeSpan? maximumDelay = null, double jitterFraction = 0.2)
    {
        InitialDelay = initialDelay ?? TimeSpan.FromMilliseconds(500); MaximumDelay = maximumDelay ?? TimeSpan.FromSeconds(30);
        if (maximumRetries is < 0 or > 32) throw new ArgumentOutOfRangeException(nameof(maximumRetries));
        if (InitialDelay < TimeSpan.FromMilliseconds(10) || InitialDelay > TimeSpan.FromMinutes(5)) throw new ArgumentOutOfRangeException(nameof(initialDelay));
        if (MaximumDelay < InitialDelay || MaximumDelay > TimeSpan.FromMinutes(5)) throw new ArgumentOutOfRangeException(nameof(maximumDelay));
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
        if (!double.IsFinite(jitterFraction) || jitterFraction is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(jitterFraction));
        Enabled = enabled; MaximumRetries = maximumRetries; JitterFraction = jitterFraction;
    }
    /// <summary>
    /// 供 CommunicationReconnectOptions 在处理 Enabled 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enabled in CommunicationReconnectOptions. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Enabled { get; }
    /// <summary>
    /// 用于 CommunicationReconnectOptions 的 Maximum Retries 边界判断，应在分配或执行前核对。
    /// <para>Retries after the initial attempt, never an implicit reset when a connection opens.</para>
    /// </summary>
    public int MaximumRetries { get; }
    /// <summary>
    /// 用于 CommunicationReconnectOptions 的 Initial Delay 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for CommunicationReconnectOptions initial delay. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan InitialDelay { get; }
    /// <summary>
    /// 用于 CommunicationReconnectOptions 的 Maximum Delay 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for CommunicationReconnectOptions maximum delay. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan MaximumDelay { get; }
    /// <summary>
    /// 供 CommunicationReconnectOptions 处理断线重连时使用的 JitterFraction，按 double 契约传递。
    /// <para>Carries jitter fraction as double for connection recovery in CommunicationReconnectOptions.</para>
    /// </summary>
    public double JitterFraction { get; }
}
