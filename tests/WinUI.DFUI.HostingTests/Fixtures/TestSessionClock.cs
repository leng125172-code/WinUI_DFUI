// ============================================================================
// 文件名称 / File Name   : TestSessionClock.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 GetTimestamp, CreateTimer, Advance 操作，调用范围由 TestSessionClock 限定。
//                          Provides GetTimestamp, CreateTimer, Advance operations for HostingTests through TestSessionClock.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 通过独立用例核对宿主服务与生命周期。
//                          Checks host service lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;


namespace WinUI.DFUI.HostingTests;

sealed class TestSessionClock : TimeProvider
{
    private long _timestamp;
    private ManualTimer? _timer;
    /// <inheritdoc />
    /// <remarks>
    /// 由当前实例的 <c>TimeSpan.TicksPerSecond</c> 计算，读取时以 TestSessionClock 的状态为准。
    /// <para>Derived from <c>TimeSpan.TicksPerSecond</c> in the current TestSessionClock context.</para>
    /// </remarks>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    /// <inheritdoc />
    /// <remarks>
    /// 在 TestSessionClock 中核对 Get Timestamp 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the get timestamp scenario in TestSessionClock within the supplied test conditions.</para>
    /// </remarks>
    public override long GetTimestamp() => _timestamp;

    /// <inheritdoc />
    /// <remarks>
    /// 在 TestSessionClock 中核对 Create Timer 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the create timer scenario in TestSessionClock within the supplied test conditions.</para>
    /// </remarks>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _timer = new ManualTimer(this, callback, state);
        _timer.Change(dueTime, period);
        return _timer;
    }

    /// <summary>
    /// 在 TestSessionClock 中核对 Advance 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the advance scenario in TestSessionClock within the supplied test conditions.</para>
    /// </summary>
    /// <param name="elapsed">本次处理的 elapsed 字节区间，不得超出可用长度。 / Byte range for elapsed, bounded by the available length.</param>
    /// <param name="fireTimers">传给 Advance 的 bool 输入。省略时为 <c>true</c>。 / bool input to Advance. Defaults to <c>true</c>.</param>
    public void Advance(TimeSpan elapsed, bool fireTimers = true)
    {
        _timestamp += elapsed.Ticks;
        if (fireTimers)
            _timer?.FireIfDue();
    }

    private sealed class ManualTimer(TestSessionClock clock, TimerCallback callback, object? state) : ITimer
    {
        private long? _deadline;

        /// <summary>
        /// 在 ManualTimer 中核对 Change 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the change scenario in ManualTimer within the supplied test conditions.</para>
        /// </summary>
        /// <param name="dueTime">本次处理的 dueTime 字节区间，不得超出可用长度。 / Byte range for due time, bounded by the available length.</param>
        /// <param name="period">本次处理的 period 字节区间，不得超出可用长度。 / Byte range for period, bounded by the available length.</param>
        /// <returns>满足 Change 判定条件时为真。 / True when the change condition holds.</returns>
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _deadline = dueTime == Timeout.InfiniteTimeSpan ? null : clock.GetTimestamp() + dueTime.Ticks;
            return true;
        }

        /// <summary>
        /// 在 ManualTimer 中核对 Fire If Due 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the fire if due scenario in ManualTimer within the supplied test conditions.</para>
        /// </summary>
        public void FireIfDue()
        {
            if (_deadline is not { } deadline || clock.GetTimestamp() < deadline)
                return;
            _deadline = null;
            callback(state);
        }

        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() => _deadline = null;

        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
