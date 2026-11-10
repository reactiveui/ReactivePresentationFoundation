# Dispatcher shutdown

Portable `System.Windows.Threading.Dispatcher` exposes `ShutdownStarted` and
`ShutdownFinished` for resources owned by its thread. `InvokeShutdown()` starts
shutdown on that thread; foreign callers marshal through synchronous Send.
Already finished dispatchers accept repeated shutdown requests quietly.

Shutdown invokes `ShutdownStarted` before setting `HasShutdownStarted`.
Completion waits for explicit nested frames to unwind, preserving the initiating
ExecutionContext for the finished phase. It invokes `ShutdownFinished` before
setting `HasShutdownFinished`. Both event phases can register queued work.
The terminal transition then closes admission under the queue gate, aborts pending
operations and stops timers. After closure, `InvokeAsync` returns an Aborted
operation with a canceled task, and `BeginInvokeShutdown` returns quietly.

Use lifecycle handlers for synchronous resource cleanup. A Finished handler still
observes `HasShutdownFinished == false`; it runs before pending operations are
aborted. A frame that opts out of exit-on-shutdown may continue processing queued
work during the started interval. Explicit references held by application code
retain their normal lifetime after lifecycle subscriptions and callbacks retire.

RPF attempts every captured event handler, pending-operation abort and timer
cleanup, then propagates the first failure in Started, Finished, operation-abort,
timer-cleanup order. This best-effort guarantee deliberately differs from WPF's
possible interruption after a throwing event handler.

When `BeginInvoke(Action, DispatcherPriority)` rejects work after shutdown,
RPF throws `InvalidOperationException` and sets its `Data` entry
`RPF.Dispatcher.ShutdownRejected` to `true`. The marker lets RPF distinguish a
queue rejection from an exception raised by an operation-posted hook; it is
an observable RPF-specific exception detail.

The [composed Yield/shutdown guide](dispatcher-yield-shutdown.md) and its
[retained validation](validation/dispatcher-yield-shutdown-2026-10-17/README.md)
record the current behavior and scoped Linux evidence. Earlier lifecycle records
remain historical; they do not establish the current ordering. Full Dispatcher
compatibility and Windows native runtime behavior are not claimed. Applications
selecting the `WindowsWpf` backend continue to use Microsoft WPF.

Pending FrameworkElement unloads also observe `ShutdownFinished` through the
same weak, versioned callback used for `ShutdownStarted`. This covers a close or
detach performed inside a Started handler: the dispatcher has already captured
that event's handlers, but has not yet set `HasShutdownStarted`. Retiring the
unload removes both subscriptions; reconnecting invalidates captured callbacks.
The [unload phase integration record](validation/dispatcher-unload-phase-2026-10-17/README.md)
retains the focused final-actor evidence. Broad regression admission remains
pending; the overlapping pre-fix broad batch is explicitly rejected.
