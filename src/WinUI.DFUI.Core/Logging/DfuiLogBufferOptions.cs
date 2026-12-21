// ============================================================================
// 文件名称 / File Name   : DfuiLogBufferOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
// 功能说明 / Description : 将 Capacity, MaximumTextLength, MinimumLevel 等关联数据传给 DfuiLogBuffer，保持同一份上下文。
//                          Groups Capacity, MaximumTextLength, MinimumLevel in a single DfuiLogBufferOptions context for DfuiLogBuffer.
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
/// 在 LogBuffer 中隔离 DfuiLogBufferOptions 的日志记录与显示。
/// <para>Opt-in, bounded diagnostic memory. File logs and durable audits are independent.</para>
/// </summary>
public sealed class DfuiLogBufferOptions
{
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    public int Capacity { get; set; } = 1000;
    /// <summary>
    /// 用于 DfuiLogBufferOptions 的 Maximum Text Length 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum text length in DfuiLogBufferOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumTextLength { get; set; } = 4096;
    /// <summary>
    /// 用于 DfuiLogBufferOptions 的 Minimum Level 边界判断，应在分配或执行前核对。
    /// <para>Bounds minimum level in DfuiLogBufferOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
}
