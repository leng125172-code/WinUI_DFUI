// ============================================================================
// 文件名称 / File Name   : GallerySnapshotDispatcherTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
//                          2026-12-29 Codex 复用可选桥接中的窗口节流逻辑 / Use the window throttle in the optional bridge
// 功能说明 / Description : 验证通讯页的刷新频率和卸载边界。
//                          Check communication page refresh rates and detachment.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 检查重入、排队取消和卸载后的页面引用。
//                          Check reentrancy, cancelled dispatch and page retention.
// 关键约束 / Constraints : 使用独立测试时钟，无需真实窗口或休眠。
//                          Use an isolated clock without a window or real-time delays.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.DfuiBridge;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 验证模拟页只在已加载期间读取最新快照，不依赖 Windows 消息循环。
/// <para>Verify live snapshot reads only while the page is attached, without a Windows message loop.</para>
/// </summary>
[TestClass]
public sealed class GallerySnapshotDispatcherTests
{
    /// <summary>
    /// 回调延迟时只保留一次刷新，下一次允许刷新时间以回调实际执行时间为准。
    /// <para>Keep one delayed request and measure the next interval from the actual callback.</para>
    /// </summary>
    /// <returns>等待两次受控的窗口调度。 / Wait for two controlled dispatches.</returns>
    [TestMethod]
    public async Task DelayedDispatchReadsLatestAndCapsCallbacksAtTenHertz()
    {
        var queue = new GalleryRecordingDispatcher();
        var gate = new DfuiCommunicationSnapshotDispatcher(queue, queue);
        int latest = 0;
        var renders = new List<int>();
        gate.Attach(() => renders.Add(latest));
        var pending = gate.RequestAsync();
        Assert.IsFalse(pending.IsCompleted);
        for (int i = 1; i <= 100; i++)
        {
            latest = i;
            queue.Advance(10);
            Assert.IsTrue(gate.RequestAsync().IsCompletedSuccessfully);
        }
        Assert.AreEqual(1, queue.Requests);
        Assert.IsEmpty(renders);
        queue.RunNext();
        await pending;
        gate.Detach();
        gate.Attach(() => renders.Add(latest));
        queue.Advance(99);
        Assert.IsTrue(gate.RequestAsync().IsCompletedSuccessfully);
        Assert.AreEqual(1, queue.Requests);
        queue.Advance(1);
        latest++;
        pending = gate.RequestAsync();
        queue.RunNext();
        await pending;
        CollectionAssert.AreEqual(new[] { 100, 101 }, renders);
    }

    /// <summary>
    /// 旧队列项不得访问卸载的页面，也不能替后来挂接的页面刷新。
    /// <para>An old dispatch must not call either a detached page or its replacement.</para>
    /// </summary>
    /// <returns>等待两代刷新请求依次退出。 / Wait for both request generations to finish.</returns>
    [TestMethod]
    public async Task ReloadCannotReuseAnOldQueuedCallback()
    {
        var queue = new GalleryRecordingDispatcher();
        var gate = new DfuiCommunicationSnapshotDispatcher(queue, queue);
        int oldPage = 0, newPage = 0;
        gate.Attach(() => oldPage++);
        var old = gate.RequestAsync();
        gate.Detach();
        Assert.IsTrue(gate.RequestAsync().IsCompletedSuccessfully);
        gate.Attach(() => newPage++);
        Assert.IsTrue(gate.RequestAsync().IsCompletedSuccessfully);
        Assert.AreEqual(1, queue.Requests);
        queue.RunNext();
        await old;
        Assert.AreEqual(0, oldPage);
        Assert.AreEqual(0, newPage);
        var next = gate.RequestAsync();
        queue.RunNext();
        await next;
        Assert.AreEqual(1, newPage);
    }

    /// <summary>
    /// 窗口拒绝调度后应允许重试；即使渲染很慢，也不能同步重入。
    /// <para>Allow retry after queue rejection but prevent inline reentrancy during a slow render.</para>
    /// </summary>
    /// <returns>等待拒绝、重试和正常调度。 / Wait for rejection, retry and successful dispatch.</returns>
    [TestMethod]
    public async Task RejectedQueueReleasesSlotAndInlineDispatchCannotReenter()
    {
        var queue = new GalleryRecordingDispatcher { Inline = true, Reject = true, IsAttached = false };
        var gate = new DfuiCommunicationSnapshotDispatcher(queue, queue);
        int calls = 0;
        gate.Attach(() =>
        {
            if (++calls != 1) return;
            queue.Advance(500);
            _ = gate.RequestAsync();
        });
        await gate.RequestAsync();
        Assert.AreEqual(0, queue.Requests);
        queue.IsAttached = true;
        await gate.RequestAsync();
        Assert.AreEqual(0, calls);
        queue.Reject = false;
        await gate.RequestAsync();
        Assert.AreEqual(1, calls);
        await gate.RequestAsync();
        Assert.AreEqual(2, calls);
        Assert.AreEqual(3, queue.Requests);
    }

    /// <summary>
    /// 即使队列一直未执行，卸载后也不能通过回调保持页面存活。
    /// <para>A pending dispatch must not keep the page alive after detachment.</para>
    /// </summary>
    [TestMethod]
    public void DetachedTargetIsCollectibleWhileQueueIsBlocked()
    {
        var queue = new GalleryRecordingDispatcher();
        var gate = new DfuiCommunicationSnapshotDispatcher(queue, queue);
        var target = QueueThenDetach(gate);
        GC.Collect();
        Assert.IsFalse(target.IsAlive);
        queue.RunNext();
    }

    // [AI-Note] 单独栈帧避免 JIT 扩大局部变量生存期，干扰弱引用验证。
    // [AI-Note] Isolate locals so JIT lifetime extension cannot invalidate the weak-reference check.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference QueueThenDetach(DfuiCommunicationSnapshotDispatcher gate)
    {
        var page = new object();
        gate.Attach(() => GC.KeepAlive(page));
        _ = gate.RequestAsync();
        gate.Detach();
        return new WeakReference(page);
    }
}
