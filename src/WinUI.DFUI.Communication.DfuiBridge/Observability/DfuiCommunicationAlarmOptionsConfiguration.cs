// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationAlarmOptionsConfiguration.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityBridge.cs 拆分 / Extracted from DfuiCommunicationObservabilityBridge.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityBridge 提供 PostConfigure, InvalidOperationException 操作，调用范围由 DfuiCommunicationAlarmOptionsConfiguration 限定。
//                          Provides PostConfigure, InvalidOperationException operations for DfuiCommunicationObservabilityBridge through DfuiCommunicationAlarmOptionsConfiguration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityBridge 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityBridge in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

internal sealed class DfuiCommunicationAlarmOptionsConfiguration(IOptions<DfuiCommunicationObservabilityOptions> bridge)
    : IPostConfigureOptions<DfuiAlarmOptions>
{
    /// <summary>
    /// DfuiCommunicationAlarmOptionsConfiguration 处理 Post Configure 时使用 Validate，结果受本次调用上下文约束。
    /// <para>Uses Validate in the DfuiCommunicationAlarmOptionsConfiguration path for post configure.</para>
    /// </summary>
    /// <param name="name">传给 PostConfigure 的 string? 输入。 / string? input to PostConfigure.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <exception cref="InvalidOperationException">当前状态无法完成 PostConfigure 所要求的操作。 / The current state prevents completion of post configure.</exception>
    public void PostConfigure(string? name, DfuiAlarmOptions options)
    {
        var value = bridge.Value;
        DfuiCommunicationObservabilityValidation.Validate(value);
        var keys = options.Definitions.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var definition in value.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition))
            .Concat(value.Devices.SelectMany(item => new[] { item.OfflineAlarm, item.TimeoutAlarm })))
        {
            if (!keys.Add(definition.Key))
                throw new InvalidOperationException("Communication observation alarm keys must be exclusive.");
            options.Definitions.Add(definition);
        }
    }
}
