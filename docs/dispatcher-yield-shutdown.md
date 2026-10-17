# Dispatcher Yield and shutdown

`await Dispatcher.Yield()` suspends through `DispatcherPriorityAwaitable` and
`DispatcherPriorityAwaiter`, then posts the continuation to the current dispatcher.
The priority overload validates its argument; the awaiter implements
`INotifyCompletion`, and `OnCompleted(null)` reports the `callback` argument.
These are ordinary public structs forwarded through WindowsBase.

Shutdown uses two lifecycle phases. `ShutdownStarted` runs before
`HasShutdownStarted` becomes true. `ShutdownFinished` runs before
`HasShutdownFinished` becomes true. Work registered from either event is admitted.
The finished transition closes admission under the queue gate before draining
pending operations, so abort callbacks and later registrations cannot publish work.
After closure, `InvokeAsync` returns an Aborted operation with a canceled task;
`BeginInvokeShutdown` returns quietly. Yield continuations queued before closure
are aborted, and late continuations are discarded without throwing.

Explicit nested frames defer completion until the outermost frame exits. The
finished phase uses the initiating ExecutionContext. Frames that opt out of exit
on shutdown can continue running queued work during the started interval.
Foreign-thread `InvokeShutdown` marshals through the existing synchronous Send
path; an already finished dispatcher treats it as a no-op.

RPF deliberately continues all lifecycle handlers, operation aborts and timer
cleanup after failures, then propagates the first failure in Started, Finished,
operation-abort, timer-cleanup order. Official WPF can interrupt cleanup when an
event handler throws. This difference is intentional; failure interruption parity
is not claimed. The RPF-only Pump entry policy remains separate.

[Retained validation](validation/dispatcher-yield-shutdown-2026-10-17/README.md)
records four Yield and nineteen shutdown tests on the .NET 10.0.13 Linux runtime,
focused coverage, unchanged genuine-reference callers and semantic metadata
comparison. All nine selected Yield metadata rows match; nineteen lifecycle rows
retain their earlier declarations. Existing differences from WPF are printed
explicitly. This evidence establishes the composed managed slice, not complete
Dispatcher compatibility or Windows native message-loop behavior. General
BeginInvoke overload behavior and precanceled-token publication remain outside
this scope.

The subsequent [unload phase integration](validation/dispatcher-unload-phase-2026-10-17/README.md)
covers host close or element detach from inside `ShutdownStarted`, before its
flag commits. A weak, versioned `ShutdownFinished` fallback delivers pending
unload when the already-captured Started handler list cannot include it; callback
retirement removes both subscriptions. The final actor passes fourteen window
lifetime tests, seven pending media unload tests and one culture-formatting
regression, with both changed executable lines covered. This is focused evidence;
the overlapping pre-fix broad run is rejected and broad admission remains pending.
