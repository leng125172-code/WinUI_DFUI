# DFUI communication bridges

This optional Windows-facing project is the only communication project that references `WinUI.DFUI.Core`. It contains parameter and observability adapters over the vendor-independent communication contracts; it does not contain a protocol driver or vendor SDK.

## Parameter bridge

The application must provide all three boundaries:

- `IDfuiCommunicationParameterReadbackSource`: an authoritative read that fences every previously admitted device write. It must fail rather than invent ordering when reconciliation is unknown.
- `IDfuiCommunicationParameterWriteAuthorization`: the current application/field authorization check, evaluated immediately before command admission.
- `IDfuiCommunicationParameterAuditSink`: mandatory credential-free intent and final-outcome audit storage.

`OperationId`, `Actor`, and `ExpectedRevision` are copied unchanged into `CommunicationWriteRequest`, and submission always uses `CommunicationSupervisor.TryEnqueue`. Queue admission and driver acknowledgement never mean `Applied`: all points must be acknowledged, then a newer fenced authoritative revision from the same session must exactly match every requested value. Partial, sent, unknown, audit-unconfirmed, or unreconciled outcomes are `Indeterminate`; known revision rejection is `Conflict`; known pre-send denial is `Rejected`.

Supported parameter values are integer/decimal numeric points, Boolean, UTF-8 text, and choice keys represented by text points. Binary points, non-good quality, missing samples, schema mismatches, unknown/read-only fields, and invalid ranges are rejected before command admission. The bridge performs no automatic retry.

## Observability bridge

`AddDfuiCommunicationObservability` registers bounded point/device bindings with the existing DFUI alarm, trend, notification, and diagnostics services. The application feeds sanitized `CommunicationSampleBatch` and `CommunicationSupervisorSnapshot` values through `IDfuiCommunicationObservabilityBridge`; no vendor address, payload, credential, message, or exception is accepted by this boundary.

- Numeric good-quality samples become trend values. Non-good or schema-invalid samples become explicit trend gaps rather than invented values; schema-invalid `Good` samples do not fabricate bad-quality alarms.
- Point samples are fenced by device/point, session generation, connection identity, sequence, and receive time before they affect trends or alarms.
- Point quality, device offline, and current timeout conditions use separate configured alarms and bounded consecutive-observation debounce.
- Supervisor snapshots require a strictly increasing application observation revision and exactly one entry for every configured device, with no unconfigured entries; stale, incomplete, or extra-device snapshots are rejected without changing alarms or counts.
- Applied alarm transitions enter a bounded ordered queue for the existing notification service. Notifications use fixed bridge-owned text, never configured alarm metadata, and notification blocking/failure cannot block alarm/trend ingestion.
- Diagnostics expose aggregate counters and supervisor/device counts only; device IDs and point IDs are not emitted.
- Duplicate bindings, non-exclusive alarm/trend keys, byte trends, good-quality alarms, and unbounded option values fail during service construction.

## Preview package validation

The project remains non-packable by default. `tools/Verify-CommunicationGalleryPackages.py` is the only current opt-in preview path: it consumes the already verified four-package communication preview evidence plus the stable DFUI Core package, binds the bridge version to the same source commit and nonce, produces a separate local feed, and executes an isolated package-only observability consumer. All external NuGet archives are copied or downloaded into a fresh offline feed only after matching the committed x64/ARM64 hash manifest; bridge and Gallery restores then use only mapped local feeds and a fresh package cache. The verifier does not publish packages and does not promote the draft API to a production or shipped contract.

The Gallery communication page uses this bridge only with the managed-memory simulator. It labels all values as simulated, keeps runtime and simulator writes disabled, and contains no field endpoint or vendor SDK configuration. That page is demonstration and package-integration evidence only, not device, field-network, authorization, redistribution, or production acceptance.
