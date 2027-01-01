// ============================================================================
// 文件名称 / File Name   : CommunicationPollingPhase.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-01
// 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
// 功能说明 / Description : 按宿主的单调时钟分配同周期设备的轮询时刻。
//                          Stagger devices with equal poll periods using the host's monotonic clock.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-01
// 核心职责 / Core Duty   : 给定时器计算首次到期时间，后续保持设备配置的周期。
//                          Calculate the first timer deadline and preserve the configured period thereafter.
// 关键约束 / Constraints : 首读立即执行。独立会话和单设备组不补偿相位。
//                          Read immediately at startup. Leave standalone sessions and single-device groups unshifted.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 同一宿主内，一个轮询计划在首个周期内分到的时段。重连沿用原时段。
/// <para>A device's slot in a host's polling schedule. Reconnects retain the slot.</para>
/// </summary>
/// <param name="Epoch">宿主启动时间戳。 / Monotonic timestamp at host startup.</param>
/// <param name="Window">错峰窗口，零表示不调整。 / Stagger window, or zero to keep the original timing.</param>
/// <param name="Offset">设备在窗口中的偏移。 / Device offset within the window.</param>
internal readonly record struct CommunicationPollingPhase(long Epoch, TimeSpan Window, TimeSpan Offset)
{
    /// <summary>
    /// 每组按设备标识排序，分配时段与连接完成的先后无关。
    /// <para>Assign slots by ordinal identifier within a period group, independently of connection order.</para>
    /// </summary>
    /// <param name="plans">宿主的全部轮询计划。 / All polling plans for this host.</param>
    /// <param name="epoch">建立计划时的单调时间戳。 / Monotonic timestamp used as the common origin.</param>
    /// <returns>需要错峰的设备和时段。 / Devices that share a period and their assigned slots.</returns>
    internal static IEnumerable<(string DeviceId, CommunicationPollingPhase Phase)> Assign(
        IEnumerable<CommunicationPollingDefinition> plans, long epoch)
    {
        foreach (var group in plans.GroupBy(plan => plan.Options.Interval))
        {
            var count = group.Count();
            if (count < 2) continue;

            // [AI-Note] 长周期仪表只在前 100 ms 内错峰，避免首读后额外等待一个完整长周期。
            // [AI-Note] Cap the offset window at 100 ms so a slow meter never waits another full long period.
            var width = Math.Min(group.Key.Ticks, TimeSpan.TicksPerMillisecond * 100);
            var index = 0;
            foreach (var plan in group.OrderBy(plan => plan.DeviceId, StringComparer.Ordinal))
            {
                var offset = TimeSpan.FromTicks(width * index++ / count);
                yield return (plan.DeviceId, new(epoch, TimeSpan.FromTicks(width), offset));
            }
        }
    }

    /// <summary>
    /// 首读不等待。定时器在至少一个周期后，到达分配的时段才触发第二次读取。
    /// <para>The first read is immediate. Schedule the second at its slot after at least one period.</para>
    /// </summary>
    /// <param name="clock">建立计划时使用的同一时钟。 / Clock that supplied the original timestamp.</param>
    /// <param name="interval">固定轮询周期。 / Configured polling period.</param>
    /// <returns>从启动计时器到首次触发的时长。 / Initial due time relative to timer creation.</returns>
    internal TimeSpan FirstTick(TimeProvider clock, TimeSpan interval)
    {
        if (Window == TimeSpan.Zero) return interval;
        var elapsed = clock.GetElapsedTime(Epoch).Ticks % Window.Ticks;
        var adjustment = (Offset.Ticks - elapsed + Window.Ticks) % Window.Ticks;
        return interval + TimeSpan.FromTicks(adjustment);
    }
}
