using System.Collections.ObjectModel;
using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>Immutable configuration. Parameter values are never included in default diagnostics.</summary>
public sealed class CommunicationDeviceDefinition
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId)
        : this(deviceId, displayName, capabilityId, null) { }

    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters)
        : this(deviceId, displayName, capabilityId, parameters, (CommunicationResourceIdentity?)null) { }

    public CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters, CommunicationResourceIdentity? resource)
        : this(deviceId, displayName, capabilityId, parameters, resource is null ? [] : [resource]) { }

    public static CommunicationDeviceDefinition ForResources(string deviceId, string displayName, string capabilityId,
        IEnumerable<CommunicationResourceIdentity> resources, IEnumerable<KeyValuePair<string, string>>? parameters = null)
        => new(deviceId, displayName, capabilityId, parameters, resources);

    private CommunicationDeviceDefinition(string deviceId, string displayName, string capabilityId,
        IEnumerable<KeyValuePair<string, string>>? parameters, IEnumerable<CommunicationResourceIdentity> resources)
    {
        DeviceId = ValidateIdentity(deviceId, 128, nameof(deviceId));
        DisplayName = ValidateIdentity(displayName, 256, nameof(displayName));
        CapabilityId = ValidateIdentity(capabilityId, 256, nameof(capabilityId));
        ArgumentNullException.ThrowIfNull(resources);
        var resourceCopy = new HashSet<CommunicationResourceIdentity>();
        foreach (var item in resources)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (resourceCopy.Count == 16 || !resourceCopy.Add(item))
                throw new ArgumentException("Resource identities must be unique and at most 16 per device.", nameof(resources));
        }
        Resources = Array.AsReadOnly(resourceCopy.ToArray());
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        long size = 0;
        if (parameters is not null)
            foreach (var pair in parameters)
            {
                if (copy.Count == 64) throw new ArgumentException("Device parameter count exceeded.", nameof(parameters));
                ValidateIdentity(pair.Key, 128, nameof(parameters));
                ArgumentNullException.ThrowIfNull(pair.Value);
                // No parameter values are echoed, even in an invalid-configuration exception.
                size += (long)ByteCount(pair.Key) + ByteCount(pair.Value);
                if (size > 65_536) throw new ArgumentException("Device parameter byte budget exceeded.", nameof(parameters));
                if (!copy.TryAdd(pair.Key, pair.Value)) throw new ArgumentException("Duplicate parameter name.", nameof(parameters));
            }
        Parameters = new ReadOnlyDictionary<string, string>(copy);
    }

    public string DeviceId { get; }
    public string DisplayName { get; }
    public string CapabilityId { get; }
    public CommunicationResourceIdentity? Resource => Resources.FirstOrDefault();
    public IReadOnlyList<CommunicationResourceIdentity> Resources { get; }
    public IReadOnlyDictionary<string, string> Parameters { get; }

    internal static string ValidateIdentity(string value, int maximumLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (value.Length > maximumLength || value.Trim() != value || value.Any(char.IsControl))
            throw new ArgumentException("Identity must be trimmed and within its length budget, without control characters.", parameterName);
        _ = ByteCount(value);
        return value;
    }

    private static int ByteCount(string value)
    {
        try { return StrictUtf8.GetByteCount(value); }
        catch (EncoderFallbackException error)
        { throw new ArgumentException("Configuration must contain valid Unicode.", error); }
    }
}
