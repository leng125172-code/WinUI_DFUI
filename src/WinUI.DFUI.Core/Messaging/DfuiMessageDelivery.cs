// ============================================================================
// 文件名称 / File Name   : DfuiMessageDelivery.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageBus.cs 拆分 / Extracted from IDfuiMessageBus.cs
// 功能说明 / Description : 处理 MessageBus 中的消息接收和投递。
//                          Chooses where a subscription callback executes.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageBus 的数据边界。
//                          Coordinates data exchanged with MessageBus in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Messaging;

/// <summary>
/// 处理 MessageBus 中的消息接收和投递。
/// <para>Chooses where a subscription callback executes.</para>
/// </summary>
public enum DfuiMessageDelivery
{
    /// <summary>在调用方上下文内处理消息。 / Handle the message in the caller context.</summary>
    Caller,
    /// <summary>派发到界面线程处理。 / Dispatch the message to the UI thread.</summary>
    UiThread
}
