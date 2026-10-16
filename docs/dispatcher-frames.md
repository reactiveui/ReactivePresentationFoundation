# Dispatcher frames

`DispatcherFrame` supplies the canonical WindowsBase frame type and façade
forward. `Dispatcher.PushFrame(frame)` runs an explicit loop on the frame's owner
thread until its `Continue` property becomes false.
[`Dispatcher.Run()`](dispatcher-run.md) enters this loop with a new default frame.
Unlike the ordinary `Pump`
method's recursion guard, explicit frames support nested message processing.

```csharp
var dispatcher = Dispatcher.CurrentDispatcher;
var frame = new DispatcherFrame();

dispatcher.BeginInvoke(
    DispatcherPriority.ApplicationIdle,
    new Action(() => frame.Continue = false));

Dispatcher.PushFrame(frame);
```

The canonical priority-first `BeginInvoke(DispatcherPriority, Delegate)` overload
queues the delegate and retains its result through the existing legacy operation
machinery. A null delegate or invalid priority is rejected before queue admission.

## Ownership and termination

A frame belongs to the current dispatcher at construction. `PushFrame` rejects a
frame created on another thread, null frames, and entry after dispatcher shutdown
finishes. A frame whose continuation flag is already false returns immediately.
Schedule frame work through `Dispatcher.CurrentDispatcher`; independently
constructed RPF dispatcher instances own separate queues.

Callbacks execute at the existing dispatcher queue priorities. Exiting a frame
leaves later work queued. Nested frames and owner-thread operation waits process
the same queue, and each loop restores the surrounding ordinary pump state when
it returns or throws.

`Continue` may be changed from another thread. Its setter wakes an idle frame;
its value is published with volatile memory access. Idle frames use a bounded
managed wait so timer deadlines and newly queued work continue to be processed.
The owner must not synchronously join a thread that is itself waiting for work
queued to this dispatcher.

`Dispatcher.ExitAllFrames()` affects cooperative frames active on the calling
thread. The request clears after the outermost explicit frame returns, and a call
outside any frame has no lasting effect. The default frame also exits when
dispatcher shutdown starts. `new DispatcherFrame(exitWhenRequested: false)` opts
out of both automatic exit policies; its owner must arrange an explicit
`Continue = false`, including during shutdown. Shutdown still prevents execution
of further queued callbacks.

## Errors and validation

Frame callbacks use the existing legacy dispatcher exception route. Handled
exceptions allow processing to continue. An unhandled exception unwinds the frame
and preserves the caller's ability to pump or enter another frame afterward.
Shutdown retains the existing cancellation and lifetime cleanup behavior.

Operational tests cover priority ordering and queued remainder, nested frames
inside `Pump`, operation waits within a frame, foreign continuation changes,
cooperative and opt-out exit policy, handled and unhandled exceptions, shutdown,
ownership and legacy argument validation. Tests isolate dispatcher owners on
bounded background threads.

The isolated module at
`validation/DispatcherFrames/FocusedTests/FocusedTests.csproj` links the same nine
frame tests used by the WindowsBase suite. Its Release `net10.0` build passed
with no warnings or errors, and all nine tests passed on Linux. The original
`ParityContinuation.ConstructorAndDispatch` caller, compiled against genuine WPF
references, also ran unchanged through the WindowsBase façade and returned its
success marker `31`. Execution receipts are retained under
`artifacts/dispatcher-frames-2026-10-16`; these are managed queue and caller
compatibility checks, not a native WPF dispatcher comparison.

The composed WindowsBase candidate's Release `net10.0` build also passed with no
warnings or errors, and its full suite passed **708 tests** with none skipped.
That receipt describes the combined working tree, including separate markup and
geometry slices, with its executed products pinned by actor hashes. The nine
frame tests remain separately reproducible through the isolated module.

This is a managed queue implementation. Native Windows message dispatch, COM
message pumping, automatic synchronization-context installation, hooks, and
native Windows/macOS comparison remain open. Managed processing-disable scopes
are documented in [Dispatcher processing scopes](dispatcher-processing.md).
No complete dispatcher parity claim is made. The implementation is
independently authored from public contracts and RPF's existing queue and wait
machinery; no Microsoft implementation was copied.
