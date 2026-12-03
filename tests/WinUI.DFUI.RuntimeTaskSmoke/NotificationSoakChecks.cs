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
