# Dispatcher operation result snapshots

`DispatcherOperation.Result` exposes an operation's completed result without waiting or processing the owner queue. The public object-returning getter is nonvirtual and preserves the WPF reference's nullable-oblivious signature. The typed `DispatcherOperation<TResult>.Result` remains a separate hidden member: it still waits using the established owner-aware mechanism, then propagates its typed task outcome.

```csharp
DispatcherOperation operation = dispatcher.InvokeAsync(static () => 42);
object? pending = operation.Result; // null; the callback has not run

dispatcher.Pump();
object? completed = operation.Result; // the retained boxed integer 42
```

The base getter returns null while Pending or Executing. A successful Action has no result and returns null. Successful generic operations expose their actual reference, null, or value result through the base view; repeated reads retain the same result object, including the box already produced by the protected dispatch hook. Reading a returned delegate does not execute it. Foreign-thread base reads also take a snapshot and do not dispatch owner work.

RPF's base snapshot policy returns null for aborted operations and callbacks that produced no successful result, including faulted callbacks. This does not replace task or typed-result error handling: await and typed Result retain their existing failures, cancellation tokens, and owner-wait behavior. Public XML specifies null before completion but does not fully specify native base-getter fault/cancellation behavior or ordering; those native details remain unverified. Stable value-box identity is an implemented RPF behavior, not a native WPF identity claim.

The existing `BeginInvoke(Delegate, params object[])` entrypoint now preserves the actual `DynamicInvoke` result. It retains its named arguments, null-method validation, null invocation-array policy, shutdown rejection, normal-priority FIFO, nongeneric completion task, and legacy dispatcher exception route. Legacy wrappers continue to expose the existing DynamicInvoke exception wrapper rather than introducing exception unwrapping.

Legacy Delegate admission now queues immediately, like generic Func admission, instead of consulting RPF's timer clock. A custom TimeProvider that throws, changes state on reads, or moves backward can therefore observe different admission/error ordering. A throwing-clock probe records this explicitly: the old route reads the clock and throws before shutdown admission; the new route performs zero admission clock reads, queues while live, and reports shutdown rejection after shutdown. Null-method validation still wins first. TimeProvider is an RPF extension used by timers/delayed work, and native WPF does not expose that constructor; ordinary Action admission and timer/delayed clock handling are unchanged.

The implementation reuses the existing private callback slot for the completed payload. Its private storage type changes from Delegate to object; there are still eight base instance fields, no added fields on typed or internal legacy operations, and one completion source per operation. Completed callbacks and cancellation registrations are released. A returned payload remains owned by its operation, so a callback returning itself correctly remains alive until the result/operation is released. Exceptions can also intentionally retain user objects through their exception graph. Equal allocation counts do not imply unchanged live-object retention.

On the measured Linux .NET 10 runtime, the B baseline and this implementation both allocate 168 B per cached Action queue/pump, 200 B per cached integer Func, and 264 B per cached legacy object-returning delegate. Repeated base reads allocate zero, and raw uninitialized operation instances remain 80 B on this 64-bit runtime. These measurements do not establish a native WPF speed ranking or whole-application memory usage.

The [source-matched validation report](validation/dispatcher-operation-result/REPORT.md) includes the unchanged genuine WPF-reference caller, strict actual SDK admission, 18 focused result cases, existing lifetime coverage, complete runtime/source guards, metadata and nullability receipts, result/callback/exception ownership controls, and allocation observers. Linux execution was available; native Windows/macOS behavior was not run. Other missing Dispatcher members remain separate API work.
