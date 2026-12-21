// ============================================================================
// 文件名称 / File Name   : DfuiFileLoggingOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiFileLogging.cs 拆分 / Extracted from DfuiFileLogging.cs
// 功能说明 / Description : 处理 FileLogging 中的日志记录与显示。
//                          Settings for the built-in rolling logs in the application data directory.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 FileLogging 的数据边界。
//                          Coordinates data exchanged with FileLogging in Hosting.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 FileLogging 中的日志记录与显示。
/// <para>Settings for the built-in rolling logs in the application data directory.</para>
/// </summary>
public sealed class DfuiFileLoggingOptions
{
    /// <summary>
    /// 供 DfuiFileLoggingOptions 在处理 Enabled 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enabled in DfuiFileLoggingOptions. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Enabled { get; set; } = true;
    /// <summary>
    /// 用于 DfuiFileLoggingOptions 的 Minimum Level 边界判断，应在分配或执行前核对。
    /// <para>Bounds minimum level in DfuiFileLoggingOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
    /// <summary>
    /// 用于 DfuiFileLoggingOptions 的 Maximum File Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum file bytes in DfuiFileLoggingOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public long MaximumFileBytes { get; set; } = 5 * 1024 * 1024;
    /// <summary>
    /// 供 DfuiFileLoggingOptions 处理日志记录与显示时使用的 RetainedFiles，按 int 契约传递。
    /// <para>Carries retained files as int for log capture and display in DfuiFileLoggingOptions.</para>
    /// </summary>
    public int RetainedFiles { get; set; } = 7;
}
