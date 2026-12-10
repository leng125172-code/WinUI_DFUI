# DfuiStarter

A standalone WinUI 3 application using DFUI's host and existing controls. Build on Windows with the .NET 10 SDK:

```console
dotnet build -c Release -p:Platform=x64
dotnet publish -c Release -p:Platform=ARM64 -r win-arm64 --self-contained false
```

When consuming the companion local DFUI package bundle, supply its local package directory using `-p:RestoreAdditionalProjectSources=<feed-directory>`. No project reference or path back to the DFUI repository is required.

## Authentication

<!--#if (demo-auth)-->
This project was explicitly generated with `--demo-auth`: the local sample accepts **operator / dfui-demo** in password mode. Accept the login agreement. Replace `SampleAuthenticator` before deploying your application; it is an example, not a production identity provider.
<!--#else-->
No account is accepted by default. Implement `IDfuiAuthenticator`, then register it with `builder.Services.AddDfuiAuthenticator<YourAuthenticator>()` in `App.xaml.cs`. To create a separate local demonstration project, use the explicit `--demo-auth` template option.
<!--#endif-->

The application has a uniquely generated ASCII `AppId` for activation/storage and a separate display name. Keep the ID stable after deployment. Native WinUI TitleBar, login gate, Frame navigation and the shared `IndustrialPageLayout` are wired in the generated files. `HomeViewModel` is assigned by the existing page factory.

## Services

- Overview: window notification, queued confirmation, cancelable sample task, light/dark theme switch and sign-out.
- Tasks and logs: the host task service and bounded log buffer, using the existing task panel and log view. Rolling file logging is also enabled by DFUI's host.
- Window close drains the host and releases the navigation/auth subscriptions. Leaving a page cancels its pending UI observation/dialog, while a host-owned task can continue and be viewed on the activity page.
- All example UI strings are in `Strings/en-US` and `Strings/zh-CN`; styles/resources come from the installed Controls package.
<!--#if (with-sqlite)-->
- SQLite audit and telemetry persistence are enabled. The default app data location is derived from AppId. Add your own telemetry producers and retention policy for your application.
<!--#endif-->
<!--#if (with-hmi)-->
- HMI instruments: an existing `IndustrialRadialGauge`, with normal/warning/fault thresholds. This is a static sample reading, not a device connection. The Controls package provides the instrument without another rendering dependency.
<!--#endif-->
<!--#if (with-communication)-->
- Communication is present only as a fail-closed integration scaffold. `CommunicationModule` registers the Generic Host runtime with connections, polling and writes disabled, and it creates no device or endpoint. Add a reviewed driver/profile and immutable point catalog, then explicitly enable only the approved behavior. `AddTemplateCommunicationObservability` is an opt-in DFUI bridge hook; configure fenced point bindings before calling it. The preview packages do not establish device, field-write, authorization or production acceptance.
<!--#endif-->

Template and DFUI library license: AGPL-3.0-only. Review the repository LICENSE when distributing an application.
