# DFUI communication SDK preview

**SDK PREVIEW ONLY.** Original DFUI communication code, under MIT.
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

## On-demand read-only queries

For a registered simulator device named `main`, configure the host before startup.

```csharp
options.EnableConnections = true;
options.EnableQueries = true;
options.AddQuery(new CommunicationQueryDefinition("main", ["point-count"]));
```

After `supervisor.Ready`, use the current session from the device snapshot.

```csharp
var session = supervisor.GetSnapshot().Devices.Single(d => d.DeviceId == "main").Session;
var reply = await supervisor.QueryAsync(session, "point-count", cancellationToken);
if (reply.Status == CommunicationQueryStatus.Completed)
{
    int points = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(reply.Payload.ToArray());
    Console.WriteLine(points);
}
```

The simulator returns a four-byte point count without advancing its signals. A driver
must map each key to a fixed read-only operation. Raw frames, scan triggers, resets
and writes are outside this contract. Both the host and the driver check the key.
Each device accepts at most one outstanding query. A second call returns `Busy`.
Polling, writes and queries share the session's serial lock and host I/O budget.
For mixed polling and queries, size the wait queue for devices that may have to
wait at peak concurrency, including the synchronous fallback limit.

The ten-second default includes waiting for capacity. Expiry before dispatch
leaves the session available. Expiry in the driver retires the connection and
discards late data. Cancellation waits for the driver and its callbacks to exit.
A query never retries automatically. Read the current session again after reconnect.
