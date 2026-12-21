// ============================================================================
// 文件名称 / File Name   : DfuiLogEntry.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
// 功能说明 / Description : 为 DfuiLogBuffer 提供 ToString 操作，调用范围由 DfuiLogEntry 限定。
//                          Provides ToString operations for DfuiLogBuffer through DfuiLogEntry.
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

/// <summary>
/// 在 LogBuffer 中隔离 DfuiLogEntry 的日志记录与显示。
/// <para>Isolates log capture and display for DfuiLogEntry within LogBuffer.</para>
/// </summary>
[Bindable]
public sealed class DfuiLogEntry
{
    internal DfuiLogEntry(long sequence, DateTimeOffset timestamp, LogLevel level, string category, int eventId, string message, string? exception, bool truncated)
    { Sequence = sequence; Timestamp = timestamp; Level = level; Category = category; EventId = eventId; Message = message; Exception = exception; IsTruncated = truncated; }
    /// <summary>
    /// 供同一来源的记录排序使用，不能跨独立会话推定先后关系。
    /// <para>Orders records within one source without imposing order across unrelated sessions.</para>
    /// </summary>
    public long Sequence { get; }
    /// <summary>
    /// 供 DfuiLogEntry 处理日志记录与显示时使用的 Timestamp，按 DateTimeOffset 契约传递。
    /// <para>Carries timestamp as DateTimeOffset for log capture and display in DfuiLogEntry.</para>
    /// </summary>
    public DateTimeOffset Timestamp { get; }
    /// <summary>
    /// 供 DfuiLogEntry 处理日志记录与显示时使用的 Level，按 LogLevel 契约传递。
    /// <para>Carries level as LogLevel for log capture and display in DfuiLogEntry.</para>
    /// </summary>
    public LogLevel Level { get; }
    /// <summary>
    /// 供 DfuiLogEntry 处理日志记录与显示时使用的 Category，按 string 契约传递。
    /// <para>Carries category as string for log capture and display in DfuiLogEntry.</para>
    /// </summary>
    public string Category { get; }
    /// <summary>
    /// 用于在 DfuiLogEntry 范围内关联 Event Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates event id records within DfuiLogEntry independently of display text.</para>
    /// </summary>
    public int EventId { get; }
    /// <summary>
    /// 供 DfuiLogEntry 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiLogEntry message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; }
    /// <summary>
    /// 保留原始故障原因，向用户展示或记录前需去除敏感内容。
    /// <para>Original cause for diagnostics. Redact sensitive data before display or logging.</para>
    /// </summary>
    public string? Exception { get; }
    /// <summary>
    /// 供 DfuiLogEntry 在处理 Is Truncated 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is truncated in DfuiLogEntry. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsTruncated { get; }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiLogEntry 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiLogEntry for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => $"[{Level}] {Message}";
    /// <summary>
    /// 供 DfuiLogEntry 处理日志记录与显示时使用的 Detail，按 string 契约传递。
    /// <para>Carries detail as string for log capture and display in DfuiLogEntry.</para>
    /// </summary>
    public string Detail => $"{Timestamp:O} [{Level}] {Category} ({EventId})\n{Message}" + (Exception is null ? "" : "\n" + Exception);
}
