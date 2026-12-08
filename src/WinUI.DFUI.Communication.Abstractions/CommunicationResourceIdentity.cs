using System.Globalization;
using System.Net;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>Explicit resource identity, not a credential-bearing URI. No DNS or device IO occurs.
/// DNS aliases, wildcard listener overlap, Unix symlinks and SDK-specific aliases require adapters.</summary>
public sealed record CommunicationResourceIdentity
{
    private CommunicationResourceIdentity(string kind, string address) { Kind = kind; Address = address; }
    public string Kind { get; }
    public string Address { get; }
    public static CommunicationResourceIdentity TcpClient(string host, int port) => Network("tcp-client", host, port);
    public static CommunicationResourceIdentity TcpListener(string host, int port) => Network("tcp-listener", host, port);
    public static CommunicationResourceIdentity UdpClient(string host, int port) => Network("udp-client", host, port);
    public static CommunicationResourceIdentity UdpListener(string host, int port) => Network("udp-listener", host, port);

    public static CommunicationResourceIdentity SerialPort(string name)
    {
        CommunicationDeviceDefinition.ValidateIdentity(name, 256, nameof(name));
        var value = name.StartsWith(@"\\.\", StringComparison.Ordinal) ? name[4..] : name;
        if (value.StartsWith("COM", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(value.AsSpan(3), NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535)
            return new("serial", "COM" + port.ToString(CultureInfo.InvariantCulture));
        if (name.Length > 5 && name.StartsWith("/dev/", StringComparison.Ordinal) && !name.Split('/').Skip(1).Any(p => p is "." or ".." or ""))
            return new("serial", name);
        throw new ArgumentException("A canonical COM port or /dev device path is required.", nameof(name));
    }

    /// <summary>Adapter-defined canonical identity, for memory fixtures or SDK transports.</summary>
    public static CommunicationResourceIdentity Named(string family, string canonicalName)
    {
        CommunicationDeviceDefinition.ValidateIdentity(family, 64, nameof(family));
        CommunicationDeviceDefinition.ValidateIdentity(canonicalName, 256, nameof(canonicalName));
        if (!family.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            throw new ArgumentException("Resource family must be an ASCII identifier.", nameof(family));
        return new("named:" + family.ToLowerInvariant(), canonicalName);
    }

    private static CommunicationResourceIdentity Network(string kind, string host, int port)
    {
        CommunicationDeviceDefinition.ValidateIdentity(host, 256, nameof(host));
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        var value = host.StartsWith('[') && host.EndsWith(']') ? host[1..^1] : host;
        string canonical;
        if (IPAddress.TryParse(value, out var address))
            canonical = (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
        else
        {
            if (value.IndexOfAny(['/', '\\', '@', ':', '?', '#']) >= 0)
                throw new ArgumentException("Host must not contain URI credentials or paths.", nameof(host));
            try { canonical = new IdnMapping().GetAscii(value.TrimEnd('.')).ToLowerInvariant(); }
            catch (ArgumentException) { throw new ArgumentException("Invalid network host.", nameof(host)); }
            if (Uri.CheckHostName(canonical) != UriHostNameType.Dns)
                throw new ArgumentException("Invalid network host.", nameof(host));
        }
        return new(kind, canonical + "|" + port.ToString(CultureInfo.InvariantCulture));
    }
}
