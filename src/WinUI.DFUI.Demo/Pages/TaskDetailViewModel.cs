using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>Observes a retained execution only while this route is active. Snapshots recover lost task events.</summary>
public sealed class TaskDetailViewModel(IDfuiTaskService tasks, IDfuiMessageBus messages) : ObservableObject, IDfuiViewModel
{
    private IDfuiMessageScope? _scope;
    private DispatcherQueueTimer? _timer;
    private Guid _execution;
    private bool _active;
    public DfuiTaskSnapshot? Snapshot { get; private set; }
    public string ExecutionLabel => _execution == Guid.Empty ? DemoText.Get("TaskDetailInvalidId") : _execution.ToString("D");
    public string Availability => Snapshot is null ? DemoText.Get("TaskDetailUnavailable") : "";
    public Visibility RecordVisibility => Snapshot is null ? Visibility.Collapsed : Visibility.Visible;
    public Visibility MissingVisibility => Snapshot is null ? Visibility.Visible : Visibility.Collapsed;
    public string QueuedAt => Format(Snapshot?.QueuedAt);
    public string StartedAt => Format(Snapshot?.StartedAt);
    public string FinishedAt => Format(Snapshot?.FinishedAt);
    public string Error => Snapshot?.Error ?? DemoText.Get("TaskDetailNoError");
    private static string Format(DateTimeOffset? value) => value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz") ?? "—";

    public void Activate(DfuiNavigationContext context)
    {
        StopObserving();
        _execution = context.Parameter is Guid id ? id : Guid.Empty;
        _active = true;
        _scope = messages.CreateScope();
        _scope.Subscribe<DfuiTaskEvent>(message => { if (message.Snapshot.ExecutionId == _execution) Refresh(); }, delivery: DfuiMessageDelivery.UiThread);
        _timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimer;
        _timer.Start();
        Refresh(force: true);
    }
    public void Deactivate(DfuiNavigationContext context) => StopObserving();
    private void StopObserving()
    {
        _active = false;
        _scope?.Dispose(); _scope = null;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= OnTimer; _timer = null; }
    }
    private void OnTimer(DispatcherQueueTimer timer, object args) { if (ReferenceEquals(timer, _timer)) Refresh(); }
    private void Refresh(bool force = false)
    {
        if (!_active) return;
        var snapshot = _execution == Guid.Empty ? null : tasks.GetSnapshot(_execution);
        if (!force && Snapshot?.ExecutionId == snapshot?.ExecutionId && Snapshot?.Revision == snapshot?.Revision) return;
        Snapshot = snapshot;
        foreach (string name in new[] { nameof(Snapshot), nameof(ExecutionLabel), nameof(Availability), nameof(RecordVisibility), nameof(MissingVisibility), nameof(QueuedAt), nameof(StartedAt), nameof(FinishedAt), nameof(Error) })
            OnPropertyChanged(name);
    }
}
