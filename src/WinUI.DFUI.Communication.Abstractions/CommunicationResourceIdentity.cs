// ============================================================================
// 文件名称 / File Name   : CommunicationResourceIdentity.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 将传输资源转换为宿主可比较的租约标识。
//                          Normalizes transport resources into comparable lease identities.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分监听端和客户端，规范化地址、端口及资源族。
//                          Distinguishes listeners from clients and normalizes addresses, ports and resource families.
// 关键约束 / Constraints : 不执行 DNS 查询，不打开设备，不接收含凭据的 URI。
//                          No DNS queries, device opens or credential-bearing URIs.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Globalization;
using System.Net;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 资源标识只按规范文本比较。DNS 别名、通配监听冲突、符号链接及 SDK 别名须由驱动另行处理。
/// <para>Identities compare canonical text only. Adapters handle DNS aliases, wildcard binding conflicts, symlinks and SDK aliases.</para>
/// </summary>
public sealed record CommunicationResourceIdentity
{
    private CommunicationResourceIdentity(string kind, string address) { Kind = kind; Address = address; }
    /// <summary>
    /// 区分同地址的传输角色或具名资源族。
    /// <para>Separates transport roles or named families sharing an address.</para>
    /// </summary>
    public string Kind { get; }
    /// <summary>
    /// 用于租约匹配的地址，不能作为含连接凭据的配置串。
    /// <para>Canonical lease address that must not contain connection credentials.</para>
    /// </summary>
    public string Address { get; }
    /// <summary>
    /// 规范化TCP 主动连接的远端地址和端口，供宿主比较资源占用。
    /// <para>Normalizes the remote TCP peer address and port for lease comparisons.</para>
    /// </summary>
    /// <param name="host">IP 地址或 DNS 名称，最长 256 个字符，禁止包含凭据或路径。 / IP address or DNS name up to 256 characters without credentials or paths.</param>
    /// <param name="port">端口号 1～65535。 / Port number from 1 to 65535.</param>
    /// <returns>包含传输角色的规范标识，不打开套接字。 / Canonical role-specific identity without opening a socket.</returns>
    /// <exception cref="ArgumentNullException">主机名为空引用。 / The host is null.</exception>
    /// <exception cref="ArgumentException">主机文本不符合地址要求。 / The host text is not a valid address.</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口越界。 / The port is outside the allowed range.</exception>
    public static CommunicationResourceIdentity TcpClient(string host, int port) => Network("tcp-client", host, port);
    /// <summary>
    /// 规范化TCP 监听的本地地址和端口，供宿主比较资源占用。
    /// <para>Normalizes the local TCP listener address and port for lease comparisons.</para>
    /// </summary>
    /// <param name="host">IP 地址或 DNS 名称，最长 256 个字符，禁止包含凭据或路径。 / IP address or DNS name up to 256 characters without credentials or paths.</param>
    /// <param name="port">端口号 1～65535。 / Port number from 1 to 65535.</param>
    /// <returns>包含传输角色的规范标识，不打开套接字。 / Canonical role-specific identity without opening a socket.</returns>
    /// <exception cref="ArgumentNullException">主机名为空引用。 / The host is null.</exception>
    /// <exception cref="ArgumentException">主机文本不符合地址要求。 / The host text is not a valid address.</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口越界。 / The port is outside the allowed range.</exception>
    public static CommunicationResourceIdentity TcpListener(string host, int port) => Network("tcp-listener", host, port);
    /// <summary>
    /// 规范化UDP 客户端的目标地址和端口，供宿主比较资源占用。
    /// <para>Normalizes the UDP destination address and port for lease comparisons.</para>
    /// </summary>
    /// <param name="host">IP 地址或 DNS 名称，最长 256 个字符，禁止包含凭据或路径。 / IP address or DNS name up to 256 characters without credentials or paths.</param>
    /// <param name="port">端口号 1～65535。 / Port number from 1 to 65535.</param>
    /// <returns>包含传输角色的规范标识，不打开套接字。 / Canonical role-specific identity without opening a socket.</returns>
    /// <exception cref="ArgumentNullException">主机名为空引用。 / The host is null.</exception>
    /// <exception cref="ArgumentException">主机文本不符合地址要求。 / The host text is not a valid address.</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口越界。 / The port is outside the allowed range.</exception>
    public static CommunicationResourceIdentity UdpClient(string host, int port) => Network("udp-client", host, port);
    /// <summary>
    /// 规范化UDP 接收端的本地地址和端口，供宿主比较资源占用。
    /// <para>Normalizes the local UDP receiver address and port for lease comparisons.</para>
    /// </summary>
    /// <param name="host">IP 地址或 DNS 名称，最长 256 个字符，禁止包含凭据或路径。 / IP address or DNS name up to 256 characters without credentials or paths.</param>
    /// <param name="port">端口号 1～65535。 / Port number from 1 to 65535.</param>
    /// <returns>包含传输角色的规范标识，不打开套接字。 / Canonical role-specific identity without opening a socket.</returns>
    /// <exception cref="ArgumentNullException">主机名为空引用。 / The host is null.</exception>
    /// <exception cref="ArgumentException">主机文本不符合地址要求。 / The host text is not a valid address.</exception>
    /// <exception cref="ArgumentOutOfRangeException">端口越界。 / The port is outside the allowed range.</exception>
    public static CommunicationResourceIdentity UdpListener(string host, int port) => Network("udp-listener", host, port);

    /// <summary>
    /// 统一 Windows 串口编号，保留合法的 Unix 设备路径。
    /// <para>Normalizes Windows port numbers and preserves valid Unix device paths.</para>
    /// </summary>
    /// <param name="name">COM1 至 COM65535 或 /dev/ 下的设备路径，最长 256 个字符。 / COM1 through COM65535 or a device path under /dev/ up to 256 characters.</param>
    /// <returns>不检查设备是否存在的串口资源标识。 / A serial identity without probing for the device.</returns>
    /// <exception cref="ArgumentNullException">端口名为空引用。 / The port name is null.</exception>
    /// <exception cref="ArgumentException">端口号无效，或路径包含空段、当前目录或上级目录。 / Invalid port or path with an empty, current or parent segment.</exception>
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

    /// <summary>
    /// 为内存测试端或 SDK 自定义传输建立独立资源族。
    /// <para>Creates a distinct family for in-memory fixtures or custom SDK transports.</para>
    /// </summary>
    /// <param name="family">最长 64 个 ASCII 字母、数字、短横线或下划线。 / Up to 64 ASCII letters, digits, hyphens or underscores.</param>
    /// <param name="canonicalName">由驱动规范化的资源名，最长 256 个字符。 / Adapter-normalized resource name up to 256 characters.</param>
    /// <returns>资源族转小写且保留名称大小写的标识。 / Identity with a lowercase family and case-preserved name.</returns>
    /// <exception cref="ArgumentNullException">任一输入为空引用。 / Either input is null.</exception>
    /// <exception cref="ArgumentException">标识文本无效或资源族含禁用字符。 / Invalid identity text or unsupported family characters.</exception>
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
        // [AI-Note] 将 IPv4 映射地址归一到 IPv4，避免同一端点被重复租用。
        // [AI-Note] Normalize IPv4-mapped addresses to IPv4 so one endpoint cannot acquire separate leases.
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
