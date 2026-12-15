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
