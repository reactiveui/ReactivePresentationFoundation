# Legacy delegate dispatcher invocation

RPF implements all ten canonical legacy `Dispatcher.Invoke` overloads below.
All return `object`; parameter names and `params` are part of the compared
public surface.

```csharp
object Invoke(Delegate method, params object[] args)
object Invoke(Delegate method, TimeSpan timeout, params object[] args)
object Invoke(Delegate method, TimeSpan timeout, DispatcherPriority priority, params object[] args)
object Invoke(Delegate method, DispatcherPriority priority, params object[] args)
object Invoke(DispatcherPriority priority, Delegate method)
object Invoke(DispatcherPriority priority, Delegate method, object arg)
object Invoke(DispatcherPriority priority, Delegate method, object arg, params object[] args)
object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method)
object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg)
object Invoke(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg, params object[] args)
```

The six priority-first overloads have `[Browsable(false)]` and
`[EditorBrowsable(EditorBrowsableState.Never)]`. Comparison with WindowsBase
10.0.13 reference metadata reports 10 expected and 10 actual overloads matching.
It normalizes compiler `NullableContextAttribute(0)`: RPF's explicit oblivious
context is equivalent to the reference's implicit oblivious context. This is a
normalized public-contract comparison, not raw byte or attribute identity.

## Arguments and execution

A null complete `args` array means no arguments. A separate `arg` remains one
argument, including when it is null or an array. Overloads with both `arg` and
`args` prepend the first argument without mutating the caller's array; null or
empty trailing arrays add nothing. Reference results preserve identity, and
void delegates return null. Dynamic invocation rejects wrong argument counts
with `TargetParameterCountException` and incompatible types with
`ArgumentException`.

A null method throws `ArgumentNullException` naming `method`. Out-of-range
priorities throw `InvalidEnumArgumentException` naming `priority`; legacy
invocation also rejects `Inactive` with `ArgumentException`. Omitted priorities
default to `Normal`, as WPF does (`Dispatcher.cs` 1158-1160 and 1209-1211), and
omitted timeouts are infinite.

Owner-thread `Send` executes inline (`Dispatcher.cs` 1275-1305), even with a zero
timeout or after shutdown. Other owner-thread priorities, including the default
`Normal`, queue and wait in a nested dispatcher frame (`DispatcherOperation.cs`
197-200). Foreign calls always queue, including `Send`, and require the owner to
keep pumping. Joining a foreign caller on the owner without pumping can deadlock.
Nested waits restore normal pumping; disabled processing rejects an owner-thread
queued wait (`Dispatcher.cs` 312-314).

Timeout bounds the wait to start. A pending timeout aborts the callback and
returns null; a shutdown-aborted operation also returns null. A started callback
finishes before the caller returns, even after the timeout expires. Negative
timeouts other than `Timeout.InfiniteTimeSpan` normalize to infinite on the
owner and throw `ArgumentOutOfRangeException` naming `timeout` on a foreign
thread. WPF also creates a `CancellationTokenSource` from a queued owner timeout,
so a duration of `TimeSpan.MaxValue` throws `ArgumentOutOfRangeException` naming
`delay`; RPF currently accepts it (see the limits below).

## Exceptions and the shared wait helper

Parameterless `Action`, `DispatcherOperationCallback` and `SendOrPostCallback`
callbacks run directly (`ExceptionWrapper.cs` 67-69 and 86-94), so their failures
keep the original exception type. Other delegates use `Delegate.DynamicInvoke`
(`ExceptionWrapper.cs` 80, 102, 109 and 118), so their failures surface as a
`TargetInvocationException` with the original failure as `InnerException`.
Legacy invocation uses the dispatcher's exception route on inline and queued
paths: `UnhandledExceptionFilter` precedes `UnhandledException`, setting
`RequestCatch = false` suppresses the latter, and `Handled = true` makes Invoke
return null. Unhandled failures propagate to the owner's caller
(`Dispatcher.cs` 2735-2776 and `DispatcherOperation.cs` 534-536).

For a foreign caller, an unhandled failure propagates out of the owner's pump,
and the foreign call returns null. WPF instead leaves the foreign caller blocked,
because an unhandled legacy operation stays `Executing`. This divergence is left
for a user decision.

The shared wait helper has an explicit `throwOnTimeout` policy. Legacy calls
return null for their own pending timeout; [modern Action/Func invocation](dispatcher-invoke.md)
throws `TimeoutException`. This policy does not catch and suppress an unrelated
queued callback's `TimeoutException`. Failed waits abort pending work so it
cannot execute later, while modern cancellation registration and cleanup remain
in the shared helper.

## Evidence and limits

The [focused validation](../validation/DispatcherLegacyInvoke/README.md) runs
eight tests against the actual built RPF product DLL. Windows builds of the
product and this harness completed with zero warnings and errors. The retained
receipt reports 29/29 executable lines and 10/10 branches (100%) across the whole
new legacy source file and all changed modern helper/call-site lines. It predates
the tests added for single-argument callbacks, processing-disabled waits and
foreign failures, and it was not regenerated for this change. This is not
whole-Dispatcher coverage.

These results describe RPF, checked against WPF source and a throwaway native
WPF probe on Windows (`net10.0-windows`, kept outside this repository). The probe
confirmed the default Normal priority, owner and foreign ordering behind pending
Send and Normal work and ahead of Background work, zero-timeout abort, raw and
wrapped unhandled failures, handled events, processing-disabled waits, and
single-argument callbacks. It did not cover shutdown behaviour or the timeout
abort of a started callback. Two divergences from WPF remain, and both are left
for a user decision: after an unhandled foreign failure WPF leaves the foreign
caller blocked while RPF returns null, and RPF accepts a `TimeSpan.MaxValue`
queued timeout that WPF rejects with `ArgumentOutOfRangeException` naming `delay`.

The official managed runtime 10.0.12 could not exercise an active dispatcher on
Linux because `user32.dll` was unavailable, and the reference metadata comparison
used 10.0.13. Public sources and these limits are recorded in
[public-contract-evidence.txt](../validation/DispatcherLegacyInvoke/records/public-contract-evidence.txt).
