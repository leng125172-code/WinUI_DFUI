# DFUI communication parameter bridge

This optional Windows-facing project is the only communication project that references `WinUI.DFUI.Core`. It adapts the existing `IDfuiParameterAdapter` contract to the vendor-independent `CommunicationSupervisor` command queue; it does not contain a protocol driver or vendor SDK.

The application must provide all three boundaries:

- `IDfuiCommunicationParameterReadbackSource`: an authoritative read that fences every previously admitted device write. It must fail rather than invent ordering when reconciliation is unknown.
- `IDfuiCommunicationParameterWriteAuthorization`: the current application/field authorization check, evaluated immediately before command admission.
- `IDfuiCommunicationParameterAuditSink`: mandatory credential-free intent and final-outcome audit storage.

`OperationId`, `Actor`, and `ExpectedRevision` are copied unchanged into `CommunicationWriteRequest`, and submission always uses `CommunicationSupervisor.TryEnqueue`. Queue admission and driver acknowledgement never mean `Applied`: all points must be acknowledged, then a newer fenced authoritative revision from the same session must exactly match every requested value. Partial, sent, unknown, audit-unconfirmed, or unreconciled outcomes are `Indeterminate`; known revision rejection is `Conflict`; known pre-send denial is `Rejected`.

Supported parameter values are integer/decimal numeric points, Boolean, UTF-8 text, and choice keys represented by text points. Binary points, non-good quality, missing samples, schema mismatches, unknown/read-only fields, and invalid ranges are rejected before command admission. The bridge performs no automatic retry.
