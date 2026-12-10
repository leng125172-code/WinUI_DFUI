# DfuiWorkbench

A standalone industrial WinUI 3 workbench built with DFUI's existing host and controls. Requires Windows and .NET 10 SDK:

```console
dotnet build -c Release -p:Platform=x64 -warnaserror
dotnet publish -c Release -p:Platform=ARM64 -r win-arm64 --self-contained false
```

When consuming the companion local DFUI package bundle, add `-p:RestoreAdditionalProjectSources=<feed-directory>` when restoring/building. There are no repository project references or post-generation scripts.

## Authentication

<!--#if (with-auth)-->
Authentication is enabled (the template default). `IndustrialLoginView` blocks navigation until a user signs in, and the side rail offers Lock / switch account. **No username or password is accepted yet.** Implement `WorkbenchAuthenticator.AuthenticateAsync` against your identity provider, returning `DfuiLoginResult.Success` only after successful verification. The adapter is already registered in `App.xaml.cs`; preserve cancellation, roles and permissions when replacing it. This template does not include the starter template's local demo account.
<!--#else-->
This project was explicitly generated with `--with-auth false`. It has no login view, authentication adapter or lock command. Browsing its pages does not create an authenticated session or grant a role. Enable authentication in a newly generated project when your deployment needs operator identity and access control.
<!--#endif-->

## Pages and services

- Overview calls the actual notification service, cancelable runtime task and queued confirmation dialog. These are examples, not device commands.
- Monitoring shows host-owned tasks and the bounded log buffer. Tasks continue when navigating away from Overview; leaving a page cancels its pending UI observation/dialog.
- Settings applies light/dark/system theme, five accent presets and Chinese/English language without restarting. Save writes theme, accent, language and rail pin state atomically; the next launch restores them. Log and task records keep their original text when changing language.
<!--#if (with-hmi)-->
- Monitoring includes `IndustrialRadialGauge` with a clearly simulated 65 MPa value. Replace the value with data from your device adapter; no device connection is created by this template.
<!--#endif-->
<!--#if (with-sqlite)-->
- SQLite WAL, telemetry persistence and audit services are registered. Add producers and an application-specific retention policy before collecting production data.
<!--#endif-->
<!--#if (with-communication)-->
- Communication is present only as a fail-closed integration scaffold. `CommunicationModule` registers the Generic Host runtime with connections, polling and writes disabled, and it creates no device or endpoint. Add a reviewed driver/profile and immutable point catalog, then explicitly enable only the approved behavior. `AddTemplateCommunicationObservability` is an opt-in DFUI bridge hook; configure fenced point bindings before calling it. The preview packages do not establish device, field-write, authorization or production acceptance.
<!--#endif-->

`DfuiHostLifecycle` owns IHost startup/shutdown, single-instance activation, global exception logging and rolling file logs. `StartupOverlay` displays the existing startup runner's progress. Closing the window releases navigation/auth/language subscriptions and drains the host. Keep the generated ASCII `AppId` stable; the display name is independent.

To add a page, register `builder.Services.AddDfuiPage<YourPage>("route")` in `App.xaml.cs`, then add an `IndustrialNavigationRailItem` with the same `RouteKey`. `Rail.BindNavigation` handles navigation and selection; do not add a second navigation handler. Reuse `IndustrialPageLayout` for page headers, spacing and scrolling. All application labels are in `Strings/zh-CN` and `Strings/en-US`.

License: AGPL-3.0-only; review the repository LICENSE when distributing an application.
