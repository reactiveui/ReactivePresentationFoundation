# Dispatcher operation events

`DispatcherOperation.Completed` and `Aborted` use the WPF `EventHandler` API, including on typed operations. Existing WPF source can subscribe without edits. `Completed` follows the completed operation status, including when a task-returning callback faults; `Aborted` follows a successful pending-operation abort. The task is settled before handlers run, so a handler can inspect its status or typed result.

Handlers run on the thread that wins completion or abortion. Subscriptions do not replay past events. An eligible handler snapshot is fixed when the operation becomes terminal: later subscription changes do not change that delivery. Normal multicast ordering applies and the first throwing handler stops later handlers. Persistent subscriptions retain their targets until removed or the operation is collected; unsubscribe when a longer-lived operation should release a listener.

An abort-handler exception reaches the abort caller after cancellation cleanup. A completion-handler exception uses the dispatcher exception route; an existing legacy callback failure remains authoritative when both fail. Handler failures do not replace the task's callback result, exception or cancellation. Shutdown drains pending operations outside the queue lock, attempts all cleanup, and retains the first error. Timer registration removal uses instance identity, and a reentrant timer restart during abortion remains registered.

These are tested portable RPF policies. Late subscription, exception ordering and other edge policies still require comparison on native Windows WPF. Linux managed checks do not certify native Windows, macOS or mobile behavior. Mutable operation priority remains separate work.

On the local x64 allocation probe, ordinary operations retain eight base fields, an 80-byte raw instance, and warmed totals of 168 bytes for an action or 200 bytes for a typed operation. The first nonnull subscription adds a 104-byte lazy carrier; add/remove with an existing carrier allocates zero bytes for cached single handlers. The measured subscribed-abort scenario totals 352 bytes, including existing cancellation completion costs. Multicast delegate changes can allocate. CPU samples varied substantially on the shared host, so no speed improvement is claimed.

See the [current integration](validation/dispatcher-operation-events-root/README.md), [isolated validation and limitations](validation/dispatcher-operation-events/REPORT.md), and [portable C# fixture](../validation/DispatcherOperationEvents/README.md).
