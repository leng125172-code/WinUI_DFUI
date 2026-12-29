// ============================================================================
// 文件名称 / File Name   : DemoCommunicationAlarmCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 定义模拟采集的三种质量告警、离线和读取超时。
//                          Define the three quality alerts, offline state and read timeout for the simulator.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 定义模拟采集的三种质量告警、离线和读取超时。
//                          Define the three quality alerts, offline state and read timeout for the simulator.
// 关键约束 / Constraints : 创建连接前解析显示文本，后台不访问界面资源。
//                          Resolve text before connecting. The polling worker never accesses UI resources.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Alarms;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 工作台与连接服务共用相同的五个告警定义。独立构造服务时使用英文标题。
/// <para>The shell and connection use the same five definitions. Standalone services use English titles.</para>
/// </summary>
internal sealed class DemoCommunicationAlarmCatalog
{
    private const string Prefix = "demo.communication.";
    private readonly Dictionary<string, DfuiAlarmDefinition> _definitions = new(StringComparer.Ordinal);

    /// <summary>
    /// 预先解析当前界面的模拟告警名称，避免后台线程读取 WinUI 语言设置。
    /// <para>Resolve simulator labels up front to keep WinUI language access out of worker threads.</para>
    /// </summary>
    /// <param name="text">界面资源查找函数。无界面测试可省略。 / Optional lookup for a localized shell.</param>
    internal DemoCommunicationAlarmCatalog(Func<string, string>? text = null)
    {
        string area = text?.Invoke("CommunicationAlarmArea") ?? "Local simulator";
        void Add(string suffix, string key, string english, DfuiAlarmSeverity severity) =>
            _definitions.Add(Prefix + suffix, new(Prefix + suffix, text?.Invoke(key) ?? english, area, severity));

        Add("temperature.uncertain", "CommunicationAlarmUncertain", "Simulated temperature reading uncertain", DfuiAlarmSeverity.Warning);
        Add("temperature.bad", "CommunicationAlarmBad", "Invalid simulated temperature reading", DfuiAlarmSeverity.Error);
        Add("temperature.stale", "CommunicationAlarmStale", "Simulated temperature reading expired", DfuiAlarmSeverity.Warning);
        Add("device.offline", "CommunicationAlarmOffline", "Local simulator offline", DfuiAlarmSeverity.Error);
        Add("device.timeout", "CommunicationAlarmTimeout", "Local simulator read timed out", DfuiAlarmSeverity.Warning);
    }

    internal IEnumerable<DfuiAlarmDefinition> Definitions => _definitions.Values;
    internal DfuiAlarmDefinition this[string suffix] => _definitions[Prefix + suffix];
    internal bool Owns(string key) => _definitions.ContainsKey(key);

    /// <summary>
    /// 只统计模拟设备的活动告警。主窗口的其他告警不计入设备页。
    /// <para>Count active simulator conditions only, excluding unrelated alarms shown by the shell.</para>
    /// </summary>
    /// <param name="snapshot">工作台告警快照。 / Current alarm snapshot from the shell.</param>
    /// <returns>五个已登记信号中的活动项数。 / Number of active signals among the five registered keys.</returns>
    internal int ActiveCount(DfuiAlarmSnapshot snapshot) =>
        snapshot.Entries.Count(item => item.IsActive && Owns(item.Definition.Key));
}
