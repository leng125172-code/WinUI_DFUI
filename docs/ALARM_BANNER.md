# IndustrialAlarmBanner

A window-local, templated alarm strip for A2.1. It reuses `IDfuiAlarmService` and immutable `DfuiAlarmOccurrence` records; `IndustrialAlarmList` remains the full filtering/history/details view.

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="*"/>
    </Grid.RowDefinitions>
    <dfui:IndustrialAlarmBanner
        AlarmService="{x:Bind ViewModel.Alarms}"
        AcknowledgeCommand="{x:Bind ViewModel.Acknowledge}"
        SilenceCommand="{x:Bind ViewModel.Silence}"/>
    <Frame Grid.Row="1"/>
</Grid>
```

Register alarms once with `services.AddDfuiAlarms(...)`. Multiple module registrations reuse the host's service. Supply commands accepting the **displayed occurrence**, not the alarm definition key. Before acknowledging, the application validates the current session/permission and calls `service.Acknowledge(occurrence.Id, actor)`. Application-owned commands should record the operator and result in the application's audit sink. No default actor or automatic permission grant is provided.

`SilenceCommand` controls the application's audible-output channel. It receives the current occurrence too. Confirm the hardware operation before updating application state and raising `CanExecuteChanged`; a request is not proof that a sounder stopped. The control does not change alarm state, acknowledgment, severity or counts on a silence request. The Demo's silence command explicitly models a simulated output, with separate occurrence IDs; it is not a hardware audio driver.

## Display and selection

- Display active **or** unacknowledged occurrences. Remove a record only after both recovery and acknowledgment. Acknowledged active equipment remains visible.
- `UnacknowledgedCount` counts unacknowledged records; `DisplayCount` includes active acknowledged records too.
- Initial order is severity descending, then occurrence sequence ascending. Refresh preserves the current occurrence ID. New alarms do not unexpectedly change the operator's current item. The separate outstanding summary always shows the highest unacknowledged severity, including in the accessible live status, so browsing a Warning does not conceal a newly raised Critical. If it closes, select the highest-severity remaining item.
- Previous/next wrap through this ordered set, disabled when fewer than two records exist.
- Actions recheck enabled/load state and `ICommand.CanExecute`. They pass the displayed occurrence, preserving its ID even if a device recovers and raises a new occurrence before the request runs.
- `CurrentItem`, `PositionText`, `SeverityText`, `StateText`, `MessageText` and `StatusText` expose the current presentation to replacement templates. Both commands may be absent; unavailable actions remain disabled.

## Refresh, lifecycle and templates

While loaded, the control reads the service every 250 ms on its owning dispatcher. It applies a projection only when snapshot revision changes. There are no added service UI events or background callbacks into XAML. The built-in service reuses its immutable snapshot until a visible transition commits, avoiding a full array allocation on idle reads. Custom services should provide efficient, bounded immutable snapshots and monotonically increasing revision values.

Unload stops and detaches the timer, releases external command observers, and clears the projection. Reload reads the latest snapshot. Replacing `AlarmService` resets host-local revision and selection. `CanExecuteChanged` may originate on a worker; availability is marshalled to the element's dispatcher, and stale lifecycle callbacks are ignored.

A replacement template may supply native `Button` parts `PART_Previous`, `PART_Next`, `PART_Acknowledge`, and `PART_Silence`. Parts are optional. Obsolete template buttons lose their commands and are disabled. The default template uses semantic theme brushes, severity text in addition to the colour strip, a polite accessible group, native focus/keyboard behaviour, and a second action row below 660 DIPs. English and Simplified Chinese labels are included.

Place the banner inside the application's authenticated/locked workspace boundary, above its navigation frame. The Demo does this so cross-page display does not depend on the alarm gallery being open. Commands still validate the current unlocked session. The existing alarm page provides device raise/recover/background-burst simulation.

## Delivery status

This is an unpublished `2.0.0-preview.82` candidate. Public API additions remain in `PublicAPI.Unshipped.txt`; A2.1 does not promote the overall stage A/B or `2.0.0` release. Desktop/high-contrast/DPI results are recorded separately from source-level and unit checks.
