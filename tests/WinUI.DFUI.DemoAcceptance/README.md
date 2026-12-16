# Actual business Demo routes

Build with `-p:DfuiDemoAcceptance=true` to include the test-only observer.
Normal builds do not compile or call it. CI builds this opt-in consumer against
fresh NuGet packages in a separate artifacts directory.

Set `DFUI_DEMO_ACCEPTANCE_RESULTS` to an isolated output directory before launch.
The external desktop controller performs actual login and navigation. After each
UI transition settles, write the command to `request.txt` and wait for its JSON:

1. Open **Stations**. Send `stations-baseline` to retain the actual page/model
   references and current IHost heartbeat count.
2. Open **Settings**, select Dark through its real selector, and send
   `stations-detached-dark`. Settings must be displayed, the retained Stations
   page unloaded, its model retained, and the theme service must report Dark.
3. Return to **Stations** and send `stations-return-dark`. The same page and model
   must be active, telemetry must have advanced, and the bound readout must match
   the model. The actual page must inherit Dark.
4. Repeat the Settings/Stations roundtrip with Light using
   `stations-detached-light` and `stations-return-light`.
5. On Settings, `settings-metrics` checks the title-bar actions and accent swatches;
   other existing `settings-*` accessibility requests continue through
   `SettingsRegressionObserver` and require Settings to be displayed.

When built with both `DfuiDemoAcceptance=true` and `DfuiDemoCommunication=true`,
the package-only Demo also accepts `communication-heartbeat-1800`. First use the
real **Connect** button on its optional communication page. The probe then
posts a heartbeat to the actual window Dispatcher every 50 ms for 30 minutes
while the UI remains interactive. The JSON reports elapsed time, posted and
executed callbacks, missing or skipped ticks, p99 and maximum queue delay,
connection generation, sample growth, theme, XAML scale, locale, machine and
process identity. It passes only when the full duration completes, the
managed-memory session stays connected and advances, at least 95% of expected
posts execute, p99 is at most 100 ms, and the maximum is at most 500 ms.
Skipped ticks remain visible in the report. A shorter `communication-heartbeat-2` command can
check the measurement path but returns `DIAGNOSTIC`, never a 30-minute PASS.

To check that the communication view releases its UI resources while the Host
continues collecting, connect through the real button and send
`communication-lifetime-baseline` while the page is displayed. Use the real
navigation rail to open Settings, then send `communication-lifetime-detached`.
The second report requires the original page's `Unloaded` event, its refresh
timer stopped at unload, collection of that page through a weak reference, and
new samples from the same running connection generation. This acceptance probe
does not navigate or disconnect the Host itself. It runs a forced GC only after
the page has been left, outside the 30-minute heartbeat measurement.

`communication-ui-load-1800` runs a separate managed-memory Host in the same
actual Demo process: 20 devices, 100 points each, 100 ms nominal polling, one
simulated command per second, and a visible 20-device summary refreshed in
batches no more than 10 times per second. It runs the 50 ms window Dispatcher
heartbeat concurrently, then reports every device's observed read rate and
point coverage, UI update spacing, command ACKs, subscription accounting, and
actual Host teardown. It qualifies only after 30 minutes with the heartbeat
limits above, 100 points seen on every device, at least 9 observed reads per
second per device, balanced samples/commands, and released resources. A shorter
command such as `communication-ui-load-15` is diagnostic only; if a metric
fails, its result is `FAIL` rather than a short-duration pass. This profile is
software simulation and does not validate hsll or field devices.

The normal Demo communication profile has one simulated device. The explicit
UI load command starts an independent 20-device × 100-point Host and labels its
nested heartbeat with that combined workload. A passing standalone heartbeat
JSON alone does not close the plan 8.3 benchmark.

After copying the full result JSON from the guest, run
`python3 tools/Verify-Win11CommunicationUiLoad.py --report <report.json> --command communication-ui-load-1800 --process-id <actual Demo PID> --output <review.json>`.
The verifier recomputes the load, heartbeat, subscription, command, lock and stop
checks instead of trusting the app's `PASS` field. The observer records any
application lock during the run, including one later cleared by signing in.
The report does not establish that the window stayed foreground; preserve
independent desktop screenshots and the interactive window identity at
checkpoints. Restore from the exact CI package feed into an isolated NuGet
cache, then compare the restored package archives and loaded DLLs with that
feed. Reusing a version from a previous local cache can silently select older
bytes even when a new feed is listed first.

The observer reads the existing MainWindow Frame navigation service. It does not
navigate, alter themes, rebuild views or apply templates. Unknown commands write
an explicit FAIL response. Wait for each complete JSON file; responses are written
directly and do not promise an atomic file replacement.

The former `inputs-*`, `feedback-*` and `interactions-cancel-reentry` commands no
longer apply to the business Demo. Those samples belong to Gallery's
`Samples/Legacy` collection. Gallery acceptance and the real-package control lab
consumer cover sample UI; do not report them as business-route tests.

Validate process identity and every assertion, close only the owned Demo
normally, and match runtime DLLs to the intended frozen NuGets. Use an isolated
`DfuiStorage__DataDirectory` and disable the Demo first-load failure fixture.
Ordinary UIA values alone do not prove managed object identity. The new business
observer still requires real desktop execution before its roundtrip is accepted.
