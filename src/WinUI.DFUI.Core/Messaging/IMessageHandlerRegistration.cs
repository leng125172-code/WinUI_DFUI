// ============================================================================
// 文件名称 / File Name   : IMessageHandlerRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageHandler.cs 拆分 / Extracted from IDfuiMessageHandler.cs
// 功能说明 / Description : 为 IDfuiMessageHandler 提供 Attach 操作，调用范围由 IMessageHandlerRegistration 限定。
//                          Provides Attach operations for IDfuiMessageHandler through IMessageHandlerRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageHandler 的数据边界。
//                          Coordinates data exchanged with MessageHandler in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Messaging;

internal interface IMessageHandlerRegistration
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="scope">传给 Attach 的 IDfuiMessageScope 输入。 / IDfuiMessageScope input to Attach.</param>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="lifetime">本次调用的 lifetime 输入，按 DfuiMessageHandlerService 约定处理。 / DfuiMessageHandlerService input for lifetime in this operation.</param>
    void Attach(IDfuiMessageScope scope, IServiceScopeFactory services, DfuiMessageHandlerService lifetime);
}
