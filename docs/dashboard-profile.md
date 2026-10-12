# Dashboard allocation profile

Baseline evidence: the completed 24-case `BenchmarkDotNet.Artifacts/results/RPF.Dashboard.Benchmarks.DashboardBenchmarks-report-github.md`, .NET 10.0.12, Workstation GC, fixed affinity, 8 warmups and 20 iterations. RPF Binding/16: 7,849.197 ±77.5261 μs versus WPF 97.654 ±4.1712 μs; RPF Layout/256: 4,007,570.568 ±68,629.6150 μs versus WPF 11.634 ±1.2515 μs. These are baseline results, not post-fix claims.

## Method and limits

A throwaway C# file-based application outside the repository uses Microsoft.Diagnostics.Tracing.TraceEvent 3.2.8, `TraceLog.CreateFromEventPipeDataFile`, `GCAllocationTickTraceData.AllocationAmount64`, and each allocation event's `CallStack()`. Only stacks containing `DashboardSession.Execute` qualify. This excludes startup, initialization (including its direct Binding/Layout calls), teardown, and benchmark driver allocations. The nearest `System.Windows.*`, `OperationsDashboard.*`, or `RPF.*` stack frame receives the allocation-type pairing. JIT inlining can make the enclosing `TryFindResource` frame own allocations physically implemented by `ResourceDictionary.TryGetValue`.

Values below are estimated sampled bytes across the entire qualifying trace, including benchmark warmups and measured invocations. They are not bytes per operation and cannot be compared between backends as per-op allocation totals: BDN chooses different invocation counts. Every highlighted grouping has far more than five ticks. A zero-tick DispatchControl region means below the sampling floor, not proven allocation-free.

All 24 traces contain zero Sample events. GcVerbose allocation stacks identify allocating call paths; they do not measure CPU time. No focused CPU share, leaf-time percentage, or CPU bottleneck attribution can be claimed from these traces. A CPU/sample-profiler capture is needed for that claim; generated speedscope output is not evidence of CPU samples being present.

## Measured RPF work

| Work | Sensors | Execute estimated bytes | Allocation ticks |
|---|---:|---:|---:|
| Binding | 16 | 55,009,966,160 | 516,033 |
| Binding | 64 | 57,766,739,624 | 541,894 |
| Binding | 256 | 59,556,497,000 | 558,683 |
| Layout | 16 | 62,945,851,664 | 590,477 |
| Layout | 64 | 110,544,205,136 | 1,036,982 |
| Layout | 256 | 424,696,779,440 | 3,983,955 |
| SoftwareRender | 16 | 90,225,317,328 | 846,377 |
| SoftwareRender | 64 | 55,470,541,640 | 520,353 |
| SoftwareRender | 256 | 33,553,341,784 | 314,757 |

All three DispatchControl traces had zero qualifying allocation ticks.

For Layout/256, nearest owned `FrameworkElement.TryFindResource` pairs:

| Allocated type | Estimated bytes | Ticks |
|---|---:|---:|
| ResourceDictionary HashSet Entry[] | 163,298,541,192 | 1,531,854 |
| HashSet<ResourceDictionary> | 144,125,880,656 | 1,352,005 |
| Int32[] (HashSet buckets) | 90,418,070,760 | 848,184 |

These three types account for 93.68% of the measured allocation estimate. They also dominate Binding/16: respectively 20,941,073,600 bytes/196,442 ticks; 18,432,120,848/172,907; 11,528,244,792/108,143 (92.53% combined). Secondary Layout/256 sites: `RefreshResources <= <>c__DisplayClass99_0` 12,665,882,984 bytes/118,815 ticks; `Style.CollectValues <= Enumerator<Setter>` 3,404,438,760/31,936; `RefreshResources <= Enumerator<Visual>` 2,811,321,240/26,372. Closure generated names should not be interpreted as a precise source location without PDB/IL attribution.

WPF qualifying traces provide context: Binding/16 319,155,032 bytes/2,996 ticks; Binding/64 875,753,728/8,220; Binding/256 2,367,025,808/22,208. Layout traces have 114–116 qualifying ticks (~13 MB each), versus millions of RPF ticks. This is a workload allocation shape comparison, not normalized per-operation evidence.

## Concrete source chain and candidate remedies

- `src/RPF.PresentationFramework/FrameworkElement.cs:143`: `GetValue` calls `RefreshResources` on every effective-property read (line 148).
- The refresh at line 575 rebuilds style/trigger state and traverses every visual child (line 602), each refreshing recursively. Layout and render read properties throughout the tree, repeating that work.
- Implicit style/resource lookup uses `TryFindResource` at line 194, searching each ancestor dictionary and the application dictionary.
- `src/RPF.PresentationFramework/ResourceDictionary.cs:142`: every `TryGetValue` calls `Resolve(key, [], ...)`, allocating a HashSet even for a local hit or a dictionary with no merged dictionaries. `Resolve` at line 215 inserts into that set and allocates its buckets/entries.

Measured candidates, in priority order: cache resource/style freshness using mutation generations or targeted invalidation so unchanged reads do not recursively refresh the subtree; preserve trigger reevaluation and style/resource mutation behavior. Add local-hit and no-merged-dictionaries fast paths before creating cycle-traversal state; preserve reverse merged precedence and cycle detection. Rerun matching baseline/fix/baseline cases with errors, then GcVerbose attribution to prove the HashSet and recursive-refresh allocation reduction. These are proposed remedies, not measured improvements yet.
