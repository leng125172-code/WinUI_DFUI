using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Shortcuts;
using Windows.System;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ShortcutDialogTests
{
    private static readonly DfuiShortcutGesture Key = new(VirtualKey.F9);

    [TestMethod]
    public async Task ModalSuppressionLastsThroughCancellationAndActualPresenterClosure()
    {
        using var ui = new ShortcutTests.TestUi();
        var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiDialogs();
        using var host = services.BuildServiceProvider();
        using var shortcuts = host.GetRequiredService<IDfuiShortcutService>().AttachWindow("main", ui);
        using var scope = shortcuts.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        var presenter = new Presenter();
        using var dialogs = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", ui, presenter);
        using var cancel = new CancellationTokenSource();
        var first = dialogs.ShowAsync(new() { Title = "First" }, cancel.Token);
        var active = await presenter.Calls.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.IsTrue(active.OnUi);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
        cancel.Cancel(); await active.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Suppressed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
        active.Close.SetResult(new(DfuiDialogStatus.Dismissed));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => first).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
    }

    [TestMethod]
    public async Task PresenterFailureAlwaysReleasesSuppression()
    {
        using var ui = new ShortcutTests.TestUi();
        var services = new ServiceCollection(); services.AddDfuiShortcuts().AddDfuiDialogs();
        using var host = services.BuildServiceProvider();
        using var shortcuts = host.GetRequiredService<IDfuiShortcutService>().AttachWindow("main", ui);
        using var scope = shortcuts.CreateScope(); scope.Register(Key, _ => Task.CompletedTask);
        using var dialogs = host.GetRequiredService<IDfuiDialogService>().AttachWindow("main", ui, new Presenter { Fail = true });
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => dialogs.ShowAsync(new() { Title = "Failure" })).ConfigureAwait(false);
        Assert.AreEqual(DfuiShortcutStatus.Executed, await shortcuts.InvokeAsync(Key).ConfigureAwait(false));
    }

    private sealed class Presenter : IDfuiDialogPresenter
    {
        public bool Fail;
        public Channel<Call> Calls { get; } = Channel.CreateUnbounded<Call>();
        public async Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken token)
        {
            if (Fail) throw new InvalidOperationException("Fixture presenter failure.");
            var call = new Call { OnUi = SynchronizationContext.Current is ShortcutTests.TestUi };
            using var cancelled = token.Register(() => call.Cancelled.TrySetResult());
            Calls.Writer.TryWrite(call);
            return await call.Close.Task.ConfigureAwait(true);
        }
    }
    private sealed class Call
    {
        public bool OnUi;
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<DfuiDialogResult> Close { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
