// ============================================================================
// 文件名称 / File Name   : CommunicationSessionRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationServiceCollectionExtensions.cs 拆分 / Extracted from CommunicationServiceCollectionExtensions.cs
// 功能说明 / Description : 将 FactoryType, Capability, CommandIoKind, ReadIoKind 等关联数据传给 CommunicationServiceCollectionExtensions，保持同一份上下文。
//                          Groups FactoryType, Capability, CommandIoKind, ReadIoKind in a single CommunicationSessionRegistration context for CommunicationServiceCollectionExtensions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationServiceCollectionExtensions 的数据边界。
//                          Coordinates data exchanged with CommunicationServiceCollectionExtensions in Communication.
// 关键约束 / Constraints : 注册阶段不启动后台采集，服务由所属宿主管理。
//                          Do not start acquisition during registration. Let the host own services.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

internal sealed record CommunicationSessionRegistration(Type FactoryType, CommunicationSessionCapability Capability,
    CommunicationIoKind CommandIoKind, CommunicationIoKind ReadIoKind);
