// ============================================================================
// 文件名称 / File Name   : CommunicationPollingOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPollingExecution.cs 拆分 / Extracted from CommunicationPollingExecution.cs
//                          2027-01-01 Codex 说明轮询周期与首读时序 / Document polling cadence and first read
// 功能说明 / Description : 将 Interval, ReadTimeout 等关联数据传给 CommunicationPollingExecution，保持同一份上下文。
//                          Groups Interval, ReadTimeout in a single CommunicationPollingOptions context for CommunicationPollingExecution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPollingExecution 的数据边界。
//                          Coordinates data exchanged with CommunicationPollingExecution in Communication.
// 关键约束 / Constraints : 同一连接的在途读取结束前，不能复用其传输资源。
//                          Do not reuse transport resources while a read is in flight.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationPollingExecution 中隔离 CommunicationPollingOptions 的点位轮询。
/// <para>Isolates point polling for CommunicationPollingOptions within CommunicationPollingExecution.</para>
/// </summary>
public sealed class CommunicationPollingOptions
{
    /// <summary>
    /// 为 CommunicationPollingOptions 绑定本次使用的依赖与初始条件（interval, readTimeout）。
    /// <para>Initializes CommunicationPollingOptions with the supplied interval, readTimeout context.</para>
    /// </summary>
    /// <param name="interval">轮询周期，默认 100 毫秒。 / Polling period, defaulting to 100 milliseconds.</param>
    /// <param name="readTimeout">一次驱动读取的超时时间，默认 10 秒。 / Single driver read timeout, defaulting to 10 seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>Interval &lt; TimeSpan.FromMilliseconds(10) || Interval &gt; TimeSpan.FromHours(1)</c>, <c>ReadTimeout &lt;= TimeSpan.Zero || ReadTimeout &gt; TimeSpan.FromMinutes(10)</c>。 / Rejected when a guard holds, including <c>Interval &lt; TimeSpan.FromMilliseconds(10) || Interval &gt; TimeSpan.FromHours(1)</c>, <c>ReadTimeout &lt;= TimeSpan.Zero || ReadTimeout &gt; TimeSpan.FromMinutes(10)</c>.</exception>
    public CommunicationPollingOptions(TimeSpan? interval = null, TimeSpan? readTimeout = null)
    {
        Interval = interval ?? TimeSpan.FromMilliseconds(100); ReadTimeout = readTimeout ?? TimeSpan.FromSeconds(10);
        if (Interval < TimeSpan.FromMilliseconds(10) || Interval > TimeSpan.FromHours(1)) throw new ArgumentOutOfRangeException(nameof(interval));
        if (ReadTimeout <= TimeSpan.Zero || ReadTimeout > TimeSpan.FromMinutes(10)) throw new ArgumentOutOfRangeException(nameof(readTimeout));
    }
    /// <summary>
    /// 首读立即执行。同周期设备从第二次读取起错峰，额外偏移小于一个周期且小于 100 毫秒。
    /// 驱动繁忙时，错过的节拍合并为一次。
    /// <para>Read immediately. Equal-period devices stagger their second read by less than one period
    /// and less than 100 ms. Ticks missed while busy coalesce into one pending poll.</para>
    /// </summary>
    public TimeSpan Interval { get; }
    /// <summary>
    /// 驱动读取的时限，不含等待设备串行访问权和 I/O 配额的时间。
    /// <para>Driver deadline, excluding waits for session ownership and an I/O permit.</para>
    /// </summary>
    public TimeSpan ReadTimeout { get; }
}
