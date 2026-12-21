// ============================================================================
// 文件名称 / File Name   : CommunicationSampleHubSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 将 Closed, Streams, Points, PointIdentityBytes 等关联数据传给 CommunicationSampleHub，保持同一份上下文。
//                          Groups Closed, Streams, Points, PointIdentityBytes in a single CommunicationSampleHubSnapshot context for CommunicationSampleHub.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationSampleHub 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationSampleHub fields together for a single invocation.</para>
/// </summary>
/// <param name="Closed">已停止接纳新数据，剩余缓冲区需按读取结果处理。 / New admissions have stopped. Inspect read results for any remaining data.</param>
/// <param name="Streams">本次调用的 Streams 输入，按 int 约定处理。 / int input for streams in this operation.</param>
/// <param name="Points">本次调用的 Points 输入，按 int 约定处理。 / int input for points in this operation.</param>
/// <param name="PointIdentityBytes">点位标识占用的字节额度，与样本载荷分开统计。 / Bytes charged to point identifiers separately from sample payloads.</param>
/// <param name="Subscriptions">本次调用的 Subscriptions 输入，按 int 约定处理。 / int input for subscriptions in this operation.</param>
/// <param name="ReservedBufferBytes">为缓冲区预先占用的字节额度，与当前数据量分开统计。 / Buffer quota reserved in bytes, tracked separately from live data.</param>
/// <param name="AcceptedSamples">本次调用的 AcceptedSamples 输入，按 long 约定处理。 / long input for accepted samples in this operation.</param>
/// <param name="RejectedSessionBatches">因会话标识不匹配而整批拒收的次数。 / Whole batches rejected for a mismatched session identity.</param>
/// <param name="RejectedSequenceSamples">未通过序号检查的采样值数量，按样本而非批次统计。 / Samples rejected by the sequence check, counted individually.</param>
/// <param name="RejectedPointBatches">因点位检查失败而整批拒收的次数。 / Batches rejected at point validation.</param>
/// <param name="UnobservedSamples">没有订阅方接收的采样值数量。 / Samples for which no subscriber received an update.</param>
/// <param name="RejectedRegistrations">未能建立订阅或数据流的注册请求数。 / Registration attempts that failed to establish a stream or subscription.</param>
public sealed record CommunicationSampleHubSnapshot(bool Closed, int Streams, int Points, long PointIdentityBytes, int Subscriptions, long ReservedBufferBytes,
    long AcceptedSamples, long RejectedSessionBatches, long RejectedSequenceSamples, long RejectedPointBatches, long UnobservedSamples, long RejectedRegistrations);
