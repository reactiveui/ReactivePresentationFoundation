# Dispatcher synchronization context

`DispatcherSynchronizationContext` now accepts the canonical `(Dispatcher,
DispatcherPriority)` constructor. `Post` queues callbacks at that priority, and
`CreateCopy` retains both the dispatcher and priority. The existing constructors
continue to use `DispatcherPriority.Normal`.

```csharp
var context = new DispatcherSynchronizationContext(
    Dispatcher.CurrentDispatcher,
    DispatcherPriority.Background);

context.Post(_ => RefreshStatus(), null);
```

The dispatcher argument must be non-null. Priorities from `Inactive` through
`Send` are accepted; other values produce `InvalidEnumArgumentException` through
`Dispatcher.ValidatePriority`.

## Synchronous callbacks

`Send` executes inline when called on the owner thread. A foreign caller queues
the callback at the configured priority and waits for its completion. The owner
must continue pumping its dispatcher while that caller waits. Joining the caller
on the owner thread without pumping can deadlock. An inactive foreign send waits
until shutdown because inactive work does not execute.

Callback failures are offered to the dispatcher's exception filter and unhandled
exception handlers on the owner thread. A handled failure allows `Send` to return;
an unhandled failure is rethrown to the synchronous caller without an aggregate
wrapper. `Post` continues to use the legacy asynchronous exception route.

Shutdown rejects new foreign sends and cancels queued sends, releasing blocked
callers. Depending on whether shutdown wins before admission or after queueing,
the caller receives `InvalidOperationException` or `OperationCanceledException`.

## Handle waits and wait notification

All three constructors request CLR wait notification; `CreateCopy` returns an
independent context with that notification enabled. The declared
`Wait(IntPtr[], bool, int)` override retains the canonical `PrePrepareMethod`
attribute and delegates to `SynchronizationContext.WaitHelper`. It supports
handle waits, wait-any/wait-all, timeouts and runtime argument validation without
processing RPF's managed dispatcher queue. This policy also applies while
`Dispatcher.DisableProcessing()` is active and when this context is explicitly
installed as `SynchronizationContext.Current`.

Handle waits already worked through the inherited implementation before this
change. The additions are the declared override, constructor wait notification,
and canonical oblivious nullable metadata. They do not add native Windows message
or COM pumping, WPF compatibility switches, or automatic context installation
while dispatcher operations run.

## Validation and scope

The seven declared public members (three constructors plus `Send`, `Post`,
`CreateCopy` and `Wait`) match the canonical WindowsBase 10.0.13 declarations and
nullable metadata, including the `Wait` attribute. An unchanged caller compiled
against the genuine reference assembly executes through the actual `net10.0`
WindowsBase facade and RPF implementation. The public official WPF runtime probe
could not initialize its dispatcher on Linux because `user32.dll` was unavailable;
this is no native WPF execution parity claim.

Final targeted verification passed all 11 cases in both the agent run and an
independent root run. Five linked existing test methods produce seven cases;
four additional focused/proof cases cover notification, real handle waits,
non-pumping behavior and the actual loaded product. These are modified-file
checks, separate from hourly broad regression suites. Fresh unfiltered coverage
reports cover all 24 executable lines and both branches in the context file
(100% each); changed executable lines are 2/2 with no new branches. The earlier
filtered preflight is not the acceptance report. Strict Release `net10.0` product
and facade builds both completed with zero warnings and errors. See the
[validation evidence](../validation/DispatcherSynchronizationContextParity/README.md)
for pinned inputs, receipts and runtime limits.

The implementation uses RPF's existing scheduling, operation waiting and
exception-routing machinery; no Microsoft implementation code was imported.
WPF's behavior when an unhandled legacy synchronous failure escapes its native
dispatcher loop still requires native verification; RPF forwards that failure to
the waiting caller after invoking owner-thread exception handlers. These remaining
contracts prevent a full context or dispatcher parity claim.

[Explicit dispatcher frames](dispatcher-frames.md) are delivered separately; their
managed loop does not provide native handle-wait or COM pumping integration.
Owner-thread scopes that suppress managed dispatcher processing are documented
in [Dispatcher processing scopes](dispatcher-processing.md).
