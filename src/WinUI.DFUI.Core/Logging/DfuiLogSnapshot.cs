// ============================================================================
// 文件名称 / File Name   : DfuiLogSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
// 功能说明 / Description : 将 Revision, EvictedCount, TruncatedCount, Entries 等关联数据传给 DfuiLogBuffer，保持同一份上下文。
//                          Groups Revision, EvictedCount, TruncatedCount, Entries in a single DfuiLogSnapshot context for DfuiLogBuffer.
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
/// 在 LogBuffer 中隔离 DfuiLogSnapshot 的日志记录与显示。
/// <para>Isolates log capture and display for DfuiLogSnapshot within LogBuffer.</para>
/// </summary>
public sealed class DfuiLogSnapshot
{
    internal DfuiLogSnapshot(long revision, long evicted, long truncated, IReadOnlyList<DfuiLogEntry> entries)
    { Revision = revision; EvictedCount = evicted; TruncatedCount = truncated; Entries = entries; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 供 DfuiLogSnapshot 核对 Evicted Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed evicted count in DfuiLogSnapshot. Read again after concurrent updates.</para>
    /// </summary>
    public long EvictedCount { get; }
    /// <summary>
    /// 供 DfuiLogSnapshot 核对 Truncated Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed truncated count in DfuiLogSnapshot. Read again after concurrent updates.</para>
    /// </summary>
    public long TruncatedCount { get; }
    /// <summary>
    /// 供 DfuiLogSnapshot 处理日志记录与显示时使用的 Entries，按 IReadOnlyList&lt;DfuiLogEntry&gt; 契约传递。
    /// <para>Carries entries as IReadOnlyList&lt;DfuiLogEntry&gt; for log capture and display in DfuiLogSnapshot.</para>
    /// </summary>
    public IReadOnlyList<DfuiLogEntry> Entries { get; }
}
