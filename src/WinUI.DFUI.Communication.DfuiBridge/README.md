# DFUI communication bridges

This optional Windows-facing project is the only communication project that references `WinUI.DFUI.Core`. It contains parameter and observability adapters over the vendor-independent communication contracts; it does not contain a protocol driver or vendor SDK.

## Parameter bridge

The application must provide all three boundaries:

- `IDfuiCommunicationParameterReadbackSource`: an authoritative read that fences every previously admitted device write. It must fail rather than invent ordering when reconciliation is unknown.
- `IDfuiCommunicationParameterWriteAuthorization` checks current permission for the device, actor and requested changes before and after the intent audit. The built-in supervisor gateway checks again after queue and I/O waits, immediately before driver dispatch.
- `IDfuiCommunicationParameterAuditSink`: mandatory credential-free intent and final-outcome audit storage.

The adapter checks the device ID before displaying a snapshot or comparing revisions. With the built-in supervisor gateway it submits the original `OperationId`, `Actor`, and `ExpectedRevision` through `CommunicationSupervisor.TryEnqueueAuthorized`. A failed or denied execution check rejects all points before send and preserves the operation ID for duplicate detection. Revocation cannot recall a write already dispatched.

The final check runs on a worker holding the device's serial access and an I/O permit. Read current permission without waiting on that queue, the same I/O budget, or Host shutdown. Bound the check's duration and honor cancellation. The queue retains these resources until the check and its cancellation callbacks finish. Custom gateways and direct callers of `TryEnqueue` or `SubmitAsync` are responsible for enforcing execution permission themselves.

| Result | Evidence required |
| --- | --- |
| `Applied` | The command and every point succeeded. A newer fenced read from the same session matches the original bindings, point values and requested parameter values. The final audit succeeded. |
| `Conflict` | The device revision changed before submission, or every point was rejected before sending and at least one reported a revision conflict. Refresh the complete parameter set. |
| `Rejected` | Validation, authorization, intent audit or cancellation prevented handoff, or the gateway confirmed a valid pre-send rejection for each point without a revision conflict. |
| `Indeterminate` | The gateway cannot establish a consistent outcome, the confirmed values differ, or a terminal audit fails after handoff. Read back before deciding whether to submit another command. |

For a Float64 point, the decimal setpoint must survive conversion to double and back. Confirmation compares the raw double before accepting the decimal display value. Two adjacent doubles can have the same decimal representation.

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
