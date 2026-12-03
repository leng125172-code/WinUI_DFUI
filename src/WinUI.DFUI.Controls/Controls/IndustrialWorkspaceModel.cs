namespace WinUI.DFUI.Controls;

public enum IndustrialWorkspacePane { Primary, Secondary }

/// <summary>A runtime document. Only its stable ID, never Content or Title, is saved in a layout.</summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialWorkspaceDocument
{
    public IndustrialWorkspaceDocument(string id, string title, object? content = null, bool canClose = true)
    {
        WorkspaceLayoutRules.ValidateId(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (title.Length > 512) throw new ArgumentOutOfRangeException(nameof(title));
        Id = id; Title = title; Content = content; CanClose = canClose;
    }
    public string Id { get; }
    public string Title { get; }
    public object? Content { get; }
    public bool CanClose { get; }
}

/// <summary>An immutable view of an open document's placement.</summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialWorkspaceTab
{
    internal IndustrialWorkspaceTab(IndustrialWorkspaceDocument document, IndustrialWorkspacePane pane, bool pinned)
    { Document = document; Pane = pane; IsPinned = pinned; }
    public IndustrialWorkspaceDocument Document { get; }
    public IndustrialWorkspacePane Pane { get; }
    public bool IsPinned { get; }
    public bool CanClose => Document.CanClose && !IsPinned;
}

/// <summary>Versioned, presentation-only layout. Documents are ordered within each pane by their list order.</summary>
public sealed class IndustrialWorkspaceLayout
{
    public int Version { get; init; } = 1;
    public bool IsSplit { get; init; }
    public IndustrialWorkspacePane ActivePane { get; init; }
    public string? PrimarySelectedId { get; init; }
    public string? SecondarySelectedId { get; init; }
    public IReadOnlyList<IndustrialWorkspacePlacement> Documents { get; init; } = [];
}

public sealed class IndustrialWorkspacePlacement
{
    public string Id { get; init; } = "";
    public IndustrialWorkspacePane Pane { get; init; }
    public bool IsPinned { get; init; }
}

/// <summary>Finite document ownership and atomic layout transitions. Mutate on the owning UI dispatcher when presented.</summary>
public sealed class IndustrialWorkspaceModel
{
    public const int MaximumDocumentCount = 128;
    private List<IndustrialWorkspaceTab> _tabs = [];
    private string? _primary, _secondary;
    public event EventHandler? Changed;
    public IReadOnlyList<IndustrialWorkspaceTab> Documents => _tabs.AsReadOnly();
    public bool IsSplit { get; private set; }
    public IndustrialWorkspacePane ActivePane { get; private set; }
    public string? PrimarySelectedId => _primary;
    public string? SecondarySelectedId => _secondary;
    public long Revision { get; private set; }

    /// <returns>True if newly opened; an existing ID activates the original document without replacing its content.</returns>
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

    /// <summary>All close gestures must use this rule; pinning never overrides a document's permanent protection.</summary>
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

    public bool Select(string id)
    {
        WorkspaceLayoutRules.ValidateId(id); var tab = Find(id);
        if (tab is null) return false;
        if (Selected(tab.Pane) == id && ActivePane == tab.Pane) return true;
        SetSelected(tab.Pane, id); ActivePane = tab.Pane; Notify(); return true;
    }

    public bool SetPinned(string id, bool pinned)
    {
        WorkspaceLayoutRules.ValidateId(id); var tab = Find(id);
        if (tab is null) return false;
        if (tab.IsPinned == pinned) return true;
        _tabs = _tabs.Select(t => ReferenceEquals(t, tab) ? new IndustrialWorkspaceTab(t.Document, t.Pane, pinned) : t).ToList();
        Notify(); return true;
    }

    /// <summary>Moves once, selects the moved document, and selects its old neighbour in the source pane. Index is a final pane index, or -1 to append.</summary>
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

    /// <summary>Merging appends secondary documents after primary documents, preserving the active document.</summary>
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

    public IndustrialWorkspaceLayout CaptureLayout() => new()
    {
        IsSplit = IsSplit, ActivePane = ActivePane, PrimarySelectedId = _primary, SecondarySelectedId = _secondary,
        Documents = Array.AsReadOnly(_tabs.Select(t => new IndustrialWorkspacePlacement { Id = t.Document.Id, Pane = t.Pane, IsPinned = t.IsPinned }).ToArray())
    };

    /// <summary>Restores atomically. Unknown documents are skipped; malformed/unknown-version layouts leave the current workspace intact.</summary>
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

internal static class WorkspaceLayoutRules
{
    internal static void ValidateId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128 || id != id.Trim() || id.Any(char.IsControl)) throw new ArgumentException("Use a stable ID of at most 128 characters without surrounding whitespace or control characters.", nameof(id));
    }
    internal static void ValidatePane(IndustrialWorkspacePane pane)
    { if (pane is not (IndustrialWorkspacePane.Primary or IndustrialWorkspacePane.Secondary)) throw new ArgumentOutOfRangeException(nameof(pane)); }
    internal static bool IsValid(IndustrialWorkspaceLayout layout)
    {
        if (layout.Version != 1 || layout.Documents is null || layout.Documents.Count > IndustrialWorkspaceModel.MaximumDocumentCount || layout.Documents.Count < 0) return false;
        try
        {
            ValidatePane(layout.ActivePane); if (layout.PrimarySelectedId is not null) ValidateId(layout.PrimarySelectedId); if (layout.SecondarySelectedId is not null) ValidateId(layout.SecondarySelectedId);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in layout.Documents) { if (entry is null) return false; ValidateId(entry.Id); ValidatePane(entry.Pane); if (!ids.Add(entry.Id)) return false; }
            return true;
        }
        catch (ArgumentException) { return false; }
    }
}
