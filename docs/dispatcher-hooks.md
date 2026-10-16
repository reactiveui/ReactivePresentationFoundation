# Dispatcher hooks

`Dispatcher.Hooks` returns a stable, lazily created `DispatcherHooks` instance.
Its six events observe actual managed queue and execution transitions. Obtain it
from the dispatcher whose work you want to observe:

```csharp
using System.Windows.Threading;

var dispatcher = Dispatcher.CurrentDispatcher;
DispatcherHookEventHandler started = (sender, e) =>
    Console.WriteLine($"{e.Operation.Priority}: {e.Operation.Status}");
dispatcher.Hooks.OperationStarted += started;
try
{
    dispatcher.BeginInvoke(() => Console.WriteLine("work"));
    dispatcher.Pump();
}
finally
{
    dispatcher.Hooks.OperationStarted -= started;
}
```

Operation events use `DispatcherHookEventHandler(object sender,
DispatcherHookEventArgs e)`. The arguments expose the original `Operation` and
its `Dispatcher`. `DispatcherInactive` uses `EventHandler` and `EventArgs.Empty`.
For all six events, `sender` is the owning `DispatcherHooks` instance.
Subscriptions retain their targets until removed.

| Event | Managed notification boundary |
| --- | --- |
| `OperationPosted` | After accepted enqueue, synchronously on the posting thread, outside the queue gate. |
| `OperationPriorityChanged` | After a successful priority change and queue rekey of an owned pending operation, synchronously on the changing thread. |
| `OperationStarted` | On the owner thread after status becomes `Executing`, before the callback. |
| `OperationCompleted` | On the owner thread after terminal status and task completion, including execution faults. |
| `OperationAborted` | After successful cancellation wins and the task is canceled, synchronously on the mutating thread once published. |
| `DispatcherInactive` | On the owner thread when processing observes a transition into quiescence. |

A same-priority assignment, a terminal operation, a missing queue identity, or
shutdown does not produce `OperationPriorityChanged`. Cancellation before
publication stages the abort hook until after the posted notification attempt.
An explicit abort from inside a posted handler remains synchronous and can
therefore nest its abort notification. Concurrent published mutations have no
global notification ordering guarantee; only one terminal transition wins.

Handlers run outside dispatcher queue and subscription locks. Reentrant posting,
priority changes, aborts, and subscription changes are supported. Each raise uses
an ordinary multicast snapshot: subscription changes affect later raises, and a
throwing handler stops the remaining handlers in that snapshot. Reentrancy can
nest notifications, so a trace need not be a flat sequence.

A posted-handler exception propagates to the posting caller while the accepted
operation remains queued. A started-handler exception skips the callback and
faults its task. Completion and abortion hooks are still attempted if the
corresponding per-operation terminal event throws; the earlier error is
preserved. Execution notification failures use the existing dispatcher owner
unhandled-exception route. A completed-handler failure does not undo an already
completed task. Keep observation handlers short and handle their own failures
when observation must not interrupt the caller or processing loop.

Inactivity is reported once per quiescent period across `Pump`, operation waits,
frames, and `Run`. Executing runnable work allows a later inactivity transition.
Inactive-priority work and future delayed work alone do not repeatedly announce
idle. Processing rechecks runnable work after idle handlers, so a handler can
post work for the same processing loop. No idle notification is emitted after
shutdown begins.

Timer ticks use the same posting and execution path. A pending tick is visible
to hooks; stopping the timer or changing its interval can abort that pending
operation. Timer state is updated before abort notification, allowing reentrant
handlers to observe the new state. These hooks describe managed dispatcher work,
not native window messages or COM pumping.

## Validation and limits

The public hook surface matches all 35 selected metadata entries from
`Microsoft.WindowsDesktop.App.Ref` 10.0.13 on both actual NET10 and NET8 product
assemblies, including accessor attributes and effective oblivious nullability.
The public event-args constructor stores its argument without a null guard;
passing null leaves `Operation` null and accessing `Dispatcher` throws
`NullReferenceException`. This is an explicit managed policy.

An unchanged caller compiled against the genuine 10.0.13 reference executes all
six hooks through the actual NET10 `WindowsBase` facade. NET8 validates the
actual `RPF.WindowsBase` implementation and its conditional pooled rekey path.
The separate NET8 facade build failed with CS0433 for duplicate `ModifierKeys`;
there is no NET8 facade binary compatibility claim.

Each of four separate runs passes 23/23 tests. Agent NET10 coverage is 136/137
changed executable lines and 88/88 branches; independent root NET10 is 135/137
and 88/88. Agent NET8 is 144/145 and 90/90; independent root NET8 is 143/145 and
89/90. Every line and branch result meets the 98% threshold. These are separate,
unmerged changed-code reports, not whole-product coverage.

The official public `CurrentDispatcher`/`Hooks` runtime probe fails during
initialization because `user32.dll` is unavailable. Reference metadata and XML
establish the API contract; the event behavior above is managed RPF policy,
without an observed native WPF behavior parity claim. See the
[validation guide](../validation/DispatcherHooks/README.md) for actors, receipts,
and reproduction details.
