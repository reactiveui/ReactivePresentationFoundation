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
default to `Send`, and omitted timeouts are infinite.

Owner-thread `Send` executes inline, even with a zero timeout or after shutdown.
Other owner-thread priorities use a nested managed pump. Foreign calls always
queue, including `Send`, and require the owner to keep pumping. Joining a foreign
caller on the owner without pumping can deadlock. Nested waits restore normal
pumping; disabled processing rejects an owner-thread queued wait.

Timeout bounds the wait to start. A pending timeout aborts the callback and
returns null; a shutdown-aborted operation also returns null. A started callback
finishes before the caller returns, even after the timeout expires. Negative
timeouts other than `Timeout.InfiniteTimeSpan` normalize to infinite on the
owner and throw `ArgumentOutOfRangeException` naming `timeout` on a foreign
thread.

## Exceptions and the shared wait helper

RPF uses `Delegate.DynamicInvoke`, so callback failures retain a
`TargetInvocationException` wrapper and the original failure as `InnerException`.
Legacy invocation uses the dispatcher's exception route on inline and queued
paths: `UnhandledExceptionFilter` precedes `UnhandledException`, setting
`RequestCatch = false` suppresses the latter, and `Handled = true` makes Invoke
return null. Unhandled failures propagate to the caller.

The shared wait helper has an explicit `throwOnTimeout` policy. Legacy calls
return null for their own pending timeout; [modern Action/Func invocation](dispatcher-invoke.md)
throws `TimeoutException`. This policy does not catch and suppress an unrelated
queued callback's `TimeoutException`. Failed waits abort pending work so it
cannot execute later, while modern cancellation registration and cleanup remain
in the shared helper.

## Evidence and limits

The [focused validation](../validation/DispatcherLegacyInvoke/README.md) runs
eight tests against the actual built RPF product DLL. Strict product, metadata,
and test builds completed with zero warnings and errors. The retained receipt
reports 29/29 executable lines and 10/10 branches (100%) across the whole new
legacy source file and all changed modern helper/call-site lines. This is not
whole-Dispatcher coverage.

These are tested RPF behaviors, not demonstrated equivalence to an active native
Windows dispatcher. The available official managed runtime was 10.0.12; its
active dispatcher could not run on Linux because `user32.dll` was unavailable.
The separate reference metadata comparison used 10.0.13. In particular, native
WPF exception wrapping and timeout/abort results were not verified. Public
sources and these limits are recorded in
[public-contract-evidence.txt](../validation/DispatcherLegacyInvoke/records/public-contract-evidence.txt).
