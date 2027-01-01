# DFUI communication bridges

This optional Windows-facing project is the only communication project that references `WinUI.DFUI.Core`. It contains parameter and observability adapters over the vendor-independent communication contracts; it does not contain a protocol driver or vendor SDK.

## 采集时限 / Polling preferences

工作台加载偏好后，按设备标识取出轮询周期和读取超时，再创建新的通讯宿主。标识区分大小写。未保存时，Demo 使用 500 ms 周期与 2 s 读取超时。保存后当前连接继续使用原设置，断开并重新连接才读取新值。

After the workbench loads its preferences, resolve timing by exact, case-sensitive device ID before building the next communication Host. Demo defaults to a 500 ms interval and a 2 s read timeout. Saving does not change the active connection. Reconnect to apply a new snapshot.

```csharp
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Storage;

// 由工作台提供已加载的存储与设备标识。 / Use the workbench's loaded store and device ID.
var defaults = new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2));
var timing = store.Snapshot.GetCommunicationPolling(deviceId, defaults);
var definition = new CommunicationPollingDefinition(deviceId, readPlan, timing);

// 在设置页提交时更新该设备。 / Apply this edit when the operator saves the settings.
var next = new CommunicationPollingOptions(TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(2));
await store.UpdateAsync(s => s.SetCommunicationPolling(deviceId, next), cancellationToken);
```

在同一编辑回调中传入 `null` 可恢复单台设备的默认设置。配置节 `DfuiCommunicationPolling` 只保存版本、设备标识和两个以时间刻度表示的时限。周期允许 10 ms 至 1 h，读取超时须大于零且不超过 10 min。选择时要结合现场允许的通信频率和设备响应时间。Demo 用本次读超时判断数值是否过期，周期长于读超时时，两次采样之间可能显示数据不完整。此节不能启用连接、写入或修改点表。

Pass `null` in the same edit callback to remove one device's override. The section stores its version, device IDs and two tick counts. The interval accepts 10 ms to 1 hour. Read timeout must be positive and at most 10 minutes. Match both to the device. Demo uses the active timeout as its age limit, so a longer interval can leave a gap before the next sample. This section cannot enable connections, enable writes or change point mappings.

版本冲突、设备重复、额外字段和时限越界均拒绝读取和修改，保留原配置供核对。升级前备份工作台配置及其备份文件。应用可通过既有 `IDfuiConfigMigration` 转换自有字段，参见[应用迁移测试](../../tests/WinUI.DFUI.Communication.DfuiBridgeTests/PollingPreferenceMigration.cs)。该示例的旧字段只用于测试。桥接库不注册全局迁移版本。

Unknown versions, duplicate IDs, unexpected fields and out-of-range timing block both reads and edits. Preserve the main and backup settings files before upgrading. Applications own their root migrations through `IDfuiConfigMigration`. The linked example uses a test-only legacy field. The bridge registers no global migration.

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
| `Rejected` | Validation, authorization, intent audit or cancellation prevented handoff, or the gateway confirmed a valid pre-send rejection for each point without a revision conflict. The message identifies unsupported writes when the driver reports `UnsupportedOperation`. |
| `Indeterminate` | The gateway cannot establish a consistent outcome, the confirmed values differ, or a terminal audit fails after handoff. Read back before deciding whether to submit another command. |

For a Float64 point, the decimal setpoint must survive conversion to double and back. Confirmation compares the raw double before accepting the decimal display value. Two adjacent doubles can have the same decimal representation.

Supported parameter values are integer/decimal numeric points, Boolean, UTF-8 text, and choice keys represented by text points. Binary points, non-good quality, missing samples, schema mismatches, unknown/read-only fields, and invalid ranges are rejected before command admission. The bridge performs no automatic retry.

### 条件写入不受支持 / Unsupported conditional writes

驱动不支持按修订号写入时，保持 `ExpectedRevision`，不自动改成普通写入。全部点位均在发送前被拒绝时，任一点报告修订冲突就先重新读取整组参数。没有冲突且至少一个点位报告 `UnsupportedOperation` 时，适配器返回 `Rejected`，提示本次写入不受支持。该原因也可能来自点位类型或驱动模式，不能据此断定设备硬件不支持比较交换。部分点位已发送时，结果仍为 `Indeterminate`，需核对设备实际值。

Keep `ExpectedRevision` on the command. Never retry a conditional write as an unconditional write. If every point was rejected before transmission, a revision conflict takes precedence over an unsupported operation. The latter may also indicate a point type or driver mode limitation. If some points were sent and others rejected, read the device values to resolve the indeterminate result.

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
