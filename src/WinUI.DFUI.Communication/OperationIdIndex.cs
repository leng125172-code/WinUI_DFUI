// ============================================================================
// 文件名称 / File Name   : OperationIdIndex.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-28
// 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial creation
// 功能说明 / Description : 分页保存已受理的操作编号，跨连接拒绝重复请求。
//                          Keep admitted operation IDs in pages to reject replays across connections.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-28
// 核心职责 / Core Duty   : 扩容时只重建索引，保留每个操作的完整编号。
//                          Rebuild bucket links without relocating full pages of IDs.
// 关键约束 / Constraints : 调用方持有准入锁，先查重和预留，再提交。禁止淘汰旧编号。
//                          The admission lock covers lookup, reservation and commit. Never evict IDs.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 仅追加已受理的写入或发布编号。每个设备的两类队列分别限额。
/// <para>Append admitted write or publish IDs under separate per-device limits.</para>
/// </summary>
internal sealed class OperationIdIndex
{
    private const int PageSize = 256;
    private readonly List<(Guid Id, int Previous)[]> _pages = [];
    private int[] _heads = [];

    internal int Count { get; private set; }

    // [AI-Note] 链接从 1 开始，0 表示链尾。散列只选桶，重复判定比较完整编号。
    // [AI-Note] Links are one-based with zero as the terminator. Compare the full ID on every hit.
    internal bool Contains(Guid id)
    {
        if (Count == 0) return false;
        int link = _heads[Bucket(id)];
        while (link != 0)
        {
            ref var entry = ref At(link - 1);
            if (entry.Id == id) return true;
            link = entry.Previous;
        }
        return false;
    }

    // [AI-Note] 先准备存储，拒绝准入后可复用同一空位。仅首个未满页可改变长度。
    // [AI-Note] A rejected admission leaves its reserved slot reusable. Only the first short page can grow.
    internal void ReserveNext(int limit)
    {
        if (Count >= limit) throw new InvalidOperationException("Operation history is full.");
        if (Count == _pages.Count * PageSize)
        {
            int size = Math.Min(Count == 0 ? 16 : PageSize, limit - Count);
            _pages.Add(new (Guid, int)[size]);
        }
        else if (Count < PageSize && Count == _pages[0].Length)
        {
            var page = _pages[0];
            Array.Resize(ref page, Math.Min(limit, Count * 2));
            _pages[0] = page;
        }

        // [AI-Note] 每桶平均最多两个编号。容量上限 65536，桶数取素数，降低等间隔编号聚集的风险。
        // [AI-Note] Keep at most two IDs per bucket on average. Prime counts reduce clustering for strided IDs.
        if (Count < _heads.Length * 2) return;
        ReadOnlySpan<int> sizes = [17, 37, 79, 163, 331, 673, 1361, 2729, 5471, 10949, 21911, 43853];
        int next = 0;
        while (sizes[next] * 2 <= Count) next++;
        _heads = new int[sizes[next]];
        for (int i = 0; i < Count; i++) Link(i, At(i).Id);
    }

    // [AI-Note] 入队前已查重并预留空间，提交阶段不再分配内存。
    // [AI-Note] Duplicate and capacity checks precede this allocation-free admission commit.
    internal void Commit(Guid id)
    {
        Link(Count, id);
        Count++;
    }

    private void Link(int index, Guid id)
    {
        ref int head = ref _heads[Bucket(id)];
        At(index) = (id, head);
        head = index + 1;
    }

    private int Bucket(Guid id) => (int)(unchecked((uint)id.GetHashCode()) % (uint)_heads.Length);

    private ref (Guid Id, int Previous) At(int index) => ref _pages[index / PageSize][index % PageSize];
}
