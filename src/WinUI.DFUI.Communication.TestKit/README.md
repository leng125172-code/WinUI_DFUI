# WinUI.DFUI.Communication.TestKit — draft

The first component is a single-use, controlled **simulated write scenario**, with no vendor source, SDK, sockets, serial ports or UI framework. It is not yet the full deterministic polling/fault simulator required by P1. This project is not packable and its API is not frozen.

Each requested point has an explicit behavior: apply and ACK, apply then disconnect, ACK without applying, or scripted rejection before send. Manual async gates allow a test to pause before the sending fence, between the fence and the simulated call, and while a simulated call is still in flight. No random delays or real device writes are used. A scenario cannot run twice, including concurrently; this does not implement a production Host-wide operation-ID deduplication store.

Cancellation before the sending fence rejects unsent points. Once crossed, cancellation cannot assert the write was never sent. The after-send gate intentionally ignores cancellation until released: cancelling the outer token does not complete an operation that has not unwound. The trace records simulated send count and point-by-point progress. The `SimulatedValues` dictionary is test instrumentation, not authoritative device readback, and no ACK is converted into `Applied`.

The request retains its actor/revision/correlation metadata. This harness does not validate authorization, implement compare-and-swap, own a real connection, schedule polling, reconnect, prove transport abort, or replace Host start/stop/resource tests. Those remain separate P1 work. Never report these scenarios as device or protocol wire/loopback acceptance.
