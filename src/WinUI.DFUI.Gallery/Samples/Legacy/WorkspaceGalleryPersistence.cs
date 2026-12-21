// ============================================================================
// 文件名称 / File Name   : WorkspaceGalleryPersistence.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Legacy 中组织 WorkspaceGalleryPersistence 的工作区与选项卡布局。
//                          Coordinates workspace and tab layout for WorkspaceGalleryPersistence in Legacy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkspaceGalleryPersistence。
//                          Map view data and interaction results to WorkspaceGalleryPersistence.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Gallery.Samples.Legacy;

/// <summary>
/// 在 Legacy 中组织 WorkspaceGalleryPersistence 的工作区与选项卡布局。
/// <para>Window-host-owned snapshot persistence; does not retain a model, page, or view.</para>
/// </summary>
/// <param name="config">本次调用的 config 输入，按 IDfuiConfigStore 约定处理。 / IDfuiConfigStore input for config in this operation.</param>
public sealed class WorkspaceGalleryPersistence(IDfuiConfigStore config) : IAsyncDisposable
{
    private readonly IndustrialWorkspaceLayoutStore _store = new(config, "Gallery");
    private readonly object _gate = new();
    private bool _stopping;
    internal Task<IndustrialWorkspaceLayout?> LoadAsync() => _store.LoadAsync();
    internal bool TryQueueSave(IndustrialWorkspaceLayout layout)
    { lock (_gate) { if (_stopping) return false; _store.QueueSave(layout); return true; } }
    internal Task StopAsync(CancellationToken token)
    { lock (_gate) { _stopping = true; return _store.FlushAsync(token); } }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    { lock (_gate) { _stopping = true; return _store.DisposeAsync(); } }
}
