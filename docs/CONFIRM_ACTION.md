# IndustrialConfirmAction

A2.2 adds an inheritable templated control for a deliberate hold or rightward slide. It requests the application-owned `Command` with the captured `CommandParameter` after confirmation. Host authorization, two-person review and device-result handling remain in the existing application services.

```xml
<dfui:IndustrialConfirmAction
    Label="Apply the reviewed operation"
    Mode="Hold"
    HoldDuration="0:0:1.5"
    Command="{x:Bind ViewModel.ApplyReviewedOperation}"
    CommandParameter="{x:Bind ViewModel.ReviewedTarget}"/>
```

## Interaction contract

- **Hold:** continuously press the control or hold Space for `HoldDuration`. Reaching the duration requests confirmation once. Early release cancels; the held key's auto-repeat cannot start another request. Progress uses monotonic elapsed time rather than counting UI timer ticks.
- **Slide:** press the left handle, move right to the end and release. Releasing below the end cancels. Reaching the end then retreating disarms it. Pointer identity and release position are checked.
- **Keyboard slide:** each distinct Right press adds 10%; Left retreats. Enter confirms only at the end. Key auto-repeat cannot supply extra steps. Escape cancels an active attempt. Idle Escape and unrelated keys continue to the containing page/dialog.
- **Assistive activation:** the UI Automation Invoke pattern starts a timed assisted attempt. It requires a separate activation after the duration; the timer alone never requests the operation. Enter may also complete a ready assisted attempt. Escape, the native Cancel button or `Cancel()` clears it. UI Automation RangeValue exposes read-only progress; writing progress cannot confirm an operation.
- **Expiry:** all completion paths reject attempts older than the duration plus 10 seconds. Duration must be between 250 ms and 30 seconds inclusive; an invalid duration or mode makes the action unavailable.
- **Cancellation:** every command availability notification invalidates a captured attempt, including a worker false/true transition completed before the UI dispatch. Disable/unavailable command, changed command/parameter/label/mode/duration, lost focus, native window deactivation, pointer cancellation/capture loss, changed width, template replacement and unload invalidate pending intent. Reload starts idle.

The captured command and parameter are checked again immediately before execution, after capture cleanup. Reentrant cancellation or replacement during application `CanExecute` prevents execution. Resetting the gesture before application callbacks prevents duplicate completion.

`Progress`, `SlideOffset`, `IsConfirming`, `IsAvailable`, `StatusText`, `HintText` and `CancelLabel` support replacement templates. `PART_SlideTrack` and `PART_SlideHandle` provide finite slide geometry; `PART_Cancel` is an optional native Button. The default handle uses a `TranslateTransform` updated from the measured track/handle geometry; replacement templates may use `SlideOffset` for their own presentation. Missing slide geometry disables pointer sliding while keyboard and assisted operation retain their documented contract.

## Presentation and lifecycle

The default template uses DFUI surface/ink/focus/status resources, native progress and Cancel button semantics, and English/Simplified Chinese resources. No flashing or custom animation is required; elapsed-time validation is independent of rendering cadence. Handle width and track height are shared theme resources `DfConfirmHandleWidth` and `DfConfirmTrackHeight`.

The owning top-level window is resolved from [`XamlRoot.ContentIslandEnvironment.AppWindowId`](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.content.contentislandenvironment.appwindowid). A window-local [`InputActivationListener`](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.input.inputactivationlistener.getforwindowid) cancels on deactivation. Its subscription, the UI timer and external command listener are removed on unload; the native shared activation listener is never disposed by the control.

The Demo's Feedback page links to a dedicated confirmation example. Both modes increment sample counters only. The page cancels controls when navigation leaves and uses the existing common page layout.

## Candidate status

This is an unpublished `2.0.0-preview.82` candidate. Added API remains Unshipped. Unit, real package, desktop and dual-architecture results must be recorded before A2.2 functional delivery is marked complete; the stage A system-theme/DPI matrix and overall A/B/GA goal remain separate.
