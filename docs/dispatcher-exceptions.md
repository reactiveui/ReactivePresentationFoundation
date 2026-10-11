# Dispatcher callback failures

The portable dispatcher exposes failures from queued callbacks through two paths. Await the public operation task when using `InvokeAsync`. Subscribe to dispatcher exception events for legacy `BeginInvoke` work, including `DispatcherTimer` ticks, sequencer callbacks and `DispatcherSynchronizationContext.Post` callbacks.

This guide describes the portable backend. Applications selecting `WindowsWpf` continue to use Microsoft WPF.

## Choose the failure boundary

| Scheduled work | Where an application observes a callback failure |
| --- | --- |
| `InvokeAsync` | The returned operation's `Task`; dispatcher exception events are not raised |
| `BeginInvoke`, timer ticks, sequencer work and synchronization-context `Post` | `UnhandledExceptionFilter`, then `UnhandledException` when the filter permits handling |

An `InvokeAsync` caller can catch the failure by awaiting its operation. The running UI host must continue servicing the dispatcher queue:

```csharp
try
{
    await dispatcher.InvokeAsync(() =>
    {
        throw new InvalidOperationException("The requested update failed.");
    }).Task;
}
catch (InvalidOperationException exception)
{
    Console.Error.WriteLine(exception);
}
```

For legacy callbacks, register the handler on the application's dispatcher:

```csharp
dispatcher.UnhandledException += (_, e) =>
{
    Console.Error.WriteLine(e.Exception);
};
```

The event runs on the dispatcher owner thread. Its sender and `e.Dispatcher` identify that dispatcher, and `e.Exception` is the original callback exception. The example reports the failure and leaves it unhandled. Set `e.Handled = true` when the application has recovered and can continue; remaining queued operations then run during the same pump. Otherwise the original exception escapes portable `Pump()`. The pump can process remaining work on a later call.

Operations release their callback and cancellation registration before publishing a legacy failure. Their public task also records the failure in this portable implementation. Use the event route to observe timer and sequencer failures because those operations do not expose their private tasks to application code. See [dispatcher shutdown](dispatcher-shutdown.md) for resource cleanup when dispatching ends.

## Filter a failure before handling

`UnhandledExceptionFilter` runs first. `RequestCatch` starts as true. Setting it false bypasses `UnhandledException` and lets the original failure escape the pump:

```csharp
dispatcher.UnhandledExceptionFilter += (_, e) => e.RequestCatch = false;
```

A false decision wins across the event's subscribers. If an earlier handler sets `RequestCatch` to false, a later handler setting it to true cannot reverse that decision. This supports the public contract's debugging use case.

A timer callback that throws without stopping its timer leaves it enabled, but
the current tick does not rearm it: rearming follows the callback and is not reached when it throws.
Handling the exception at the dispatcher does not resume that timer. This matches
the ordering in [WPF's DispatcherTimer implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/DispatcherTimer.cs).
Animation callbacks also finish publishing the other subscribers and clocks in
the current tick before their first failure enters this route.

## Verification and remaining limits

Earlier Linux verification covered propagation, event identity and owner-thread delivery, handled continuation, competing filter decisions, task-only asynchronous faults, callback release and cancellation. Its former claim that a throwing timer callback automatically rearms is superseded by the current implementation and WPF source. The GTK callback-failure fixture now uses a separate one-shot failing timer so its automation timer can continue after the dispatcher handles the exception. Windows and macOS runtime comparisons of this behavior remain unverified.

On 7 December 2026, the current RPF source-built .NET 11 timer parity fixture
passed all 14 cases on Windows and Fedora 45, including a handled throwing tick
that leaves the timer enabled without a pending operation. The Windows coverage
run recorded 93 of 111 timer lines and 29 of 44 branches; this is not a genuine
Windows WPF runtime comparison.

Synchronous `Dispatcher.Invoke` overloads, `DispatcherHooks`, nested dispatcher frames, generic operations, foreign-thread synchronous `Send` and WPF Application-level exception forwarding remain absent. The existing synchronization-context `Send` requires owner-thread access and executes directly. Exact filter/handler exception behavior, reentrancy, `Handled` setter interactions across subscribers and native legacy-operation task outcomes still need Windows comparison tests.

The event/type shapes were checked against public WindowsBase reference metadata and selected public XML. The sticky filter decision follows the official [RequestCatch remarks](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcherunhandledexceptionfiltereventargs.requestcatch); the documented legacy route is [Dispatcher.UnhandledException](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcher.unhandledexception). The implementation was independently authored without Microsoft implementation/private sources or guide-repository code.
