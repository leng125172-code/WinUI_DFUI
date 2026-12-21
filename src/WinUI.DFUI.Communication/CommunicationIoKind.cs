// ============================================================================
// 文件名称 / File Name   : CommunicationIoKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationIoBudget.cs 拆分 / Extracted from CommunicationIoBudget.cs
// 功能说明 / Description : 区分 CommunicationIoBudget 中的 Asynchronous, SynchronousFallback 等取值，供调用方选择处理分支。
//                          Distinguishes Asynchronous, SynchronousFallback in CommunicationIoBudget for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationIoBudget 的数据边界。
//                          Coordinates data exchanged with CommunicationIoBudget in Communication.
// 关键约束 / Constraints : 异步及同步回退分别计数，在途操作退出后归还配额。
//                          Account for asynchronous and synchronous fallback work separately and release slots on completion.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 限定 CommunicationIoBudget 可识别的 CommunicationIoKind 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Io Kind cases recognized by CommunicationIoBudget. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationIoKind {
    /// <summary>使用异步操作，等待期间无需占用同步执行配额。 / Use asynchronous I/O outside the synchronous fallback quota.</summary>
    Asynchronous,
    /// <summary>同步调用须占用独立执行预算。 / Charge synchronous operations against the fallback budget.</summary>
    SynchronousFallback }
