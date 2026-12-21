// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisorException.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSupervisor.cs 拆分 / Extracted from CommunicationSupervisor.cs
// 功能说明 / Description : 把启动、运行或释放资源时的失败原因传给等待方。
//                          Reports startup, runtime or release failures to callers awaiting the supervisor.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分首次就绪、后台退出和资源释放三个完成条件。
//                          Track initial readiness, worker termination and resource release separately.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 把启动、运行或释放资源时的失败原因传给等待方。
/// <para>Reports startup, runtime or release failures to callers awaiting the supervisor.</para>
/// </summary>
/// <param name="failure">用于选择恢复措施的失败分类，无需解析异常文本。 / Failure category for recovery decisions without parsing exception text.</param>
public sealed class CommunicationSupervisorException(CommunicationSupervisorFailure failure)
    : Exception($"Communication supervisor failed ({failure}).")
{
/// <summary>
/// 用于选择恢复措施的失败分类，无需解析异常文本。
/// <para>Failure category for recovery decisions without parsing exception text.</para>
/// </summary>
public CommunicationSupervisorFailure Failure { get; } = failure; }
