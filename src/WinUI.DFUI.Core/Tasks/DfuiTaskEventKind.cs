// ============================================================================
// 文件名称 / File Name   : DfuiTaskEventKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 区分 IDfuiTaskService 中的 Queued, Started, Progress, Completed 等取值，供调用方选择处理分支。
//                          Distinguishes Queued, Started, Progress, Completed in IDfuiTaskService for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Tasks 内协调调用方和 TaskService 的数据边界。
//                          Coordinates data exchanged with TaskService in Tasks.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Tasks;

/// <summary>
/// 限定 TaskService 可识别的 DfuiTaskEventKind 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Task Event Kind cases recognized by TaskService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiTaskEventKind {
    /// <summary>已排队，尚不能认定执行完毕。 / Queued without proof of completion.</summary>
    Queued,
    /// <summary>执行已开始，释放资源前仍须等待结束。 / Work has started. Await completion before release.</summary>
    Started,
    /// <summary>报告任务中间进度，不指示完成。 / Report intermediate progress without signalling completion.</summary>
    Progress,
    /// <summary>本阶段执行成功。 / The current stage succeeded.</summary>
    Completed,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Failed,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Canceled }
