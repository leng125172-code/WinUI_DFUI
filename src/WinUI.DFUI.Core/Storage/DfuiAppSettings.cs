// ============================================================================
// 文件名称 / File Name   : DfuiAppSettings.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiConfigStore.cs 拆分 / Extracted from IDfuiConfigStore.cs
// 功能说明 / Description : 处理 ConfigStore 中的配置载入和保存。
//                          Persisted framework &amp; application preferences stored atomically in JSON.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 ConfigStore 的数据边界。
//                          Coordinates data exchanged with ConfigStore in Storage.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 ConfigStore 中的配置载入和保存。
/// <para>Persisted framework &amp; application preferences stored atomically in JSON.</para>
/// </summary>
public sealed class DfuiAppSettings
{
    /// <summary>
    /// 决定读取持久化数据时需要依次执行哪些迁移。
    /// <para>Stored format version used to select migration steps.</para>
    /// </summary>
    public int SchemaVersion { get; set; } = 1;
    /// <summary>
    /// 保存的主题偏好，跟随系统时实际颜色随系统设置变化。
    /// <para>Saved theme preference. System mode follows operating system changes.</para>
    /// </summary>
    public DfuiThemeMode ThemeMode { get; set; } = DfuiThemeMode.Light;
    /// <summary>
    /// 保存的十六进制强调色，应用主题前解析。
    /// <para>Hexadecimal accent color parsed when applying the theme.</para>
    /// </summary>
    public string AccentColorHex { get; set; } = "#FFFFF044";
    /// <summary>
    /// 供 DfuiAppSettings 在处理 Is Navigation Rail Pinned 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is navigation rail pinned in DfuiAppSettings. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsNavigationRailPinned { get; set; }
    /// <summary>
    /// 上一次登录的账号提示，不能作为本次身份验证依据。
    /// <para>Last account hint, which conveys no authentication state.</para>
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LastSignedInAccount { get; set; }
    /// <summary>
    /// 保留扩展配置，读写时避免丢弃当前版本未识别的字段。
    /// <para>Extension data retained across reads and writes for forward compatibility.</para>
    /// </summary>
    public Dictionary<string, JsonElement> CustomSections { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 保留扩展配置，读写时避免丢弃当前版本未识别的字段。
    /// <para>Extension data retained across reads and writes for forward compatibility.</para>
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalProperties { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    internal DfuiAppSettingsSnapshot ToSnapshot() => new(
        SchemaVersion, ThemeMode, AccentColorHex, IsNavigationRailPinned, LastSignedInAccount,
        Freeze(CustomSections), Freeze(AdditionalProperties));

    private static ImmutableDictionary<string, JsonElement> Freeze(Dictionary<string, JsonElement>? source)
    {
        var target = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (source is not null)
            foreach (var entry in source)
                target[entry.Key] = entry.Value.Clone();
        return target.ToImmutable();
    }

    /// <summary>
    /// DfuiAppSettings 处理 Parse Accent Color 时使用 TryParseHex，结果受本次调用上下文约束。
    /// <para>Uses TryParseHex in the DfuiAppSettings path for parse accent color.</para>
    /// </summary>
    /// <param name="fallback">传给 ParseAccentColor 的 Color 输入。 / Color input to ParseAccentColor.</param>
    /// <returns>供调用方继续处理的 Color 结果。 / Color result for the caller of parse accent color.</returns>
    public Color ParseAccentColor(Color fallback) => TryParseHex(AccentColorHex, out var color) ? color : fallback;

    /// <summary>
    /// 为 DfuiAppSettings 约定 To Hex 的调用边界，依据配置载入和保存的当前状态处理。
    /// <para>Defines the to hex operation for configuration handling within DfuiAppSettings.</para>
    /// </summary>
    /// <param name="color">传给 ToHex 的 Color 输入。 / Color input to ToHex.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of to hex.</returns>
    public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>
    /// 尝试在 DfuiAppSettings 中执行 Parse Hex，调用方须检查返回结果再推进状态。
    /// <para>Attempts to parse hex in DfuiAppSettings. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="hex">传给 IsNullOrWhiteSpace 的 string? 输入。 / string? input to IsNullOrWhiteSpace.</param>
    /// <param name="color">传给 TryParseHex 的 Color 输入。 / Color input to TryParseHex.</param>
    /// <returns>满足 TryParseHex 判定条件时为真。 / True when the try parse hex condition holds.</returns>
    public static bool TryParseHex(string? hex, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
            return false;
        string raw = hex.Trim().TrimStart('#');
        if (raw.Length == 6)
            raw = "FF" + raw;
        if (raw.Length != 8 || !uint.TryParse(raw, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint argb))
            return false;
        color = Color.FromArgb(
            (byte)((argb >> 24) & 0xFF),
            (byte)((argb >> 16) & 0xFF),
            (byte)((argb >> 8) & 0xFF),
            (byte)(argb & 0xFF));
        return true;
    }
}
