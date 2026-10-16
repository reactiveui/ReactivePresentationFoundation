# Dispatcher events current integration

Parent `36674ea9a290e58c37da49c849952f8d474aadc7` includes the current
DispatcherObject declarations, Result and property-system compatibility work.
This composes the independently reviewed event implementation on that parent.
No browser, native or signing source changes.

Two canonical events and four accessors admit unchanged WPF subscriptions.
The same physical caller produces four CS1061 errors through the actual SDK on
the preceding closure, then builds with zero warnings/errors on the current
closure. WindowsBase, its facade and PresentationFramework build normally with
zero warnings/errors. Core, System.Xaml and the already validated
PresentationCore remain source/product controls. All 18 DLL/PDB/XML products
are guarded together.

The [independent current gate](../dispatcher-operation-events-root-independent/README.md)
replays original genuine and fresh SDK callers, canonical metadata, stable task
and Result controls, layout/allocation and live-thread lifetime probes. The
[isolated report](../dispatcher-operation-events/REPORT.md) preserves its
initial Result-only baseline and later Freezable composition separately. Its
[final peer review](../dispatcher-operation-events-independent/FINAL.md)
accepts that scoped implementation, without claiming native edge policies.

Terminal delivery follows task settlement and uses an immutable snapshot
outside internal locks. Shutdown attempts all captured ordinary/delayed
operations and timers despite handler errors. Identity-only timer removal and
clearing pending work before abortion preserve nested restarts. Five shutdown,
thirteen terminal-policy and seven cutoff/race cases provide 25 new tests;
bounded overlap stress is not exhaustive interleaving coverage.

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 283 | 0 / 0 |
| Presentation | 1,512 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,954** | **0 / 0** |

The WindowsBase actor was freshly compiled by the worker from byte-identical
current test sources, including the three new files. It is retained and replayed
here; Presentation and Skia remain the preceding source-compatible actors.
All current 244 combined WB/PF test-source inputs match the worker ledger.
Actor identities, TRX counters/hashes, 538 selected producer/schema/template
inputs, caller bytes and staged runtime guards accompany the current record.
Every process exits zero with maximum parallelism two. Full runtime ledgers
and reports remain local; their hashes are retained here.

The private completion slot intentionally loses InitOnly and its declaration
moves after the readonly Boolean. This does not assert private metadata
identity. Eight base fields, 80 B raw instances, default Action/typed costs of
168/200 B and zero-allocation cached Result access remain controls. The first
nonnull subscription pays a 104 B carrier; cached single-handler add/remove on
an existing carrier costs zero, while multicast edits may allocate. Six lifetime
scenarios distinguish persistent subscriber ownership from collection after
removal and operation collection while a task and dispatcher thread remain
alive. The shared-host CPU samples do not justify a speed claim.

See the [user guide](../../dispatcher-operation-events.md) and
[C# validation projects](../../../validation/DispatcherOperationEvents/README.md).
Native Windows ordering/exception/late-subscription comparisons, macOS
execution, mutable priority and the complete Dispatcher API remain pending.
`run.sh.txt` records commands; `files.sha256` covers payloads except itself.

Before publication, main advanced to `bcd35778`, a coauthor browser-guide
clarification. It was pulled and preserved without editing that component.
All 538 selected producer inputs and 244 test-source hashes still match.
Execution remains the 36674ea9 composition; publication-parent and continuity
ledgers identify the later parent. No rebuild is claimed for a documentation-only
upstream change.
