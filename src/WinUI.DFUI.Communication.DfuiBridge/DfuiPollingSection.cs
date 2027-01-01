// ============================================================================
// 文件名称 / File Name   : DfuiPollingSection.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-02
// 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
// 功能说明 / Description : 读写 DFUI 工作台的设备采集时限配置节。
//                          Read and write the workbench polling settings section.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-02
// 核心职责 / Core Duty   : 逐项核对版本、字段、设备标识和采集时限，按设备标识排序保存。
//                          Validate version, fields, device IDs and timing. Write entries in device ID order.
// 关键约束 / Constraints : 节缺失才沿用默认设置，不用当前模型覆盖不认识的版本或字段。
//                          Use defaults only for absent entries. Never overwrite an unknown version or field.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Buffers;
using System.Text;
using System.Text.Json;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 处理采集时限的局部版本，保留应用对根配置迁移顺序的控制。
/// <para>Version the polling section independently so the application owns root migration order.</para>
/// </summary>
internal static class DfuiPollingSection
{
    /// <summary>
    /// 工作台自定义节名。
    /// <para>Workbench custom section key.</para>
    /// </summary>
    internal const string Name = "DfuiCommunicationPolling";

    private const int Version = 1;
    private const int MaximumDevices = 4096;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    /// 沿用轮询定义的设备标识限制。
    /// <para>Match device identity restrictions in the polling definition.</para>
    /// </summary>
    /// <param name="deviceId">待校验标识。 / ID to validate.</param>
    /// <exception cref="ArgumentException">标识不可用于轮询。 / Unusable polling device ID.</exception>
    internal static void CheckDeviceId(string deviceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid polling device identity.", nameof(deviceId));
        try { _ = StrictUtf8.GetByteCount(deviceId); }
        catch (EncoderFallbackException)
        {
            throw new ArgumentException("Invalid polling device identity.", nameof(deviceId));
        }
    }

    /// <summary>
    /// 读取完整配置节，拒绝重复项、非整型时限或不支持的字段。
    /// <para>Read the entire section, rejecting duplicates, fractional tick values and unsupported fields.</para>
    /// </summary>
    /// <param name="sections">工作台自定义配置节。 / Workbench custom sections.</param>
    /// <returns>按设备标识精确匹配的时限表。 / Timing table keyed by exact device ID.</returns>
    /// <exception cref="InvalidDataException">不能无损读取当前配置节。 / The section cannot be read without loss.</exception>
    internal static Dictionary<string, CommunicationPollingOptions> Read(IReadOnlyDictionary<string, JsonElement> sections)
    {
        var devices = new Dictionary<string, CommunicationPollingOptions>(StringComparer.Ordinal);
        if (!sections.TryGetValue(Name, out var section)) return devices;

        try
        {
            // [AI-Note] 逐项计数且要求每个字段存在，避免重复键的最后一个值覆盖前值。
            // [AI-Note] Require every field and the exact count so duplicate names cannot silently win.
            if (section.EnumerateObject().Count() != 2 ||
                !section.TryGetProperty("version", out var version) || version.GetInt32() != Version ||
                !section.TryGetProperty("devices", out var entries) || entries.GetArrayLength() > MaximumDevices)
                throw InvalidSection();

            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.EnumerateObject().Count() != 3 ||
                    !entry.TryGetProperty("deviceId", out var identity) || identity.GetString() is not { } deviceId ||
                    !entry.TryGetProperty("intervalTicks", out var interval) ||
                    !entry.TryGetProperty("readTimeoutTicks", out var timeout))
                    throw InvalidSection();

                CheckDeviceId(deviceId);
                var options = new CommunicationPollingOptions(TimeSpan.FromTicks(interval.GetInt64()),
                    TimeSpan.FromTicks(timeout.GetInt64()));
                if (!devices.TryAdd(deviceId, options)) throw InvalidSection();
            }
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            // [AI-Note] 错误记录不应包含用户输入的键值、点位或连接信息。
            // [AI-Note] Keep input keys, point data and connection details out of error records.
            throw InvalidSection();
        }

        return devices;
    }

    /// <summary>
    /// 按原始时间刻度序列化，返回独立于写入缓冲区的 JSON 副本。
    /// <para>Serialize exact ticks and return a JSON copy independent of the write buffer.</para>
    /// </summary>
    /// <param name="devices">已校验标识和时限。 / Validated identities and options.</param>
    /// <returns>可保存在自定义配置节中的 JSON。 / JSON for the custom settings section.</returns>
    /// <exception cref="InvalidDataException">设备数超过宿主硬上限。 / The Host device limit was exceeded.</exception>
    internal static JsonElement Encode(Dictionary<string, CommunicationPollingOptions> devices)
    {
        if (devices.Count > MaximumDevices) throw InvalidSection();
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", Version);
            writer.WriteStartArray("devices");
            foreach (var (id, options) in devices.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("deviceId", id);
                writer.WriteNumber("intervalTicks", options.Interval.Ticks);
                writer.WriteNumber("readTimeoutTicks", options.ReadTimeout.Ticks);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        using var document = JsonDocument.Parse(buffer.WrittenMemory);
        return document.RootElement.Clone();
    }

    /// <summary>
    /// 生成不含输入值的配置错误。
    /// <para>Create a configuration error without input values.</para>
    /// </summary>
    /// <returns>配置存储可识别的异常。 / Exception identifying malformed configuration.</returns>
    private static InvalidDataException InvalidSection() =>
        new("Invalid or unsupported DFUI communication polling preferences.");
}
