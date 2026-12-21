// ============================================================================
// 文件名称 / File Name   : DfuiPreferencesConfiguration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWritableOptions.cs 拆分 / Extracted from DfuiWritableOptions.cs
// 功能说明 / Description : 为 DfuiWritableOptions 提供 Build, SetSnapshot, AddJson 操作，调用范围由 DfuiPreferencesConfiguration 限定。
//                          Provides Build, SetSnapshot, AddJson operations for DfuiWritableOptions through DfuiPreferencesConfiguration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 WritableOptions 的数据边界。
//                          Coordinates data exchanged with WritableOptions in Storage.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiPreferencesConfiguration : ConfigurationProvider, IConfigurationSource
{
    /// <summary>
    /// 为 DfuiPreferencesConfiguration 约定 Build 的调用边界，依据表格列与行数据的当前状态处理。
    /// <para>Defines the build operation for table columns and rows within DfuiPreferencesConfiguration.</para>
    /// </summary>
    /// <param name="builder">传给 Build 的 IConfigurationBuilder 输入。 / IConfigurationBuilder input to Build.</param>
    /// <returns>供调用方继续处理的 IConfigurationProvider 结果。 / IConfigurationProvider result for the caller of build.</returns>
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    /// <summary>
    /// DfuiPreferencesConfiguration 处理 Set Snapshot 时使用 foreach，结果受本次调用上下文约束。
    /// <para>Uses foreach in the DfuiPreferencesConfiguration path for set snapshot.</para>
    /// </summary>
    /// <param name="snapshot">传给 SetSnapshot 的 DfuiAppSettingsSnapshot 输入。 / DfuiAppSettingsSnapshot input to SetSnapshot.</param>
    /// <returns>满足 SetSnapshot 判定条件时为真。 / True when the set snapshot condition holds.</returns>
    public bool SetSnapshot(DfuiAppSettingsSnapshot snapshot)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in snapshot.CustomSections)
        {
            if (IsApplicationSection(entry.Key))
                AddJson(values, entry.Key, entry.Value);
        }

        if (values.Count == Data.Count && values.All(pair => Data.TryGetValue(pair.Key, out var previous) && pair.Value == previous))
            return false;
        Data = values;
        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    /// 为 DfuiPreferencesConfiguration 约定 Set 的调用边界，依据表格列与行数据的当前状态处理。
    /// <para>Defines the set operation for table columns and rows within DfuiPreferencesConfiguration.</para>
    /// </remarks>
    public override void Set(string key, string? value)
    {
        var updated = new Dictionary<string, string?>(Data, StringComparer.OrdinalIgnoreCase) { [key] = value };
        Data = updated;
    }

    /// <summary>
    /// DfuiPreferencesConfiguration 处理 Notify Changed 时使用 OnReload，结果受本次调用上下文约束。
    /// <para>Uses OnReload in the DfuiPreferencesConfiguration path for notify changed.</para>
    /// </summary>
    public void NotifyChanged() => OnReload();

    /// <summary>
    /// DfuiPreferencesConfiguration 处理 Is Application Section 时使用 IsNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrWhiteSpace in the DfuiPreferencesConfiguration path for is application section.</para>
    /// </summary>
    /// <param name="section">传给 IsNullOrWhiteSpace 的 string 输入。 / string input to IsNullOrWhiteSpace.</param>
    /// <returns>满足 IsApplicationSection 判定条件时为真。 / True when the is application section condition holds.</returns>
    public static bool IsApplicationSection(string section)
    {
        return !string.IsNullOrWhiteSpace(section) && !section.Contains(ConfigurationPath.KeyDelimiter) &&
            !section.Equals("Dfui", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiAuth", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiStorage", StringComparison.OrdinalIgnoreCase) &&
            !section.Equals("DfuiLogging", StringComparison.OrdinalIgnoreCase);
    }

    internal static void AddJson(Dictionary<string, string?> values, string? prefix, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var member in value.EnumerateObject())
                    AddJson(values, Join(prefix, member.Name), member.Value);
                break;
            case JsonValueKind.Array:
                int index = 0;
                foreach (var member in value.EnumerateArray())
                    AddJson(values, Join(prefix, (index++).ToString(System.Globalization.CultureInfo.InvariantCulture)), member);
                break;
            default:
                if (prefix is not null)
                    values[prefix] = value.ValueKind == JsonValueKind.Null ? null : value.ToString();
                break;
        }
    }

    private static string Join(string? prefix, string member) =>
        prefix is null ? member : ConfigurationPath.Combine(prefix, member);
}
