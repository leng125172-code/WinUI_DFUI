// ============================================================================
// 文件名称 / File Name   : DfuiAppSettingsSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiConfigStore.cs 拆分 / Extracted from IDfuiConfigStore.cs
// 功能说明 / Description : 处理 ConfigStore 中的配置载入和保存。
//                          Immutable, thread-safe view of one committed preferences revision.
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
/// <para>Immutable, thread-safe view of one committed preferences revision.</para>
/// </summary>
/// <param name="SchemaVersion">决定读取持久化数据时需要依次执行哪些迁移。 / Stored format version used to select migration steps.</param>
/// <param name="ThemeMode">保存的主题偏好，跟随系统时实际颜色随系统设置变化。 / Saved theme preference. System mode follows operating system changes.</param>
/// <param name="AccentColorHex">保存的十六进制强调色，应用主题前解析。 / Hexadecimal accent color parsed when applying the theme.</param>
/// <param name="IsNavigationRailPinned">决定是否为侧栏保留布局宽度，与临时展开状态分开保存。 / Whether layout reserves space for the rail independently of temporary expansion.</param>
/// <param name="LastSignedInAccount">上一次登录的账号提示，不能作为本次身份验证依据。 / Last account hint, which conveys no authentication state.</param>
/// <param name="CustomSections">保留扩展配置，读写时避免丢弃当前版本未识别的字段。 / Extension data retained across reads and writes for forward compatibility.</param>
/// <param name="AdditionalProperties">保留扩展配置，读写时避免丢弃当前版本未识别的字段。 / Extension data retained across reads and writes for forward compatibility.</param>
public sealed record DfuiAppSettingsSnapshot(
    int SchemaVersion,
    DfuiThemeMode ThemeMode,
    string AccentColorHex,
    bool IsNavigationRailPinned,
    string? LastSignedInAccount,
    ImmutableDictionary<string, JsonElement> CustomSections,
    ImmutableDictionary<string, JsonElement> AdditionalProperties)
{
    internal DfuiAppSettings ToEditable() => new()
    {
        SchemaVersion = SchemaVersion,
        ThemeMode = ThemeMode,
        AccentColorHex = AccentColorHex,
        IsNavigationRailPinned = IsNavigationRailPinned,
        LastSignedInAccount = LastSignedInAccount,
        CustomSections = new Dictionary<string, JsonElement>(CustomSections, StringComparer.OrdinalIgnoreCase),
        AdditionalProperties = new Dictionary<string, JsonElement>(AdditionalProperties, StringComparer.OrdinalIgnoreCase)
    };
}
