// ============================================================================
// 文件名称 / File Name   : Lease.cs
// 项目/模块 / Module      : WinUI.DFUI.RuntimeTaskSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 Program.cs 拆分 / Extracted from Program.cs
// 功能说明 / Description : 在异步释放完成后递增计数，用于检查重试前的作用域清理。
//                          Counts completed asynchronous disposals to verify scope cleanup before retry.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对后台任务与进度。
//                          Checks background tasks and progress using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

internal sealed class Lease(Probe probe) : IAsyncDisposable
{
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public async ValueTask DisposeAsync() { await Task.Yield(); Interlocked.Increment(ref probe.Disposed); }
}
