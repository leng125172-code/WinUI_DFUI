// ============================================================================
// 文件名称 / File Name   : CommunicationPollingSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPollingExecution.cs 拆分 / Extracted from CommunicationPollingExecution.cs
// 功能说明 / Description : 处理 CommunicationPollingExecution 中的点位轮询。
//                          Handles point polling in CommunicationPollingExecution.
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
/// 处理 CommunicationPollingExecution 中的点位轮询。
/// <para>Handles point polling in CommunicationPollingExecution.</para>
/// </summary>
/// <param name="Started">启动流程已经触发，是否可接纳请求需另查运行状态。 / Startup has been initiated. Check availability separately before submission.</param>
/// <param name="Stopping">已发出停止请求，后台工作可能仍在退出。 / A stop was requested. Background work may still be draining.</param>
/// <param name="Reading">本次调用的 Reading 输入，按 bool 约定处理。 / bool input for reading in this operation.</param>
/// <param name="Attempts">本次调用的 Attempts 输入，按 long 约定处理。 / long input for attempts in this operation.</param>
/// <param name="PublishedBatches">发布到订阅通道的批次数，一批可包含多个采样点。 / Batches published to subscribers. One batch can contain multiple points.</param>
/// <param name="PublishedSamples">发布的采样值数量，按单个样本统计。 / Individual samples published across batches.</param>
public sealed record CommunicationPollingSnapshot(bool Started, bool Stopping, bool Reading,
    long Attempts, long PublishedBatches, long PublishedSamples);
