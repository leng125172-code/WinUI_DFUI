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
