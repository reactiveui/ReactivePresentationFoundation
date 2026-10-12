# Dashboard allocation profile

## Retained binding and layout comparison

The next runtime retains binding-path subscriptions and valid descendant layout, and refreshes style state only when mutation generations change. The unchanged four-window scene was measured on Windows with .NET 10.0.12, Workstation GC, affinity `0x554`, High Performance power mode, eight warmups and twenty iterations. Independent A/B/B/A passes compare the preceding corrected RPF runtime (A) with this runtime (B). No builds, tests or other profiling ran during timing.

| Pass | Binding, 16 sensors (μs) | Layout, 16 sensors (μs) |
|---|---:|---:|
| A1 | 208.3 ±7.52 | 8,544.8 ±126.92 |
| B1 | 75.56 ±1.214 | 23.62 ±0.485 |
| B2 | 81.68 ±1.758 | 23.43 ±0.594 |
| A2 | 215.3 ±3.44 | 8,425.2 ±82.65 |

The complete runtime bundle improves this scene's binding by approximately 2.5–2.8 times and layout by 357–365 times against the preceding RPF runtime. This does not isolate any single change. Raw reports and diagnostic traces are in `artifacts/dashboard-retained-measured-{a1,b1,b2,a2}`.

A fresh twelve-case native WPF/RPF comparison uses the same settings and reports mean ± BenchmarkDotNet error:

| Backend | Sensors | Binding (μs) | Layout (μs) |
|---|---:|---:|---:|
| WPF | 16 | 104.48 ±4.814 | 11.25 ±0.315 |
| RPF | 16 | 78.18 ±2.997 | 19.87 ±0.226 |
| WPF | 64 | 272.25 ±7.944 | 11.79 ±0.309 |
| RPF | 64 | 265.48 ±2.744 | 20.90 ±1.035 |
| WPF | 256 | 953.48 ±47.215 | 11.48 ±0.222 |
| RPF | 256 | 1,067.02 ±21.491 | 17.89 ±0.953 |

RPF binding takes about 25% less time at 16 sensors. The 64-sensor intervals overlap; at 256 sensors RPF takes about 12% longer. Layout remains 1.6–1.8 times slower than native WPF. These Windows .NET 10 measurements establish neither an overall WPF speed advantage nor other runtime or platform results. The twelve-case report is in `artifacts/dashboard-retained-wpf-matrix`; software rendering was not repeated in this run.

GcVerbose traces filtered to `DashboardSession.Execute` contain 1,148/1,147 allocation ticks for B1/B2 Binding and 29/30 for Layout. The leading RPF-owned binding pairing is `BindingValueObserver.RequestChange <= DependencyPropertyChangedEventArgs` (347/351 ticks). Layout's only selected allocations are boxed child enumerators in `Grid.MeasureCore` and `Grid.ArrangeCore` (14/15 and 16/14 ticks). This evidence motivates the subsequent change-argument struct and Grid enumerator changes; it does not measure their performance. All these traces contain zero CPU Sample events. Counts cover warmups and measured invocations, are sampled, and are not normalized per-operation allocation totals. Attribution reports are in `artifacts/dashboard-retained-profile-{a1,b1,b2,a2}.txt`.

The remainder of this document records earlier baselines and experiments.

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

## Baseline source chain and candidate remedies

- `src/RPF.PresentationFramework/FrameworkElement.cs:143`: `GetValue` calls `RefreshResources` on every effective-property read (line 148).
- The refresh at line 575 rebuilds style/trigger state and traverses every visual child (line 602), each refreshing recursively. Layout and render read properties throughout the tree, repeating that work.
- Implicit style/resource lookup uses `TryFindResource` at line 194, searching each ancestor dictionary and the application dictionary.
- `src/RPF.PresentationFramework/ResourceDictionary.cs:142`: every `TryGetValue` calls `Resolve(key, [], ...)`, allocating a HashSet even for a local hit or a dictionary with no merged dictionaries. `Resolve` at line 215 inserts into that set and allocates its buckets/entries.

The baseline suggested caching resource/style freshness using mutation generations or targeted invalidation, and adding local-hit and no-merged-dictionaries fast paths before creating cycle-traversal state. The corrected runtime implements these changes while preserving trigger reevaluation, resource mutations, reverse merged precedence and cycle detection. The source lines above describe the preceding runtime; the repeated timing comparison and post-fix sampled allocation evidence follow.

## Repeated Windows timing comparison

The original runtime (A) and corrected runtime (B) were measured in A1/B1/B2/A2 order for the 16-sensor RPF dashboard. Each pass used eight warmups, twenty measured iterations, fixed affinity `0x554`, High Performance power mode, .NET 10.0.12 and Workstation GC. No other local builds, tests or profiling ran during measurement. Values are BenchmarkDotNet mean ± reported error; diagnostic reruns are excluded from timing.

| Pass | Binding | Layout |
|---|---:|---:|
| A1 | 7.885 ±0.1292 ms | 258.859 ±4.1634 ms |
| B1 | 198.6 ±2.90 μs | 7.5077 ±0.07417 ms |
| B2 | 196.0 ±1.44 μs | 7.8996 ±0.08518 ms |
| A2 | 7.726 ±0.1093 ms | 261.843 ±4.6269 ms |

This runtime change improves this workload by approximately 39–40 times for binding and 33–35 times for layout against the preceding RPF runtime. The two corrected layout passes differ by about 5%; their errors are reported separately rather than pooled. The change includes resource lookup and refresh improvements alongside colour and inherited-property corrections, so it is a comparison of the complete runtime change rather than an isolated single-line experiment.

These results do not establish a speed advantage over native WPF or on other operating systems. The earlier native WPF 16-sensor results were approximately 98 μs for binding and 14 μs for layout, measured in a separate run. A fresh complete matrix is needed for a contemporaneous backend comparison and larger sensor counts. Reports and traces are under `artifacts/dashboard-abba/{A1,B1,B2,A2}`.

## Complete corrected-runtime Windows matrix

All 24 cases completed successfully with the same runtime, affinity, GC mode and iteration settings. The benchmark invalidates root layout before completing layout; native WPF can retain unchanged descendant layout, whereas the portable implementation still performs substantial repeated layout work. Software rendering uses WPF RenderTargetBitmap and the RPF Skia software surface, not GPU presentation. Control shapes, text metrics and complete theme behaviour are not identical, so this is a dashboard workload comparison rather than a pixel-identical rendering comparison.

The table shows mean ± BenchmarkDotNet error. Binding and layout use microseconds; rendering uses milliseconds.

| Backend | Sensors | Binding (μs) | Layout (μs) | Software render (ms) |
|---|---:|---:|---:|---:|
| WPF | 16 | 110.965 ±4.9748 | 12.602 ±1.3087 | 79.4038 ±1.7344 |
| RPF | 16 | 196.521 ±3.5477 | 7,761.495 ±154.0348 | 2.9629 ±0.0141 |
| WPF | 64 | 258.427 ±7.8371 | 10.247 ±0.2587 | 81.3956 ±0.9231 |
| RPF | 64 | 683.085 ±18.8980 | 23,905.911 ±444.1962 | 5.3459 ±0.1194 |
| WPF | 256 | 903.479 ±15.6840 | 10.312 ±0.3464 | 88.2957 ±0.6041 |
| RPF | 256 | 3,419.799 ±98.8547 | 90,595.523 ±1,109.5550 | 15.4819 ±0.1873 |

RPF software rendering is approximately 5.7–26.8 times faster in these cases. Binding is approximately 1.8–3.8 times slower, and layout remains substantially slower. Dispatch distributions overlap for some sensor counts and have sub-microsecond-to-microsecond errors; they do not justify a broad dispatch speed claim. The full report, raw measurements and diagnostic traces are under `artifacts/dashboard-fixed-matrix`. These Windows-only results establish neither mobile/browser performance nor a universal speed advantage over WPF.

## Sampled allocations for the repeated comparison

The post-fix Binding/16 traces contain 19,974 (B1) and 19,972 (B2) qualifying allocation ticks; Layout/16 contains 83,499 (B1) and 83,490 (B2). The top Binding allocations are `BindingValueObserver.ResolvePath <= PropertyChangedEventHandler` (3,180/3,141 ticks) and `DashboardViewModel.remove_PropertyChanged <= Object[]` (3,125/3,105). Layout is led by `FrameworkElement.RefreshResources <= <>c__DisplayClass103_0` (27,922/27,771), `EnsureResourceSubscription <= <>c__DisplayClass103_0` (17,899/18,781), `GetValue <= <>c__DisplayClass103_0` (13,739/13,191), and `Style.CollectValues <= Enumerator<Setter>` (11,995/11,777).

The full attribution output for A1, B1, and B2 is in ignored `artifacts/dashboard-post-profile-all.txt`; B1/B2 top-site output is in ignored `artifacts/dashboard-post-profile.txt`. Neither post-fix trace set has `ResourceDictionary.TryGetValue`/`TryFindResource` allocations of `HashSet<ResourceDictionary>`, its `Entry[]`, or bucket `Int32[]` among the filtered allocation stacks. A1 baseline traces show those three allocations: Binding/16 173,469 + 196,091 + 108,064 ticks; Layout/16 202,730 + 230,101 + 125,956 ticks, respectively. Generic `HashSet` remains in a `Style.CollectValues` frame signature, whose allocated type is `Enumerator<Setter>`; this is not a ResourceDictionary HashSet allocation.

These are sampled stack counts (all post-fix windows exceed the five-tick floor), not proof of zero allocation. Each trace reports zero Sample events, so no CPU share is available. Trace totals cover BDN warmups and measured invocations; BDN invocation counts vary, so raw total trace bytes cannot be treated as per-operation comparisons.
