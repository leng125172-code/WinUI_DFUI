// ============================================================================
// 文件名称 / File Name   : DfuiLogBuffer.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 LogBuffer 中的日志记录与显示。
//                          Handles log capture and display in LogBuffer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Logging 内协调调用方和 LogBuffer 的数据边界。
//                          Coordinates data exchanged with LogBuffer in Logging.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Logging;

internal sealed class DfuiLogBuffer : IDfuiLogBuffer
{
    private readonly object _gate = new();
    private readonly Queue<DfuiLogEntry> _entries = new();
    private readonly TimeProvider _clock;
    private readonly int _limit;
    private readonly LogLevel _minimum;
    private long _sequence, _revision, _evicted, _truncated;
    /// <summary>
    /// 为 DfuiLogBuffer 绑定本次使用的依赖与初始条件（options, clock）。
    /// <para>Initializes DfuiLogBuffer with the supplied options, clock context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="clock">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <exception cref="ArgumentOutOfRangeException">DfuiLogBuffer 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiLogBuffer.</exception>
    public DfuiLogBuffer(IOptions<DfuiLogBufferOptions> options, TimeProvider clock)
    {
        var value = options.Value;
        if (value.Capacity is < 1 or > 10000 || value.MaximumTextLength is < 64 or > 65536 || value.MinimumLevel is < LogLevel.Trace or > LogLevel.None)
            throw new ArgumentOutOfRangeException(nameof(options), "Capacity: 1..10000; text length: 64..65536; minimum level: Trace..None.");
        Capacity = value.Capacity; _limit = value.MaximumTextLength; _minimum = value.MinimumLevel; _clock = clock;
    }
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    public int Capacity { get; }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiLogBuffer 处理 Write 时使用 Trim，结果受本次调用上下文约束。
    /// <para>Uses Trim in the DfuiLogBuffer path for write.</para>
    /// </summary>
    /// <param name="level">传给 Write 的 LogLevel 输入。 / LogLevel input to Write.</param>
    /// <param name="category">传给 Trim 的 string 输入。不可为空。 / string input to Trim. Required.</param>
    /// <param name="message">本次投递或记录的消息。不可为空。 / Message to deliver or record. Required.</param>
    /// <param name="exception">传给 Trim 的 string? 输入。省略时为 <c>null</c>。 / string? input to Trim. Defaults to <c>null</c>.</param>
    /// <param name="eventId">用于关联诊断事件的标识，不能依赖本地化消息文本。省略时为 <c>0</c>。 / Identifier for correlating diagnostic events independently of localized messages. Defaults to <c>0</c>.</param>
    /// <returns>满足 Write 判定条件时为真。 / True when the write condition holds.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>level is &lt; LogLevel.Trace or &gt; LogLevel.None</c>。 / Rejected when a guard holds, including <c>level is &lt; LogLevel.Trace or &gt; LogLevel.None</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0)
    {
        ArgumentNullException.ThrowIfNull(category); ArgumentNullException.ThrowIfNull(message);
        if (level is < LogLevel.Trace or > LogLevel.None) throw new ArgumentOutOfRangeException(nameof(level));
        if (level == LogLevel.None || level < _minimum) return false;
        bool truncated = false;
        string Trim(string text, int maximum)
        {
            if (text.Length <= maximum) return text;
            truncated = true; int end = maximum - 1;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            return text[..end] + "…";
        }
        category = Trim(category, Math.Min(512, _limit)); message = Trim(message, _limit); exception = exception is null ? null : Trim(exception, _limit);
        var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (_entries.Count == Capacity) { _entries.Dequeue(); _evicted++; }
            _entries.Enqueue(new(++_sequence, now, level, category, eventId, message, exception, truncated));
            if (truncated) _truncated++;
            _revision++; return true;
        }
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiLogBuffer 处理 Read 时使用 AsReadOnly，结果受本次调用上下文约束。
    /// <para>Uses AsReadOnly in the DfuiLogBuffer path for read.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of read.</returns>
    public DfuiLogSnapshot Read() { lock (_gate) return new(_revision, _evicted, _truncated, Array.AsReadOnly(_entries.ToArray())); }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 为 DfuiLogBuffer 约定 Clear 的调用边界，依据日志记录与显示的当前状态处理。
    /// <para>Defines the clear operation for log capture and display within DfuiLogBuffer.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of clear.</returns>
    public DfuiLogSnapshot Clear() { lock (_gate) { _entries.Clear(); _evicted = _truncated = 0; return new(++_revision, 0, 0, Array.Empty<DfuiLogEntry>()); } }
}
