// ============================================================================
// 文件名称 / File Name   : PollingPreferenceMigration.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-02
// 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证应用能将自有采集周期迁入通讯配置节。
//                          Check migration of an application-owned interval into polling preferences.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-02
// 核心职责 / Core Duty   : 通过 DFUI 现有迁移回调转换测试输入，保留其他节和字段。
//                          Convert the test input with the existing DFUI migration callback and retain unrelated fields.
// 关键约束 / Constraints : 仅在测试宿主注册，不占用应用版本号，不假设旧框架曾保存通讯配置。
//                          Register in test hosts only. No global schema reservation or claim of a legacy DFUI polling format.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text.Json.Nodes;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 示例应用自行管理的设置升级，仅迁移明确提供的毫秒值。
/// <para>Test application migration for an explicitly supplied millisecond interval.</para>
/// </summary>
internal sealed class PollingPreferenceMigration : IDfuiConfigMigration
{
    /// <summary>
    /// 示例设置的起始版本。
    /// <para>Starting version in this test application.</para>
    /// </summary>
    public int FromVersion => 1;

    /// <summary>
    /// 在存储提交前转换示例应用的周期，遇到新旧项并存时拒绝覆盖。
    /// <para>Convert the test interval before commit. Do not replace an existing target section.</para>
    /// </summary>
    /// <param name="settings">存储传入的可编辑根节点。 / Editable root supplied by the store.</param>
    /// <exception cref="InvalidDataException">目标节已存在或测试输入无效。 / Conflicting target or invalid test input.</exception>
    public void Apply(JsonObject settings)
    {
        if (settings["customSections"] is not JsonObject sections ||
            sections["SampleIntervalMs"] is not { } interval) return;
        if (interval is not JsonValue value || !value.TryGetValue<int>(out int ms) || ms is < 10 or > 3_600_000 ||
            sections.Any(p => p.Key.Equals("DfuiCommunicationPolling", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Conflicting or invalid test interval.");

        // [AI-Note] 借用当前写入方法构造目标节。先校验，再删除旧项，避免出错后失去原值。
        // [AI-Note] Build the destination with the current writer. Validate before removing the old entry.
        var target = new DfuiAppSettings();
        target.SetCommunicationPolling(DemoCommunicationConnectionService.DeviceId,
            new CommunicationPollingOptions(TimeSpan.FromMilliseconds(ms), DemoCommunicationConnectionService.ReadTimeout));
        var result = target.CustomSections.Single();
        sections.Add(result.Key, JsonNode.Parse(result.Value.GetRawText()));
        sections.Remove("SampleIntervalMs");
    }
}
