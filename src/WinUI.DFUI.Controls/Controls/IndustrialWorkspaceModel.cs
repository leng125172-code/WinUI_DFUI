// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 WorkspaceModel 的工作区与选项卡布局。
//                          Coordinates workspace and tab layout for WorkspaceModel in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkspaceModel。
//                          Map view data and interaction results to WorkspaceModel.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 WorkspaceModel 的工作区与选项卡布局。
/// <para>Finite document ownership and atomic layout transitions. Mutate on the owning UI dispatcher when presented.</para>
/// </summary>
public sealed class IndustrialWorkspaceModel
{
    /// <summary>
    /// 用于 IndustrialWorkspaceModel 的 Maximum Document Count 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum document count in IndustrialWorkspaceModel. Check it before allocating or starting work.</para>
    /// </summary>
    public const int MaximumDocumentCount = 128;
    private List<IndustrialWorkspaceTab> _tabs = [];
    private string? _primary, _secondary;
    /// <summary>
    /// 在 IndustrialWorkspaceModel 的 Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialWorkspaceModel subscribers of Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler? Changed;
    /// <summary>
    /// 由当前实例的 <c>_tabs.AsReadOnly()</c> 计算，读取时以 IndustrialWorkspaceModel 的状态为准。
    /// <para>Derived from <c>_tabs.AsReadOnly()</c> in the current IndustrialWorkspaceModel context.</para>
    /// </summary>
    public IReadOnlyList<IndustrialWorkspaceTab> Documents => _tabs.AsReadOnly();
    /// <summary>
    /// 供 IndustrialWorkspaceModel 在处理 Is Split 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is split in IndustrialWorkspaceModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsSplit { get; private set; }
    /// <summary>
    /// 供 IndustrialWorkspaceModel 处理工作区与选项卡布局时使用的 ActivePane，按 IndustrialWorkspacePane 契约传递。
    /// <para>Carries active pane as IndustrialWorkspacePane for workspace and tab layout in IndustrialWorkspaceModel.</para>
    /// </summary>
    public IndustrialWorkspacePane ActivePane { get; private set; }
    /// <summary>
    /// 用于在 IndustrialWorkspaceModel 范围内关联 Primary Selected Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates primary selected id records within IndustrialWorkspaceModel independently of display text.</para>
    /// </summary>
    public string? PrimarySelectedId => _primary;
    /// <summary>
    /// 用于在 IndustrialWorkspaceModel 范围内关联 Secondary Selected Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates secondary selected id records within IndustrialWorkspaceModel independently of display text.</para>
    /// </summary>
    public string? SecondarySelectedId => _secondary;
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; private set; }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Open 时使用 ValidatePane，结果受本次调用上下文约束。
    /// <para>Uses ValidatePane in the IndustrialWorkspaceModel path for open.</para>
    /// </summary>
    /// <param name="document">传给 SetSelected 的 IndustrialWorkspaceDocument 输入。不可为空。 / IndustrialWorkspaceDocument input to SetSelected. Required.</param>
    /// <param name="pane">用于初始化 ActivePane 的 IndustrialWorkspacePane 值。省略时为 <c>IndustrialWorkspacePane.Primary</c>。 / IndustrialWorkspacePane value used to initialize ActivePane. Defaults to <c>IndustrialWorkspacePane.Primary</c>.</param>
    /// <returns>满足 Open 判定条件时为真。 / True when the open condition holds.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_tabs.Count &gt;= MaximumDocumentCount</c>。 / Rejected when a guard holds, including <c>_tabs.Count &gt;= MaximumDocumentCount</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool Open(IndustrialWorkspaceDocument document, IndustrialWorkspacePane pane = IndustrialWorkspacePane.Primary)
    {
        ArgumentNullException.ThrowIfNull(document); WorkspaceLayoutRules.ValidatePane(pane);
        var existing = Find(document.Id);
        if (existing is not null) { Select(document.Id); return false; }
        if (_tabs.Count >= MaximumDocumentCount) throw new InvalidOperationException("The workspace document limit has been reached.");
        _tabs = [.. _tabs, new(document, pane, false)];
        if (pane == IndustrialWorkspacePane.Secondary) IsSplit = true;
        SetSelected(pane, document.Id); ActivePane = pane; Notify(); return true;
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Close 时使用 ValidateId，结果受本次调用上下文约束。
    /// <para>All close gestures must use this rule; pinning never overrides a document's permanent protection.</para>
    /// </summary>
    /// <param name="id">传给 Find 的 string 输入。 / string input to Find.</param>
    /// <returns>满足 Close 判定条件时为真。 / True when the close condition holds.</returns>
    public bool Close(string id)
    {
        WorkspaceLayoutRules.ValidateId(id); var tab = Find(id);
        if (tab is null || !tab.CanClose) return false;
        var order = _tabs.Where(t => t.Pane == tab.Pane).ToList(); int index = order.IndexOf(tab);
        _tabs = _tabs.Where(t => !ReferenceEquals(t, tab)).ToList();
        if (Selected(tab.Pane) == id)
        {
            order.RemoveAt(index);
            SetSelected(tab.Pane, order.Count == 0 ? null : order[Math.Min(index, order.Count - 1)].Document.Id);
        }
        Notify(); return true;
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Select 时使用 ValidateId，结果受本次调用上下文约束。
    /// <para>Uses ValidateId in the IndustrialWorkspaceModel path for select.</para>
    /// </summary>
    /// <param name="id">传给 SetSelected 的 string 输入。 / string input to SetSelected.</param>
    /// <returns>满足 Select 判定条件时为真。 / True when the select condition holds.</returns>
    public bool Select(string id)
    {
        WorkspaceLayoutRules.ValidateId(id); var tab = Find(id);
        if (tab is null) return false;
        if (Selected(tab.Pane) == id && ActivePane == tab.Pane) return true;
        SetSelected(tab.Pane, id); ActivePane = tab.Pane; Notify(); return true;
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Set Pinned 时使用 ValidateId，结果受本次调用上下文约束。
    /// <para>Uses ValidateId in the IndustrialWorkspaceModel path for set pinned.</para>
    /// </summary>
    /// <param name="id">传给 Find 的 string 输入。 / string input to Find.</param>
    /// <param name="pinned">传给 IndustrialWorkspaceTab 的 bool 输入。 / bool input to IndustrialWorkspaceTab.</param>
    /// <returns>满足 SetPinned 判定条件时为真。 / True when the set pinned condition holds.</returns>
    public bool SetPinned(string id, bool pinned)
    {
        WorkspaceLayoutRules.ValidateId(id); var tab = Find(id);
        if (tab is null) return false;
        if (tab.IsPinned == pinned) return true;
        _tabs = _tabs.Select(t => ReferenceEquals(t, tab) ? new IndustrialWorkspaceTab(t.Document, t.Pane, pinned) : t).ToList();
        Notify(); return true;
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Move 时使用 ValidateId，结果受本次调用上下文约束。
    /// <para>Moves once, selects the moved document, and selects its old neighbour in the source pane. Index is a final pane index, or -1 to append.</para>
    /// </summary>
    /// <param name="id">传给 SetSelected 的 string 输入。 / string input to SetSelected.</param>
    /// <param name="pane">用于初始化 ActivePane 的 IndustrialWorkspacePane 值。 / IndustrialWorkspacePane value used to initialize ActivePane.</param>
    /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>-1</c>。 / Position within the current collection bounds. Defaults to <c>-1</c>.</param>
    /// <returns>满足 Move 判定条件时为真。 / True when the move condition holds.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>index &lt; -1 || index &gt; target.Count</c>。 / Rejected when a guard holds, including <c>index &lt; -1 || index &gt; target.Count</c>.</exception>
    public bool Move(string id, IndustrialWorkspacePane pane, int index = -1)
    {
        WorkspaceLayoutRules.ValidateId(id); WorkspaceLayoutRules.ValidatePane(pane);
        var tab = Find(id); if (tab is null) return false;
        var target = _tabs.Where(t => t.Pane == pane && !ReferenceEquals(t, tab)).ToList();
        if (index < -1 || index > target.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (index == -1) index = target.Count;
        var source = _tabs.Where(t => t.Pane == tab.Pane).ToList(); int oldIndex = source.IndexOf(tab);
        if (pane != tab.Pane && Selected(tab.Pane) == id)
        {
            source.RemoveAt(oldIndex);
            SetSelected(tab.Pane, source.Count == 0 ? null : source[Math.Min(oldIndex, source.Count - 1)].Document.Id);
        }
        target.Insert(index, new(tab.Document, pane, tab.IsPinned));
        var other = _tabs.Where(t => t.Pane != pane && !ReferenceEquals(t, tab));
        var next = pane == IndustrialWorkspacePane.Primary ? target.Concat(other).ToList() : other.Concat(target).ToList();
        bool changed = pane != tab.Pane || oldIndex != index || Selected(pane) != id || ActivePane != pane;
        _tabs = next; if (pane == IndustrialWorkspacePane.Secondary) IsSplit = true;
        SetSelected(pane, id); ActivePane = pane;
        if (changed) Notify(); return true;
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Set Split 时使用 Where，结果受本次调用上下文约束。
    /// <para>Merging appends secondary documents after primary documents, preserving the active document.</para>
    /// </summary>
    /// <param name="split">用于初始化 IsSplit 的 bool 值。 / bool value used to initialize IsSplit.</param>
    public void SetSplit(bool split)
    {
        if (IsSplit == split) return;
        if (!split)
        {
            string? selected = ActivePane == IndustrialWorkspacePane.Secondary ? _secondary : _primary;
            _tabs = _tabs.Where(t => t.Pane == IndustrialWorkspacePane.Primary)
                .Concat(_tabs.Where(t => t.Pane == IndustrialWorkspacePane.Secondary)).Select(t => new IndustrialWorkspaceTab(t.Document, IndustrialWorkspacePane.Primary, t.IsPinned)).ToList();
            _primary = selected ?? _tabs.FirstOrDefault()?.Document.Id; _secondary = null; ActivePane = IndustrialWorkspacePane.Primary;
        }
        IsSplit = split; Notify();
    }

    /// <summary>
    /// IndustrialWorkspaceModel 处理 Capture Layout 时使用 AsReadOnly，结果受本次调用上下文约束。
    /// <para>Uses AsReadOnly in the IndustrialWorkspaceModel path for capture layout.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IndustrialWorkspaceLayout 结果。 / IndustrialWorkspaceLayout result for the caller of capture layout.</returns>
    public IndustrialWorkspaceLayout CaptureLayout() => new()
    {
        IsSplit = IsSplit, ActivePane = ActivePane, PrimarySelectedId = _primary, SecondarySelectedId = _secondary,
        Documents = Array.AsReadOnly(_tabs.Select(t => new IndustrialWorkspacePlacement { Id = t.Document.Id, Pane = t.Pane, IsPinned = t.IsPinned }).ToArray())
    };

    /// <summary>
    /// 尝试在 IndustrialWorkspaceModel 中执行 Restore Layout，调用方须检查返回结果再推进状态。
    /// <para>Restores atomically. Unknown documents are skipped; malformed/unknown-version layouts leave the current workspace intact.</para>
    /// </summary>
    /// <param name="layout">用于初始化 IsSplit 的 IndustrialWorkspaceLayout 值。不可为空。 / IndustrialWorkspaceLayout value used to initialize IsSplit. Required.</param>
    /// <param name="availableDocuments">本次处理使用的 availableDocuments 集合，调用期间保持内容稳定。不可为空。 / Input sequence for available documents. Keep it stable during the call. Required.</param>
    /// <returns>满足 TryRestoreLayout 判定条件时为真。 / True when the try restore layout condition holds.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>availableDocuments.Count &lt; 0 || availableDocuments.Count &gt; MaximumDocumentCount</c>。 / Rejected when a guard holds, including <c>availableDocuments.Count &lt; 0 || availableDocuments.Count &gt; MaximumDocumentCount</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>doc is null || !available.TryAdd(doc.Id, doc)</c>。 / Rejected when a guard holds, including <c>doc is null || !available.TryAdd(doc.Id, doc)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool TryRestoreLayout(IndustrialWorkspaceLayout layout, IReadOnlyList<IndustrialWorkspaceDocument> availableDocuments)
    {
        ArgumentNullException.ThrowIfNull(layout); ArgumentNullException.ThrowIfNull(availableDocuments);
        if (!WorkspaceLayoutRules.IsValid(layout)) return false;
        if (availableDocuments.Count < 0 || availableDocuments.Count > MaximumDocumentCount) throw new ArgumentOutOfRangeException(nameof(availableDocuments));
        var available = new Dictionary<string, IndustrialWorkspaceDocument>(StringComparer.Ordinal);
        for (int index = 0; index < availableDocuments.Count; index++)
        { var doc = availableDocuments[index]; if (doc is null || !available.TryAdd(doc.Id, doc)) throw new ArgumentException("Provide unique, non-null runtime documents.", nameof(availableDocuments)); }
        var restored = new List<IndustrialWorkspaceTab>();
        foreach (var placement in layout.Documents)
            if (available.TryGetValue(placement.Id, out var doc)) restored.Add(new(doc, layout.IsSplit ? placement.Pane : IndustrialWorkspacePane.Primary, placement.IsPinned));
        string? Selection(IndustrialWorkspacePane pane, string? preferred) => restored.Any(t => t.Pane == pane && t.Document.Id == preferred) ? preferred : restored.FirstOrDefault(t => t.Pane == pane)?.Document.Id;
        _tabs = restored; IsSplit = layout.IsSplit; ActivePane = IsSplit ? layout.ActivePane : IndustrialWorkspacePane.Primary;
        _primary = Selection(IndustrialWorkspacePane.Primary, layout.PrimarySelectedId);
        _secondary = Selection(IndustrialWorkspacePane.Secondary, layout.SecondarySelectedId);
        Notify(); return true;
    }

    private IndustrialWorkspaceTab? Find(string id) => _tabs.Find(t => t.Document.Id == id);
    private string? Selected(IndustrialWorkspacePane pane) => pane == IndustrialWorkspacePane.Primary ? _primary : _secondary;
    private void SetSelected(IndustrialWorkspacePane pane, string? id) { if (pane == IndustrialWorkspacePane.Primary) _primary = id; else _secondary = id; }
    private void Notify() { Revision++; Changed?.Invoke(this, EventArgs.Empty); }
}
