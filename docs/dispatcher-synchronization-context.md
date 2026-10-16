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

## Validation and scope

The focused tests cover constructor validation, configured post/copy ordering,
inline owner sends, handled failures, foreign callback ownership and ordering,
original exception identity, and shutdown release. They use bounded thread waits
and keep owner-thread pumping synchronous before asynchronous assertions.

Validation on Linux with the pinned .NET SDK: the Release `net10.0` WindowsBase
test build passed with no warnings or errors, all seven focused context cases
passed, and the full WindowsBase suite passed 650 tests with none skipped.

The implementation was compared with the public
[WPF context source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/DispatcherSynchronizationContext.cs)
on 16 October 2026. No native WPF execution comparison was performed. The changes
are independently implemented using RPF's existing scheduling, operation waiting
and exception-routing machinery; no Microsoft implementation code was imported.
This slice does not implement WPF's overridden handle-wait API, CLR wait notification,
compatibility switches, dispatcher frames, or automatic synchronization-context
installation during operation execution. WPF's behavior when an unhandled legacy
synchronous failure escapes its native dispatcher loop also requires native
verification; RPF forwards that failure to the waiting caller after invoking
owner-thread exception handlers. These remaining contracts prevent a full context
or dispatcher parity claim.

[Explicit dispatcher frames](dispatcher-frames.md) are delivered separately; their
managed loop does not provide native handle-wait or COM pumping integration.
Owner-thread scopes that suppress managed dispatcher processing are documented
in [Dispatcher processing scopes](dispatcher-processing.md). Their managed
guards do not add native message pumping or COM integration to this context.
