# DFUI communication SDK preview

**SDK PREVIEW ONLY.** Original DFUI communication code, under AGPL-3.0-only.
APIs are Unshipped drafts. This local preview is not a stable framework release,
vendor driver, HSL license, device authorization or field validation.

The project uses standard .NET Generic Host contracts without WinForms/WinUI.
Connections, polling and writes are disabled by default and require explicit opt-in.
Simulator and TestKit provide software-only validation. ACK is not authoritative readback;
unknown non-idempotent operations must not be replayed automatically.

Source, matching commit and API/package boundaries:
https://github.com/leng125172-code/WinUI_DFUI

HSL implementations and SDKs are not included. If a future optional HSL-based driver
is installed, obtain its license from HSL officially; this package does not grant one.

The SDK preview builder writes validation packages only (locally or as CI artifacts).
It has no NuGet push/release step. SDK dependency bounds are minimum versions;
the verification consumer pins all four DFUI packages to the exact same preview.
