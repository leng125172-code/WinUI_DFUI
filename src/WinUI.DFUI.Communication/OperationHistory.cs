// ============================================================================
// 文件名称 / File Name   : OperationHistory.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-15
// 修改记录 / History     : 2026-12-15 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 OperationHistory 中的模块服务与调用契约。
//                          Handles module contracts and services in OperationHistory.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-15
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 OperationHistory 的数据边界。
//                          Coordinates data exchanged with OperationHistory in Communication.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

internal static class OperationHistory
{
    // Called under the admission lock after checking the configured history limit.
    // Reserve before handing work to the owner so recording an accepted ID cannot resize the set.
    internal static void ReserveNext(HashSet<Guid> operations, int limit)
    {
        if (operations.Count == operations.Capacity)
            operations.EnsureCapacity(Math.Min(limit, Math.Max(16, operations.Count * 2)));
    }
}
