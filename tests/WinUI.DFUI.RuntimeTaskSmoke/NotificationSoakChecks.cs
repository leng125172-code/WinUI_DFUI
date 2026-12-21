// ============================================================================
// 文件名称 / File Name   : NotificationSoakChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.RuntimeTaskSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 NotificationSoak 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for NotificationSoak.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对通知分发与显示。
//                          Checks notification delivery and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;

internal static class NotificationSoakChecks
{
    internal static async Task RunAsync(IDfuiNotificationService service, IDfuiDispatcher dispatcher)
    {
        const string windowId = "notification-soak";
        using var window = service.AttachWindow(windowId, dispatcher);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var payloads = new List<WeakReference>();
        int peak = 0;
        for (int batch = 0; batch < 160; batch++)
        {
            AddBatch(service, windowId, payloads);
            while (true)
            {
                var snapshots = window.GetSnapshots();
                peak = Math.Max(peak, snapshots.Count);
                if (snapshots.Count > 96 || snapshots.Count(x => x.State == DfuiNotificationState.Visible) > 16 ||
                    snapshots.Count(x => x.State == DfuiNotificationState.Queued) > 48 || snapshots.Count(x => !x.IsOpen) > 32)
                    throw new InvalidOperationException($"Notification package collection exceeded its bound in batch {batch}.");
                if (snapshots.All(x => !x.IsOpen)) break;
                await Task.Delay(2, timeout.Token);
            }
        }
        var history = window.GetSnapshots();
        if (history.Count != 32 || history.Any(x => x.State != DfuiNotificationState.Expired || x.ActionAvailable))
            throw new InvalidOperationException("Notification package retained open requests after expiry.");
        for (int attempt = 0; attempt < 5; attempt++)
        {
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            if (payloads.All(x => !x.IsAlive)) break;
            await Task.Delay(20, timeout.Token);
        }
        int retained = payloads.Count(x => x.IsAlive);
        if (payloads.Count != 10_240 || retained != 0)
            throw new InvalidOperationException($"Notification package payloads accepted={payloads.Count}; retained={retained}.");
        GC.KeepAlive(service);
        Console.WriteLine($"PASS notification soak package: accepted={payloads.Count}; peakEntries={peak}; bound=96; retainedPayloads={retained}");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AddBatch(IDfuiNotificationService service, string windowId, List<WeakReference> payloads)
    {
        for (int item = 0; item < 64; item++)
        {
            var payload = new byte[2048];
            var result = service.Show(new()
            {
                Title = "Package expiry soak", Duration = TimeSpan.FromMilliseconds(10), ActionLabel = "unused action",
                Action = _ => { GC.KeepAlive(payload); return Task.CompletedTask; }
            }, windowId);
            if (result.Status != DfuiNotificationStatus.Accepted || result.NotificationId is null)
                throw new InvalidOperationException("Notification package unexpectedly rejected an in-bound request.");
            payloads.Add(new WeakReference(payload));
        }
    }
}
