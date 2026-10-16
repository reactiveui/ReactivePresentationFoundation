# Synchronous dispatcher invocation

`Dispatcher.Invoke` has canonical overloads for `Action` callbacks and
`Func<TResult>` callbacks. Each family provides a send-priority default, an
explicit-priority overload, a cancellation-token overload, and a final overload
that accepts both a token and a timeout. The default is `DispatcherPriority.Send`
with no cancellation and an infinite timeout. Function overloads return the
callback result, including `null`.

On the owner thread, a send-priority callback runs inline. Other priorities are
queued and run by a nested managed dispatcher pump. A foreign caller always
queues its callback at the requested priority and waits; the callback runs on
the dispatcher owner, so that thread must keep pumping while the caller waits.
Joining the foreign caller on the owner thread without pumping can deadlock.

Callbacks must be non-null. Priorities outside `Inactive` through `Send` throw
`InvalidEnumArgumentException`. Cancellation applies only before execution
starts: a pre-canceled token throws `OperationCanceledException` without running
the callback, and cancellation that wins while the callback is queued removes
that work. Callback exceptions propagate to the synchronous caller as the
original exception; they do not go through the dispatcher's asynchronous
unhandled-exception route.

The timeout bounds how long the caller waits for the callback to start. If it
expires while the operation is still pending, the operation is atomically
aborted and `TimeoutException` is thrown, so the callback cannot run later. If
the callback has already started, timeout does not interrupt it or release the
caller early; the caller waits for it to finish. An owner-thread timeout below
zero other than `Timeout.InfiniteTimeSpan` is normalized to infinite. The same
negative timeout on a foreign caller throws `ArgumentOutOfRangeException`;
`Timeout.InfiniteTimeSpan` is accepted on either path.

Nested managed pumping preserves synchronous behavior while servicing queued
invocations. If nested waiting fails, cleanup aborts the pending operation so
its callback is not left queued for later execution. `DisableProcessing()`
rejects nested queued invocation on the owner thread with
`InvalidOperationException`; the owner-thread send fast path remains available.

## Validation and scope

The focused suite contains eight tests for all Action and Func overloads,
owner-thread inline and nested calls, priority ordering, argument validation,
negative and finite timeouts, callback exception identity, cancellation,
shutdown cleanup, disabled processing, failed nested waits, and timeout versus
execution races. The suite references the built WindowsBase product assembly.

The public signatures were compared with .NET 10.0.13 reference metadata. The
Release `net10.0` build passed with warnings treated as errors, and all eight
focused tests passed. Whole-file changed-source coverage was 43/43 executable
lines and 22/22 branches. The product assembly measured by the retained run has
SHA-256 `f0d0e5ca95d84a278d54846d8456f6acae345ad6278aed79241fa93e1dd79815`.
This is the earlier modern-only receipt, frozen before the shared helper was
extended for legacy invocation; it does not cover that later extension. The
[legacy validation](../validation/DispatcherLegacyInvoke/README.md) separately
covers all changed modern helper and call-site lines in that extension.

The available official .NET 10.0.12 runtime's active dispatcher path requires native
Windows dispatcher support, which was unavailable in the Linux validation
environment. The metadata comparison establishes the public signature shape;
the behavioral evidence covers RPF's managed implementation. It does not
establish behavior against an active native Windows dispatcher. These canonical
Action and Func overloads are a separate API slice from the legacy `Delegate`
`Invoke` overloads. All ten legacy overloads are now implemented; their argument
packing, exception route, and timeout/abort results are documented in
[Legacy delegate dispatcher invocation](dispatcher-legacy-invoke.md).
