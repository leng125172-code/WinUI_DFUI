// ============================================================================
// 文件名称 / File Name   : GalleryOperationScope.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryOperationScope 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryOperationScope in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryOperationScope。
//                          Map view data and interaction results to GalleryOperationScope.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

/// <summary>Owned by the page's UI thread. An invalidated operation may still be unwinding.</summary>
internal sealed class GalleryOperationScope
{
    private Operation? _current;
    internal bool IsRunning => _current is not null;

    internal Operation? TryBegin(CancellationToken lifetime, CancellationToken selection)
    {
        if (_current is not null || lifetime.IsCancellationRequested || selection.IsCancellationRequested) return null;
        return _current = new(this, lifetime, selection);
    }

    internal void Cancel() => _current?.Cancel();
    internal void Invalidate()
    {
        var previous = _current; _current = null;
        previous?.Cancel();
    }

    internal sealed class Operation : IDisposable
    {
        private readonly GalleryOperationScope _owner;
        private readonly CancellationTokenSource _source;
        private bool _disposed;
        internal Operation(GalleryOperationScope owner, CancellationToken lifetime, CancellationToken selection)
        {
            _owner = owner; _source = CancellationTokenSource.CreateLinkedTokenSource(lifetime, selection);
            Token = _source.Token;
        }
        internal CancellationToken Token { get; }
        internal bool IsCurrent => ReferenceEquals(_owner._current, this);
        internal bool CanPublish => IsCurrent && !Token.IsCancellationRequested;
        internal void Cancel() { if (!_disposed) _source.Cancel(); }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (IsCurrent) _owner._current = null;
            _source.Dispose();
        }
    }
}
