using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>Host-local resource leases. Not an OS/process-wide serial lock or DNS alias resolver.</summary>
public sealed class CommunicationResourceLeases
{
    private readonly object _gate = new();
    private readonly Dictionary<CommunicationResourceIdentity, (Guid Token, CommunicationSessionId Owner)> _entries = [];
    public int Count { get { lock (_gate) return _entries.Count; } }

    public bool TryAcquire(CommunicationResourceIdentity resource, CommunicationSessionId owner, out CommunicationResourceLease? lease)
    {
        ArgumentNullException.ThrowIfNull(resource); ArgumentNullException.ThrowIfNull(owner);
        lock (_gate)
        {
            if (_entries.ContainsKey(resource)) { lease = null; return false; }
            var token = Guid.NewGuid(); _entries.Add(resource, (token, owner));
            lease = new(this, resource, owner, token); return true;
        }
    }

    public bool TryAcquireAll(IReadOnlyCollection<CommunicationResourceIdentity> resources, CommunicationSessionId owner,
        out IReadOnlyList<CommunicationResourceLease> leases)
    {
        ArgumentNullException.ThrowIfNull(resources); ArgumentNullException.ThrowIfNull(owner);
        var copy = resources.ToArray();
        if (copy.Length is < 1 or > 16 || copy.Any(r => r is null) || copy.Distinct().Count() != copy.Length)
            throw new ArgumentException("A resource group must contain 1..16 distinct identities.", nameof(resources));
        lock (_gate)
        {
            if (copy.Any(_entries.ContainsKey)) { leases = []; return false; }
            var result = new List<CommunicationResourceLease>();
            foreach (var resource in copy)
            {
                var token = Guid.NewGuid(); _entries.Add(resource, (token, owner)); result.Add(new(this, resource, owner, token));
            }
            leases = result.AsReadOnly(); return true;
        }
    }

    internal void Release(CommunicationResourceIdentity resource, Guid token)
    {
        lock (_gate)
            if (_entries.TryGetValue(resource, out var entry) && entry.Token == token) _entries.Remove(resource);
    }
}

public sealed class CommunicationResourceLease : IDisposable
{
    private readonly CommunicationResourceLeases _registry;
    private readonly Guid _token;
    private int _released;
    internal CommunicationResourceLease(CommunicationResourceLeases registry, CommunicationResourceIdentity resource,
        CommunicationSessionId owner, Guid token) { _registry = registry; Resource = resource; Owner = owner; _token = token; }
    public CommunicationResourceIdentity Resource { get; }
    public CommunicationSessionId Owner { get; }
    public bool IsReleased => Volatile.Read(ref _released) != 0;
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _registry.Release(Resource, _token); }
}
