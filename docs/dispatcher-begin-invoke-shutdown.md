# Queued dispatcher shutdown

`Dispatcher.BeginInvokeShutdown(DispatcherPriority priority)` queues `InvokeShutdown` through the portable dispatcher's ordinary priority queue. It returns `void`; shutdown flags and events change when the owner executes the queued callback. Even `Send` is queued.

```csharp
dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
```

Active priorities (`SystemIdle` through `Send`) follow descending priority and FIFO ordering within a priority. Work ahead of shutdown can execute; remaining work is aborted when shutdown starts. Duplicate queued shutdown requests are drained with that remaining work. `Inactive` is accepted but never selected by the pump; another shutdown can cancel that pending request.

Invalid enum values, including `Invalid`, throw `InvalidEnumArgumentException` with parameter name `priority` before queue admission. This validation also precedes rejection after shutdown. A valid request made after shutdown starts throws `InvalidOperationException`, including requests from shutdown event handlers.

A foreign thread can enqueue a request, but the dispatcher owner executes it and raises shutdown events. `DisableProcessing()` permits enqueueing while preventing pumping; the pending request runs after processing resumes. `DispatcherLifetime.PreventShutdown` is checked when the callback executes, not when it is queued. If lifetime protection rejects shutdown, flags stay unset and the callback fails through existing operation exception handling; release the scope and submit a new request to retry.

The callback uses the existing `InvokeShutdown` cleanup and exception policy. Shutdown event failures still allow pending work to be reclaimed and shutdown to finish before the failure is reported. A queued active request also stops `Dispatcher.Run()` through its existing frame shutdown behavior.

## Contract and validation

The public signature and XML documentation were checked against `Microsoft.WindowsDesktop.App.Ref` **10.0.13** (`WindowsBase.dll`). The contract is public `void BeginInvokeShutdown(DispatcherPriority priority)`. Its enum parameter is a nonnullable value type; neither parameter nor return has reference-type nullability. The reference's implicit oblivious context and an explicit `NullableContextAttribute(0)` are normalized by the metadata check.

The strict actual WindowsBase build completed with **0 warnings and 0 errors in 19.83 seconds**. Ten focused tests passed against the frozen actual product actor, and an independent root rerun passed all ten. The root changed-code gate covered **3/3 executable lines** in the entire new handwritten file; **0/0 branches means N/A**, not a branch coverage percentage. The gate threshold is 98%.

An unchanged caller compiled against official 10.0.13 references executed through the actual `WindowsBase` facade and actual RPF product dependencies. Its before/after hash matched. This establishes the exercised binary call and portable behavior, not native Windows `user32` runtime equivalence. No Microsoft implementation bodies were inspected.

See the [validation README](../validation/DispatcherBeginInvokeShutdown/README.md) for actor identities, evidence boundaries, and safe reproduction commands.
