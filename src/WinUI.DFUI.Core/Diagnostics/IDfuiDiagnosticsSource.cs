// ============================================================================
// 文件名称 / File Name   : IDfuiDiagnosticsSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 DiagnosticsSource 中的诊断材料与导出。
//                          Handles diagnostic records and export in DiagnosticsSource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 在 Diagnostics 内协调调用方和 DiagnosticsSource 的数据边界。
//                          Coordinates data exchanged with DiagnosticsSource in Diagnostics.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;

namespace WinUI.DFUI.Diagnostics;

/// <summary>
/// 处理 DiagnosticsSource 中的诊断材料与导出。
/// <para>Optional support summary. Runs off the UI thread; return only vetted, non-sensitive diagnostic fields, never credentials, raw records, connection strings or absolute paths. Implementations must be thread-safe, cooperate with cancellation and limit JSON to 1 MiB. An optional status field can report collected, disabled, not_started, partial or unavailable.</para>
/// </summary>
public interface IDfuiDiagnosticsSource
{
    /// <summary>
    /// 供 IDfuiDiagnosticsSource 呈现 Name，不作为持久化标识。
    /// <para>Unique archive section identifier containing ASCII letters, digits, hyphens or underscores.</para>
    /// </summary>
    string Name { get; }
    /// <summary>
    /// 在 IDfuiDiagnosticsSource 中调度 Capture，调用方需要观察异步结果及异常。
    /// <para>Coordinates capture in IDfuiDiagnosticsSource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
    Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default);
}
