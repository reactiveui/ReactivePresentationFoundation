# Dispatcher operations

RPF implements the WPF `Dispatcher.InvokeAsync<TResult>` overloads and `DispatcherOperation<TResult>` for callbacks that return a result. Existing WPF source can keep these calls unchanged:

```csharp
DispatcherOperation<int> operation = Dispatcher.CurrentDispatcher.InvokeAsync(
    () => CalculateVisibleItemCount(),
    DispatcherPriority.Background,
    cancellationToken);

int count = await operation;
```

The one-, two-, and three-argument overloads have the WPF signatures. The operation exposes its actual `Dispatcher`, a typed `Task<TResult>`, `Result`, and typed awaiter. Casting it to `DispatcherOperation` exposes the same task instance. Both operation classes remain extensible according to WPF metadata: neither is sealed, neither introduces a public or protected constructor, and the protected virtual `InvokeDelegateCore()` slot dispatches the callback.

Callbacks execute on the dispatcher's owner thread in priority order, preserving FIFO order within a priority. Canceling before execution aborts the operation and cancels its task. Cancellation cannot steal a callback that has started executing. Shutdown cancels pending typed work. A callback exception faults its task with the original exception; `InvokeAsync` does not route it through the legacy `UnhandledException` event. Awaiting completion observes `Completed` or `Aborted`, never a still-executing successful callback.

Cancellation from a supplied token preserves that token in `TaskCanceledException.CancellationToken`; explicit `Abort()` and shutdown use the default token. This follows the standard .NET task cancellation contract; its exact native WPF token identity has not been compared here.

`Wait()` and `Wait(TimeSpan)` support synchronous callers. On the owner thread they process eligible work, including a nested wait from another callback. They restore the surrounding pump state when they return or fail. Waiting for the currently executing operation on its own thread throws `InvalidOperationException`. A foreign thread waits without executing owner callbacks. Inactive work stays inactive; a finite timeout can return `Pending`. Timeouts use actual monotonic elapsed time even when an RPF custom timer clock is paused. They are checked between dispatched callbacks and cannot interrupt a callback already running. Zero timeout does not dispatch work, `Timeout.InfiniteTimeSpan` waits indefinitely, and other negative durations are rejected. Large positive durations are handled without millisecond overflow.

`Wait` returns operation status. Typed `DispatcherOperation<TResult>.Result` waits using the same owner-aware mechanism and then propagates cancellation or the original callback exception. Prefer `await` in application code: synchronous owner waits can run other queued callbacks before returning. This behavior was implemented from the public reference declarations and documented contracts; native WPF comparison of ambiguous wait/fault details remains outstanding.

The normal application host drives the queue. `Pump()` and the `TimeProvider` constructor are existing RPF host/testing extensions; ordinary WPF application code does not need to call them. The cancellation-only `InvokeAsync(Action, CancellationToken)` overload is also an RPF extension. Use WPF's three-argument overload when maintaining source that must also compile directly against WPF.

## Validation and scope

The focused suite exercises real result values and reference identity, task identity, priority/FIFO order, nested pumping, owner and foreign waits, timeout validation, callback failures, shutdown, cancellation admission and execution races, terminal status publication, and callback/registration lifetimes in both ownership directions. A caller compiled against Microsoft's public WPF reference assemblies runs unchanged against the RPF facade in an isolated load context. Measurements use the same C# actor against frozen baseline and current products; timings are diagnostics rather than a native-WPF performance certification.

On the Linux .NET 10 runtime, after 20,000 warm-up operations, 200,000 cached-callback queue-and-pump operations allocated:

| Callback | Earlier RPF | Canonical API implementation | After allocation optimization |
| --- | ---: | ---: | ---: |
| `Action` | 200 B/operation | 208 B/operation | 168 B/operation |
| `Func<int>` | API unavailable | 240 B/operation | 200 B/operation |

The actual owner reference costs 8 bytes per operation. Each operation allocates one completion source, including the generic case. Integer results include boxing through the canonical protected `object`-returning hook. Completed operations release their cancellation registration in both directions: a retained source does not retain the terminal operation, and a retained successful or faulted operation does not retain the unused source. A canceled task deliberately retains its supplied cancellation token. This measurement covers the warmed queue-and-pump operation, including operation/task allocation; it does not describe an entire application's memory usage. The original isolated worker passed its 164-case WindowsBase suite.

The subsequent optimization creates the registration gate only when a token can cancel. It saves 40 bytes per default-token operation relative to the canonical API implementation: about 19.2% for Action and 16.7% for the measured integer callback. Cancellable operations retain synchronized registration and cleanup. No public declarations or object fields are added. The [allocation and compatibility evidence](validation/dispatcher-optimization-root-independent/README.md) preserves the same allocation actor, unchanged public metadata, genuine WPF callers and cancellation-source lifetime observations. Shared-host timings do not establish a CPU improvement. The [latest integration](validation/dispatcher-optimization-root/README.md) separately tests the composed application-lifetime changes.

Integration over canonical parent `990090c4b1ae26272dd070d9a23b593b48fa8318` passes the freshly rebuilt 196-case WindowsBase suite, 1,488 presentation cases, and 159 Skia cases. The existing dispatcher-lifetime implementation and tests remain intact. The [current integration records](validation/dispatcher-current-integration/README.md) distinguish these source-matched results from the original isolated worker's 164-case suite.

See the [C# measurement application](../benchmarks/DispatcherOperations.Measurements/README.md) and [recorded validation](validation/dispatcher-operations/README.md) for the inputs, raw outcomes, and limits.

The [current main integration](validation/dispatcher-api-root/README.md) adds the
preceding dependency-property identity/callback fixes and WPF's awaiter browsing
attributes. All three actors are freshly rebuilt: 203 WindowsBase, 1,488
presentation and 159 Skia cases pass. A direct genuine-reference comparison
checks 21 selected declaration/nullability/attribute rows, including both
awaiter methods. These current results are distinct from the historical worker
counts above. The existing nongeneric `Task` return annotation remains more
specific than WPF's nullable-oblivious metadata and is recorded as separate debt.

The separately delivered [completion/abort events](dispatcher-operation-events.md) preserve task identity and deliver terminal notifications outside internal locks. Remaining work includes mutable operation priority with actual queue reordering, the remaining synchronous/legacy invocation overloads, dispatcher frames/hooks, and full native lifecycle comparison. Windows and macOS execution has not been verified in this Linux environment. No WebBrowser implementation is involved.

The operation status values now match the WPF public reference metadata: `Pending = 0`, `Aborted = 1`, `Completed = 2`, `Executing = 3`. Earlier RPF builds had the last two values reversed. Rebuild applications and libraries compiled against those earlier RPF enum constants; enum values are embedded in consumer binaries. Existing WPF-compiled consumers already embed the correct constants. The unchanged WPF fixture detected this mismatch even though source tests rebuilt against the earlier RPF enum could not.

The new generic dispatcher signatures and operation members preserve WPF's nullable-oblivious public reference contract. A nullable-enabled application can forward `Func<TResult>?` through the same generic overloads without new compiler warnings; runtime null argument validation is unchanged. Internal implementation bodies keep nullable analysis enabled. The [strict SDK/source admission probe](validation/dispatcher-operations/nullable/README.md) records the actual before/after compiler results and unchanged caller execution.

The nongeneric [Result snapshot](dispatcher-operation-result.md) is now available separately. It returns null before completion without waiting or pumping; generic Result retains the behavior described above. The existing legacy Delegate entrypoint also preserves its actual returned payload. See that guide for result ownership, custom TimeProvider admission differences, and native fault/cancellation limits.
