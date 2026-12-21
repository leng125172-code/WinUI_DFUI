// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceLayoutStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 WorkspaceLayoutStore 的工作区与选项卡布局。
//                          Coordinates workspace and tab layout for WorkspaceLayoutStore in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkspaceLayoutStore。
//                          Map view data and interaction results to WorkspaceLayoutStore.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 WorkspaceLayoutStore 的工作区与选项卡布局。
/// <para>Persists only layout snapshots in an independent config section. Own per workspace; load before queueing, flush on window close.</para>
/// </summary>
public sealed class IndustrialWorkspaceLayoutStore : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDfuiConfigStore _config;
    private readonly string _section;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _operations = new();
    private readonly CancellationToken _operationToken;
    private readonly TimeSpan _shutdownTimeout;
    private Task<IndustrialWorkspaceLayout?>? _load;
    private Task? _writer, _dispose;
    private IndustrialWorkspaceLayout? _pending;
    private IndustrialWorkspaceLayout? _current;
    private Exception? _error;
    private bool _loaded, _stopping;
    private int _flushing;

    /// <summary>
    /// 为 IndustrialWorkspaceLayoutStore 绑定本次使用的依赖与初始条件（config, workspaceKey, shutdownTimeout）。
    /// <para>Initializes IndustrialWorkspaceLayoutStore with the supplied config, workspaceKey, shutdownTimeout context.</para>
    /// </summary>
    /// <param name="config">本次调用的 config 输入，按 IDfuiConfigStore 约定处理。不可为空。 / IDfuiConfigStore input for config in this operation. Required.</param>
    /// <param name="workspaceKey">传给 ValidateId 的 string 输入。 / string input to ValidateId.</param>
    /// <param name="shutdownTimeout">本次处理的 shutdownTimeout 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for shutdown timeout, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>_shutdownTimeout &lt;= TimeSpan.Zero || _shutdownTimeout &gt; TimeSpan.FromMinutes(1)</c>。 / Rejected when a guard holds, including <c>_shutdownTimeout &lt;= TimeSpan.Zero || _shutdownTimeout &gt; TimeSpan.FromMinutes(1)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public IndustrialWorkspaceLayoutStore(IDfuiConfigStore config, string workspaceKey, TimeSpan? shutdownTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(config); WorkspaceLayoutRules.ValidateId(workspaceKey);
        _shutdownTimeout = shutdownTimeout ?? TimeSpan.FromSeconds(5);
        if (_shutdownTimeout <= TimeSpan.Zero || _shutdownTimeout > TimeSpan.FromMinutes(1)) throw new ArgumentOutOfRangeException(nameof(shutdownTimeout));
        _operationToken = _operations.Token; _config = config; _section = "Dfui.Workspace." + workspaceKey;
    }
    /// <summary>
    /// 供 IndustrialWorkspaceLayoutStore 处理工作区与选项卡布局时使用的 LastSaveError，按 Exception? 契约传递。
    /// <para>Last background save error. Pending data is retained and FlushAsync explicitly retries it.</para>
    /// </summary>
    public Exception? LastSaveError { get { lock (_gate) return _error; } }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 IndustrialWorkspaceLayoutStore 中执行 Load，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Invalid or newer layouts throw without overwriting the stored section. Cancellation affects only this wait.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
    public async Task<IndustrialWorkspaceLayout?> LoadAsync(CancellationToken cancellationToken = default)
    {
        Task<IndustrialWorkspaceLayout?> load;
        lock (_gate) { ObjectDisposedException.ThrowIf(_stopping, this); _load ??= Task.Run(ReadAsync); load = _load; }
        await load.WaitAsync(cancellationToken).ConfigureAwait(false);
        lock (_gate) return _current is null ? null : Clone(_current);
    }
    private async Task<IndustrialWorkspaceLayout?> ReadAsync()
    {
        try
        {
            var settings = await _config.LoadAsync(_operationToken).ConfigureAwait(false);
            _operationToken.ThrowIfCancellationRequested();
            var layout = Read(settings);
            lock (_gate) { _operationToken.ThrowIfCancellationRequested(); _current = layout; _loaded = true; }
            return layout;
        }
        catch { lock (_gate) _load = null; throw; }
    }
    private IndustrialWorkspaceLayout? Read(DfuiAppSettings settings)
    {
        if (!settings.CustomSections.TryGetValue(_section, out var value)) return null;
        if (value.ValueKind != JsonValueKind.Object) throw new InvalidDataException("The stored workspace layout must be an object.");
        var properties = new HashSet<string>(StringComparer.OrdinalIgnoreCase); int? version = null;
        foreach (var property in value.EnumerateObject())
        {
            if (!properties.Add(property.Name)) throw new InvalidDataException("Duplicate workspace layout properties were preserved without interpretation.");
            if (property.Name.Equals("version", StringComparison.OrdinalIgnoreCase))
            {
                if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out int number)) throw new InvalidDataException("The workspace layout version is invalid.");
                version = number;
            }
        }
        if (version != 1) throw new InvalidDataException("The workspace layout version is missing or unsupported; it was preserved.");
        IndustrialWorkspaceLayout? layout;
        try { layout = value.Deserialize<IndustrialWorkspaceLayout>(JsonOptions); }
        catch (JsonException error) { throw new InvalidDataException("The stored workspace layout is invalid; it was preserved.", error); }
        if (layout is null || !WorkspaceLayoutRules.IsValid(layout)) throw new InvalidDataException("The stored workspace layout is invalid or unsupported; it was preserved.");
        return layout;
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// IndustrialWorkspaceLayoutStore 处理 Queue Save 时使用 IsValid，结果受本次调用上下文约束。
    /// <para>Uses IsValid in the IndustrialWorkspaceLayoutStore path for queue save.</para>
    /// </summary>
    /// <param name="layout">传给 InvalidOperationException 的 IndustrialWorkspaceLayout 输入。不可为空。 / IndustrialWorkspaceLayout input to InvalidOperationException. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>!WorkspaceLayoutRules.IsValid(layout)</c>。 / Rejected when a guard holds, including <c>!WorkspaceLayoutRules.IsValid(layout)</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!_loaded</c>。 / Rejected when a guard holds, including <c>!_loaded</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void QueueSave(IndustrialWorkspaceLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!WorkspaceLayoutRules.IsValid(layout)) throw new ArgumentException("Provide a supported workspace layout.", nameof(layout));
        var snapshot = Clone(layout);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (!_loaded) throw new InvalidOperationException("Load the workspace layout successfully before saving it.");
            _pending = snapshot; _error = null; StartWriter();
        }
    }
    private void StartWriter() { if (_writer is null) _writer = Task.Run(WriteLoopAsync); }
    private async Task WriteLoopAsync()
    {
        try
        {
            bool delay;
            lock (_gate) delay = _flushing == 0;
            if (delay) await Task.Delay(TimeSpan.FromMilliseconds(150)).ConfigureAwait(false);
            while (true)
            {
                IndustrialWorkspaceLayout? batch;
                lock (_gate) batch = _pending;
                if (batch is null) return;
                // Invoke custom stores on the worker too; an async-shaped implementation may perform synchronous IO.
                await _config.UpdateAsync(settings =>
                {
                    _operationToken.ThrowIfCancellationRequested();
                    _ = Read(settings); // Never overwrite a newer schema introduced by another writer.
                    settings.CustomSections[_section] = JsonSerializer.SerializeToElement(batch, JsonOptions);
                }, _operationToken).ConfigureAwait(false);
                _operationToken.ThrowIfCancellationRequested();
                lock (_gate) { _operationToken.ThrowIfCancellationRequested(); _current = batch; _error = null; if (ReferenceEquals(_pending, batch)) _pending = null; }
            }
        }
        catch (Exception error) { lock (_gate) _error = error; }
        finally
        {
            lock (_gate)
            {
                _writer = null;
                if (_pending is not null && _error is null) StartWriter();
            }
        }
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 IndustrialWorkspaceLayoutStore 中执行 Flush，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Drains accepted changes, retrying a previous failure. A cancelled wait does not discard data or stop the writer.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>_error is not null</c>。 / Rejected when a guard holds, including <c>_error is not null</c>.</exception>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        _operationToken.ThrowIfCancellationRequested();
        lock (_gate) _flushing++;
        try
        {
            while (true)
            {
                Task? writer;
                lock (_gate)
                {
                    if (_pending is not null && _writer is null) { _error = null; StartWriter(); }
                    writer = _writer;
                    if (writer is null) return;
                }
                await writer.WaitAsync(cancellationToken).ConfigureAwait(false);
                lock (_gate) if (_error is not null) throw new IOException("Workspace layout save failed; pending data was retained.", _error);
            }
        }
        finally { lock (_gate) _flushing--; }
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        lock (_gate) { _stopping = true; _dispose ??= Task.Run(StopAsync); return new(_dispose); }
    }
    private async Task StopAsync()
    {
        using var deadline = new CancellationTokenSource(_shutdownTimeout);
        try
        {
            Task? load;
            lock (_gate) load = _load;
            if (load is not null)
            {
                try { await load.WaitAsync(deadline.Token).ConfigureAwait(false); }
                catch (Exception) when (load.IsFaulted) { /* An observed load failure accepted no writes. */ }
            }
            await FlushAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (deadline.IsCancellationRequested)
        { throw new TimeoutException("Workspace layout shutdown timed out; outstanding IO was cancelled.", error); }
        finally
        {
            // Mark the operation token cancelled before returning, including for non-cooperative custom stores.
            // Such a store may return late, but our mutation then refuses to write or publish a loaded state.
            Task cancellation = _operations.CancelAsync();
            Task[] operations;
            lock (_gate) operations = new[] { _load, _writer }.OfType<Task>().ToArray();
            _ = Task.WhenAll(operations.Append(cancellation)).ContinueWith(static (completed, state) =>
            { _ = completed.Exception; ((CancellationTokenSource)state!).Dispose(); }, _operations,
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }
    private static IndustrialWorkspaceLayout Clone(IndustrialWorkspaceLayout value) => new()
    {
        Version = value.Version, IsSplit = value.IsSplit, ActivePane = value.ActivePane,
        PrimarySelectedId = value.PrimarySelectedId, SecondarySelectedId = value.SecondarySelectedId,
        Documents = Array.AsReadOnly(value.Documents.Select(d => new IndustrialWorkspacePlacement { Id = d.Id, Pane = d.Pane, IsPinned = d.IsPinned }).ToArray())
    };
}
