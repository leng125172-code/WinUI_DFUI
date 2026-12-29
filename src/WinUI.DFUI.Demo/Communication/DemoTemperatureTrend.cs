// ============================================================================
// 文件名称 / File Name   : DemoTemperatureTrend.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 仅取当前模拟会话最近十分钟内的温度趋势。
//                          Read the last ten minutes of the current simulated temperature session.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 仅取当前模拟会话最近十分钟内的温度趋势。
//                          Read the last ten minutes of the current simulated temperature session.
// 关键约束 / Constraints : 调用方持有采集锁，同一时间戳不得跨会话复用。
//                          The caller holds the observation lock. Never reuse a timestamp across sessions.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 每个会话的首个接收时间是曲线的左边界。保留坏质量样本对应的空点。
/// <para>Start a new plot at each session boundary. Preserve gaps for bad-quality readings.</para>
/// </summary>
internal sealed class DemoTemperatureTrend(IDfuiTrendStore trends)
{
    private DateTimeOffset _first;
    private DfuiTrendSnapshot? _cached;

    internal CommunicationSample? Latest { get; private set; }

    internal void Observe(CommunicationSample sample)
    {
        if (sample.PointId != DemoCommunicationConnectionService.TemperaturePoint) return;
        var next = DemoCommunicationPump.Latest(Latest, sample);
        if (next is null || ReferenceEquals(Latest, next)) return;
        if (Latest?.Session != next.Session) _first = next.ReceivedAt;
        Latest = next;
        _cached = null;
    }

    internal DfuiTrendSnapshot? Read()
    {
        if (_cached is not null || Latest is null) return _cached;
        var last = Latest.ReceivedAt;
        var from = last - _first > TimeSpan.FromMinutes(10) ? last.AddMinutes(-10) : _first;
        // [AI-Note] 趋势仓库要求区间非空。首点单独成图时，向右扩一刻度，避免读入上次会话的尾点。
        // [AI-Note] The store needs a nonempty range. Pad a single point to the right to exclude the last session.
        if (last == from && last.UtcTicks == DateTimeOffset.MaxValue.Ticks) return null;
        var to = last == from ? last.ToUniversalTime().AddTicks(1) : last;
        return _cached = trends.Read(DemoCommunicationConnectionService.TemperatureTrend, from, to);
    }
}
