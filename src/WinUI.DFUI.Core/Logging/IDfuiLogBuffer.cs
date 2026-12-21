// ============================================================================
// 文件名称 / File Name   : IDfuiLogBuffer.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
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

/// <summary>
/// 处理 LogBuffer 中的日志记录与显示。
/// <para>Handles log capture and display in LogBuffer.</para>
/// </summary>
public interface IDfuiLogBuffer
{
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    int Capacity { get; }
    /// <summary>
    /// 为 IDfuiLogBuffer 约定 Write 的调用边界，依据日志记录与显示的当前状态处理。
    /// <para>Defines the write operation for log capture and display within IDfuiLogBuffer.</para>
    /// </summary>
    /// <param name="level">传给 Write 的 LogLevel 输入。 / LogLevel input to Write.</param>
    /// <param name="category">传给 Write 的 string 输入。 / string input to Write.</param>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <param name="exception">传给 Write 的 string? 输入。省略时为 <c>null</c>。 / string? input to Write. Defaults to <c>null</c>.</param>
    /// <param name="eventId">用于关联诊断事件的标识，不能依赖本地化消息文本。省略时为 <c>0</c>。 / Identifier for correlating diagnostic events independently of localized messages. Defaults to <c>0</c>.</param>
    /// <returns>满足 Write 判定条件时为真。 / True when the write condition holds.</returns>
    bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0);
    /// <summary>
    /// 为 IDfuiLogBuffer 约定 Read 的调用边界，依据日志记录与显示的当前状态处理。
    /// <para>Defines the read operation for log capture and display within IDfuiLogBuffer.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of read.</returns>
    DfuiLogSnapshot Read();
    /// <summary>
    /// 为 IDfuiLogBuffer 约定 Clear 的调用边界，依据日志记录与显示的当前状态处理。
    /// <para>Defines the clear operation for log capture and display within IDfuiLogBuffer.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiLogSnapshot 结果。 / DfuiLogSnapshot result for the caller of clear.</returns>
    DfuiLogSnapshot Clear();
}
