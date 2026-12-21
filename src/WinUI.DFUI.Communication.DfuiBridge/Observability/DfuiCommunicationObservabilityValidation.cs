// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilityValidation.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityBridge.cs 拆分 / Extracted from DfuiCommunicationObservabilityBridge.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityBridge 提供 Validate, ArgumentOutOfRangeException, InvalidOperationException 操作，调用范围由 DfuiCommunicationObservabilityValidation 限定。
//                          Provides Validate, ArgumentOutOfRangeException, InvalidOperationException operations for DfuiCommunicationObservabilityBridge through DfuiCommunicationObservabilityValidation.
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

internal static class DfuiCommunicationObservabilityValidation
{
    /// <summary>
    /// DfuiCommunicationObservabilityValidation 处理 Validate 时使用 Any，结果受本次调用上下文约束。
    /// <para>Uses Any in the DfuiCommunicationObservabilityValidation path for validate.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。不可为空。 / Options governing this operation. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">Validate 的输入不符合范围或格式要求。 / Invalid input range or format for Validate.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>alarmKeys.Distinct(StringComparer.Ordinal).Count() != alarmKeys.Length</c>, <c>trendKeys.Distinct(StringComparer.Ordinal).Count() != trendKeys.Length</c>。 / Rejected when a guard holds, including <c>alarmKeys.Distinct(StringComparer.Ordinal).Count() != alarmKeys.Length</c>, <c>trendKeys.Distinct(StringComparer.Ordinal).Count() != trendKeys.Length</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static void Validate(DfuiCommunicationObservabilityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.QualityDebounceObservations is < 1 or > 100 ||
            options.AvailabilityDebounceSnapshots is < 1 or > 100 ||
            options.NotificationQueueCapacity is < 1 or > 1024 ||
            options.Points.Count > 4096 || options.Devices.Count > 1024)
            throw new ArgumentOutOfRangeException(nameof(options));
        if (options.Points.Any(item => item is null) || options.Devices.Any(item => item is null) ||
            options.Points.Select(item => (item.DeviceId, item.PointId)).Distinct().Count() != options.Points.Count ||
            options.Devices.Select(item => item.DeviceId).Distinct(StringComparer.Ordinal).Count() != options.Devices.Count)
            throw new InvalidOperationException("Communication observation bindings must be unique and bounded.");
        var alarmKeys = options.Points.SelectMany(item => item.QualityAlarms.Select(alarm => alarm.Definition.Key))
            .Concat(options.Devices.SelectMany(item => new[] { item.OfflineAlarm.Key, item.TimeoutAlarm.Key })).ToArray();
        if (alarmKeys.Distinct(StringComparer.Ordinal).Count() != alarmKeys.Length)
            throw new InvalidOperationException("Communication observation alarm keys must be globally unique.");
        var trendKeys = options.Points.Where(item => item.Trend is not null).Select(item => item.Trend!.Key).ToArray();
        if (trendKeys.Distinct(StringComparer.Ordinal).Count() != trendKeys.Length)
            throw new InvalidOperationException("Communication observation trend keys must be globally unique.");
    }
}
