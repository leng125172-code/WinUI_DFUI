# WinUI.DFUI.Communication.TestKit — draft

The first component is a single-use, controlled **simulated write scenario**, with no vendor source, SDK, sockets, serial ports or UI framework. It is not yet the full deterministic polling/fault simulator required by P1. This project is not packable and its API is not frozen.

Each requested point has an explicit behavior: apply and ACK, apply then disconnect, ACK without applying, or scripted rejection before send. Manual async gates allow a test to pause before the sending fence, between the fence and the simulated call, and while a simulated call is still in flight. No random delays or real device writes are used. A scenario cannot run twice, including concurrently; this does not implement a production Host-wide operation-ID deduplication store.

Cancellation before the sending fence rejects unsent points. Once crossed, cancellation cannot assert the write was never sent. The after-send gate intentionally ignores cancellation until released: cancelling the outer token does not complete an operation that has not unwound. The trace records simulated send count and point-by-point progress. The `SimulatedValues` dictionary is test instrumentation, not authoritative device readback, and no ACK is converted into `Applied`.

The request retains its actor/revision/correlation metadata. This harness does not validate authorization, implement compare-and-swap, own a real connection, schedule polling, reconnect, prove transport abort, or replace Host start/stop/resource tests. Those remain separate P1 work. Never report these scenarios as device or protocol wire/loopback acceptance.

## Controlled lifetime and clock fixtures

`ControlledSessionLifetime` is an in-memory adversarial driver lifetime with gates for Open, Stop, Stopped, Abort, Dispose and cancellation callbacks. It can return a premature Stopped signal, ignore cancellation, block a synchronous interrupt, or fail individual phases. Counters and event order expose actual fixture method exit, not just cancelled outer waits. Fault fixtures have no OS handles; intentionally unknown-release cases must remain unknown rather than be counted as successful cleanup.

`ManualCommunicationTimeProvider` explicitly advances deadlines and can model delayed timer dispatch by advancing time without invoking timers. It supports deterministic lifecycle contracts; no virtual duration counts toward 8-hour/26-hour real-time soak acceptance. Neither fixture opens a port, loads a vendor SDK or tests HSL licensing. Host-wide scope lifetimes, endpoint exclusivity and concurrency remain outside these fixtures' acceptance scope.

`ControlledWriteSession` composes that lifetime with an optional write executor, independent write/cancellation gates and counters for unsafe Stop/Dispose overlap. Abort can deliberately leave a write blocked or explicitly release it. Host integration tests use it to verify actual command/callback drain before lifetime cleanup and prompt sibling shutdown on failure; those tests are software evidence, not protocol, OS-handle or hardware acceptance. Simulated ACKs remain distinct from Applied/readback, and no real authorization is implemented by the fixture.
