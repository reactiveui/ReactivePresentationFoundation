# Dashboard allocation profile

## Retained member and metadata caches

The next runtime retains binding member identities for unchanged owners, relies on dependency-property invalidation during binding transfers, and caches up to 256 resolved owner types per dependency property. Late metadata registration clears the cache under the existing registration lock. The original frozen application source remains unchanged; only its SDK package version was updated for rebuilding this runtime. All six preflight cases again completed initialization, binding, layout and software rendering for four 1280×800 windows.

Independent A/B/B/A passes compare the preceding runtime (A) with this bundle (B), using Windows, .NET 10.0.12, Workstation GC, affinity `0x554`, High Performance power mode, eight warmups and twenty measured iterations:

| Pass | Binding, 256 sensors (μs) | Layout, 256 sensors (μs) |
|---|---:|---:|
| A1 | 1,050.66 ±32.901 | 21.74 ±1.659 |
| B1 | 850.90 ±9.497 | 13.42 ±3.575 |
| B2 | 860.73 ±19.037 | 14.86 ±2.185 |
| A2 | 1,137.00 ±49.050 | 17.16 ±4.167 |

Binding takes approximately 18–25% less time, with disjoint intervals in both repeated comparisons. Layout's final baseline interval overlaps both optimized passes, so its improvement is unresolved. These comparisons measure the complete bundle and do not isolate individual changes. Reports are in `artifacts/dashboard-optimized-measured-{a1,b1,b2,a2}`.

A fresh twelve-case WPF comparison reports mean ± BenchmarkDotNet error:

| Backend | Sensors | Binding (μs) | Layout (μs) |
|---|---:|---:|---:|
| WPF | 16 | 101.83 ±3.064 | 11.61 ±0.912 |
| RPF | 16 | 59.95 ±0.467 | 13.39 ±0.504 |
| WPF | 64 | 283.80 ±21.101 | 11.57 ±0.431 |
| RPF | 64 | 203.34 ±3.649 | 13.00 ±1.394 |
| WPF | 256 | 918.50 ±27.299 | 12.30 ±0.600 |
| RPF | 256 | 850.25 ±20.041 | 13.80 ±0.295 |

This run measures RPF binding approximately 41%, 28% and 7% faster at the three sizes. Layout remains approximately 15% and 12% slower at 16 and 256 sensors, while the 64-sensor intervals overlap. This is one Windows/.NET10 scene, not an overall framework advantage or a result for other platforms. Reports are in `artifacts/dashboard-optimized-wpf-matrix`.

## Current compatibility runtime comparison

The current runtime includes native-shaped dependency-property change arguments and typed Grid child enumeration. Its benchmark app was rebuilt from the frozen original dashboard source, so the new rich editor and launcher do not change the measured scene. All six preflight cases completed initialization, binding, layout and software rendering for four 1280×800 windows. Measurements use Windows, .NET 10.0.12, Workstation GC, affinity `0x554`, High Performance power mode, eight warmups and twenty measured iterations.

An independent A/B/B/A comparison uses the previous retained runtime as A and the current runtime as B:

| Pass | Binding, 16 sensors (μs) | Layout, 16 sensors (μs) |
|---|---:|---:|
| A1 | 76.94 ±0.976 | 23.08 ±0.412 |
| B1 | 79.24 ±1.131 | 22.41 ±2.193 |
| B2 | 76.14 ±2.134 | 20.82 ±1.070 |
| A2 | 77.07 ±1.212 | 21.21 ±1.639 |

The intervals overlap across repeated passes. This comparison does not resolve a timing improvement. Reports are in `artifacts/dashboard-current-measured-{a1,b1,b2,a2}`.

A fresh twelve-case native WPF comparison reports mean ± BenchmarkDotNet error:

| Backend | Sensors | Binding (μs) | Layout (μs) |
|---|---:|---:|---:|
| WPF | 16 | 100.04 ±1.565 | 12.46 ±0.557 |
| RPF | 16 | 82.24 ±3.316 | 18.95 ±0.395 |
| WPF | 64 | 270.68 ±8.892 | 11.91 ±1.065 |
| RPF | 64 | 277.36 ±4.670 | 19.23 ±0.312 |
| WPF | 256 | 933.80 ±32.067 | 11.63 ±0.240 |
| RPF | 256 | 1,103.57 ±40.489 | 22.79 ±0.398 |

RPF binding takes about 18% less time at 16 sensors and about 18% more time at 256 sensors; the 64-sensor intervals overlap. Layout takes about 1.5–2 times WPF's time. These results support neither an overall speed advantage nor performance claims for other operating systems or TFMs. Reports are in `artifacts/dashboard-current-wpf-matrix`.

GcVerbose traces filtered to `DashboardSession.Execute` contain 1,149/1,171 binding allocation ticks for A1/A2 and 735/733 for B1/B2. The former dependency-property change-argument class appears at `BindingValueObserver.RequestChange` in 301/371 baseline ticks and has no allocated-type entries in the current traces. Baseline layout has 29/30 ticks attributed to boxed Grid child enumerators; both current layout traces have zero qualifying ticks. Zero ticks mean below the sampling floor, not proof of no allocation. Warmups and invocation counts differ, so raw totals are not normalized bytes per operation. All four trace pairs contain zero CPU Sample events and cannot attribute CPU time. Attribution reports are in `artifacts/dashboard-current-profile-{a1,b1,b2,a2}.txt`.

The benchmark harness accepts `RPF_BENCHMARK_PROFILE=CpuSampling` for a separate CPU investigation; its default remains GcVerbose. Include `DispatchControl` alongside binding and layout to assess fixed dispatch costs.

The completed 256-sensor CPU capture contains 6,032 binding samples with a resolved `DashboardSession.Execute` stack. Inclusive counts place `BindingValueObserver.RequestChange` on 85.65% of those stacks; sampled leaves include `RequestChange` (23.28%), `Visual.InvalidateVisual` (10.43%), `FrameworkElement.OnPropertyChanged` (8.12%), `FrameworkElement.DataContext` (8.07%) and path resolution (4.63%). Inclusive percentages overlap and describe sampled stacks, not independent time shares. This evidence motivates retaining resolved member identities and removing the binding layer's duplicate dependency-property render invalidation; their performance impact still requires a new comparison.

Layout resolves only nine `Execute` samples, six ending in metadata lookup. That sample count is too small for a reliable attribution. A bounded metadata cache is therefore an optimization candidate to verify, not a measured speedup. DispatchControl has no resolved `Execute` matches, consistent with its empty action being inlined; it cannot provide a focused CPU subtraction control. The report and reader pointer are in `artifacts/dashboard-current-cpu-attribution.txt`.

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

## Subsequent binding and layout comparison

The later Windows/.NET 10 run in `artifacts/dashboard-optimized-wpf-matrix` completed twelve binding/layout cases with eight warmups, twenty measured iterations, Workstation GC and affinity 0x554. It predates the RichTextBox retention, font fallback, document snapshot and shaping changes described below. Means and errors are in microseconds.

| Backend | Sensors | Binding (μs) | Layout (μs) |
|---|---:|---:|---:|
| WPF | 16 | 101.83 ±3.064 | 11.61 ±0.912 |
| RPF | 16 | 59.95 ±0.467 | 13.39 ±0.504 |
| WPF | 64 | 283.80 ±21.101 | 11.57 ±0.431 |
| RPF | 64 | 203.34 ±3.649 | 13.00 ±1.394 |
| WPF | 256 | 918.50 ±27.299 | 12.30 ±0.600 |
| RPF | 256 | 850.25 ±20.041 | 13.80 ±0.295 |

Binding is approximately 41%, 28% and 7% faster in this scene. Layout remains approximately 15% and 12% slower at 16 and 256 sensors; the 64-sensor layout error intervals overlap. These results establish neither an overall performance advantage nor current-source or other-platform performance. Rendering is outside this later comparison.

## Isolated RichTextBox layout retention — 12 October 2026

This comparison uses a forty-paragraph document in a 900 × 120 viewport. Both RPF runtime closures contain identical scrollbar behavior; the baseline disables only retained layout. A complete A1/B1/B2/A2 sweep ran without concurrent agents, builds, tests or application windows, using .NET 10.0.12, BenchmarkDotNet 0.15.8, Workstation GC, physical-core affinity 0x554, the High Performance power plan, eight warmup iterations and twenty measured iterations. Means and BenchmarkDotNet errors are reported separately for each pass.

| Workload | A1 without retention | B1 with retention | B2 with retention | A2 without retention |
|---|---:|---:|---:|---:|
| Caret geometry | 188.4 ±1.53 ms | 3.785 ±0.1019 μs | 3.991 ±0.1045 μs | 193.6 ±4.11 ms |
| Scroll and caret geometry | 384.5 ±6.03 ms | 4.152 ±0.1227 μs | 4.302 ±0.1112 μs | 382.8 ±5.19 ms |
| Invalidated layout | 383.5 ±4.21 ms | 191.822 ±1.816 ms | 193.483 ±9.856 ms | 379.5 ±3.53 ms |

Retained queries avoid rebuilding unchanged document geometry. Invalidated layout still rebuilds, but subsequent geometry requests reuse that build, approximately halving the measured operation. Caret allocation falls from 5.86 MB to 33.34 KB; scroll/caret from 11.69 MB to 33.34 KB; invalidated layout from 11.67 MB to approximately 5.84 MB. The harness boxes its returned rectangle, so these totals include harness allocation. Results are in `artifacts/rich-layout-isolated-{a1,b1,b2,a2}/results` and the execution log is `artifacts/rich-layout-isolated-abba.log`.

Profiling the retained runtime identifies remaining work. Of 8,991 selected cold-layout CPU samples, 8,358 fall under `SKShaper.Shape`. A separate warm-caret GcVerbose trace contains 1,354,409 qualifying allocation ticks, with approximately 99% of sampled bytes attributed to `FlowDocument.PlainText` character buffers and strings. These samples establish optimization targets rather than per-operation byte counts; allocation attribution is in `artifacts/rich-layout-caret-attribution.txt`, and CPU attribution in `artifacts/rich-layout-cached-cpu-attribution.txt`.

This is an isolated RPF microbenchmark, not a native WPF comparison or evidence about Linux/macOS. Subsequent text-snapshot and shaping changes require their own correctness verification and measurements.

## Document text retention and bounded shaping reuse

Two separate A1/B1/B2/A2 sweeps completed under the same settings. The text-retention candidate replaces only WindowsBase and PresentationFramework in the preceding retained-layout closure. The shaping candidate then replaces only the Skia assembly in that text-retention closure. Both candidates passed setup, caret, scroll and invalidated-layout preflight at 16, 40 and 128 paragraphs. Each warm query requests character offset 100; this does not measure every caret position or first-time document loading.

Text-retention results below are means ± error in microseconds. A denotes the preceding implementation and B the document snapshot plus reactive-safe invalidation implementation.

| Query | Paragraphs | A1 | B1 | B2 | A2 |
|---|---:|---:|---:|---:|---:|
| Caret | 16 | 1.787 ±0.0464 | 0.2134 ±0.00544 | 0.2150 ±0.00206 | 1.944 ±0.0920 |
| Scroll/caret | 16 | 2.213 ±0.0495 | 0.3802 ±0.00933 | 0.3968 ±0.00965 | 2.140 ±0.0756 |
| Caret | 40 | 3.770 ±0.0940 | 0.2136 ±0.00447 | 0.2148 ±0.00192 | 3.661 ±0.1138 |
| Scroll/caret | 40 | 3.881 ±0.0397 | 0.4284 ±0.01250 | 0.4191 ±0.00922 | 4.038 ±0.1139 |
| Caret | 128 | 11.007 ±0.3358 | 0.2092 ±0.00479 | 0.2077 ±0.00205 | 11.302 ±0.3056 |
| Scroll/caret | 128 | 11.102 ±0.3871 | 0.3707 ±0.00211 | 0.3828 ±0.00938 | 11.676 ±0.3961 |

Every candidate query allocates 48 bytes, the harness's boxed rectangle. Baseline allocations are 14.94 KB, 33.34 KB and 99.90 KB at the respective sizes. The measured caret-query improvement grows from approximately 8–9 times to 53–54 times with document size. Detailed reports are in `artifacts/rich-text-snapshot-abba-{a1,b1,b2,a2}`.

Shaping results are means ± error in milliseconds for explicitly invalidated geometry with previously shaped text. They measure repeated layout rebuilds, not uncached first-use text shaping.

| Paragraphs | A1 | B1 | B2 | A2 | Baseline allocation | Candidate allocation |
|---|---:|---:|---:|---:|---:|---:|
| 16 | 77.63 ±0.797 | 1.678 ±0.0242 | 1.609 ±0.0443 | 75.38 ±0.855 | 2.31 MB | 1.79 MB |
| 40 | 193.02 ±1.159 | 4.493 ±0.1605 | 4.179 ±0.0800 | 191.35 ±2.269 | 5.84 MB | 4.54 MB |
| 128 | 619.94 ±15.583 | 17.427 ±0.7483 | 16.577 ±0.2723 | 629.08 ±16.962 | 18.51 MB | 14.34 MB |

Repeated layout is approximately 36–48 times faster across these inputs and allocates approximately 22% less managed memory. Candidate passes differ, so their errors remain separate. At 128 paragraphs the candidate also reports Gen2 collections; the larger retained layout still merits allocation work. The shaping cache is bounded to 256 entries and a conservative 512 KiB managed estimate, excluding transient font faces. Reports are in `artifacts/rich-shaping-cache-abba-{a1,b1,b2,a2}`. These comparisons do not establish performance against WPF or on another OS.

The post-change warm-caret GcVerbose trace contains 29,278 qualifying allocation ticks (approximately 3.12 GB sampled), all attributed to `System.Windows.Rect` outside the owned framework frames. No owned document-text allocation was sampled in that workload. This supports the 48-byte harness-boxing result without asserting that sampling proves absolute zero allocation.

The shaping-layout GcVerbose trace contains 44,232 qualifying ticks (approximately 4.73 GB sampled). Remaining allocations include glyph objects and aligned copies, projected text-cluster arrays, UTF-8 offset dictionaries, sorted cluster nodes, fonts and native-buffer wrappers. A separate CPU trace has 4,260 qualifying samples; 3,173 have `SkiaTextLayout.Initialize` as the nearest selected frame, while the preceding trace was dominated by `SKShaper.Shape`. This shifts the next investigation toward layout initialization and projection rather than assuming shaping remains the bottleneck. Raw total sampled bytes are not per-operation totals, and samples are selected by measured method stack because the custom workload-marker provider was not enabled. Attribution files are `artifacts/rich-snapshot-caret-attribution.txt`, `artifacts/rich-shaping-layout-attribution.txt` and `artifacts/rich-shaping-layout-cpu-attribution.txt`.

## Compatibility changes: measured query overhead

An additional A1/B1/B2/A2 comparison holds the Skia assembly and native assets constant while replacing WindowsBase and PresentationFramework with the hyperlink/content-formatting compatibility implementation. Both runtime closures passed the same 16/40/128-paragraph preflight. The preceding settings and workload definitions remain unchanged. These measurements compare two RPF implementations on Windows, not RPF against native WPF.

Warm-query means ± error are in nanoseconds:

| Query | Paragraphs | A1 | B1 | B2 | A2 |
|---|---:|---:|---:|---:|---:|
| Caret | 16 | 225.4 ±5.23 | 371.2 ±5.81 | 366.6 ±9.21 | 219.3 ±6.64 |
| Caret | 40 | 216.8 ±7.08 | 366.9 ±9.21 | 370.3 ±6.09 | 222.1 ±3.63 |
| Caret | 128 | 226.2 ±6.06 | 367.7 ±6.64 | 366.6 ±7.96 | 234.5 ±5.05 |
| Scroll/caret | 16 | 396.0 ±7.52 | 729.1 ±2.58 | 716.5 ±16.05 | 384.4 ±8.62 |
| Scroll/caret | 40 | 389.4 ±8.24 | 688.5 ±20.19 | 732.3 ±16.55 | 398.3 ±4.00 |
| Scroll/caret | 128 | 381.0 ±5.00 | 724.6 ±9.85 | 694.3 ±7.61 | 386.5 ±10.33 |

The compatibility implementation adds approximately 130–155 ns to the measured caret query and 290–345 ns to the measured scroll/caret operation. Both retain the same 48-byte harness boxing allocation. Invalidated-layout allocation is also effectively unchanged; timing varies between passes, particularly at 128 paragraphs, so this comparison does not establish a consistent layout throughput improvement.

A focused CPU trace of the 40-paragraph caret query contains 11,938 selected samples. The nearest owned frames are `TextElement.ResolveFallbackValue` for 2,476 and `DependencyObject.ResolveValue` for 2,307—approximately 40% combined. This identifies effective-property resolution as the next measured target. The CPU trace does not collect allocation ticks. Reports are in `artifacts/rich-hyperlink-abba-{a1,b1,b2,a2}`; attribution is in `artifacts/rich-hyperlink-caret-cpu-attribution.txt`. A proposed unstored-property read optimization remains unmeasured and is not included in these numbers.
# Dependency-property read fast path — 12 October 2026

An isolated A/B/B/A comparison changed only WindowsBase.GetValue over the hyperlink compatibility closure. All four passes completed; 8 warmups and 20 measured iterations, physical-core affinity 0x554 and Workstation GC matched the earlier setup. Rendering assemblies and document source were identical. Values below are mean ± reported error in nanoseconds.

| Query / paragraphs | Baseline A1 | Candidate B1 | Candidate B2 | Baseline A2 |
| --- | ---: | ---: | ---: | ---: |
| Caret / 16 | 387.3 ± 9.40 | 247.8 ± 3.35 | 246.3 ± 2.03 | 370.6 ± 6.07 |
| Caret / 40 | 363.9 ± 3.73 | 249.0 ± 3.93 | 250.2 ± 1.46 | 375.2 ± 4.15 |
| Caret / 128 | 363.5 ± 4.25 | 256.1 ± 3.08 | 260.9 ± 3.44 | 363.7 ± 2.65 |
| Scroll/caret / 16 | 716.5 ± 8.38 | 462.6 ± 4.36 | 467.4 ± 6.95 | 682.0 ± 7.70 |
| Scroll/caret / 40 | 693.4 ± 2.58 | 459.5 ± 7.54 | 473.5 ± 3.22 | 729.3 ± 10.62 |
| Scroll/caret / 128 | 704.8 ± 14.63 | 445.6 ± 5.17 | 448.6 ± 4.43 | 697.0 ± 7.21 |

All cases report 48 bytes per operation (boxed Rect benchmark result). Timing error bars separate the candidate from both baseline passes at every size. This measures warm geometry queries at offset 100, not invalidated layout, first-use shaping, native WPF, or other operating systems. Subsequent inherited-notification changes are excluded from this isolated comparison. Sources and pass results: `artifacts/rich-property-read-abba.log` and `artifacts/rich-property-read-abba-{a1,b1,b2,a2}/results`.

The focused forty-paragraph GcVerbose trace completed one benchmark. All 29,275 qualifying allocation ticks (3,120,539,576 sampled bytes) are boxed `System.Windows.Rect` harness results, with no nearest owned implementation frame. This is sampling evidence, not proof that every operation allocates zero framework bytes. Trace and attribution: `artifacts/rich-property-read-gc` and `artifacts/rich-property-read-gc-attribution.txt`.

# Effective size-constraint lookup — 12 October 2026

The minimum/maximum dimension implementation added repeated effective-property reads to otherwise unconstrained layout. A frozen-bundle comparison changes only PresentationFramework to cache whether constraints are active. Nested property publication bypasses the cache, and mutation invalidates it; nine observable layout tests pass both before and after the change. The workload invalidates every Border leaf and its StackPanel parent before each complete measure/arrange operation. Eight warmups, twenty measured iterations, physical-core affinity 0x554 and Workstation GC match both bundles. Mean ± reported error below is in microseconds.

| Leaves | Baseline A1 | Cache B1 | Cache B2 | Baseline A2 |
| --- | ---: | ---: | ---: | ---: |
| 16 | 8.547 ± 0.121 | 6.701 ± 0.090 | 6.675 ± 0.048 | 8.341 ± 0.064 |
| 64 | 32.856 ± 0.150 | 26.335 ± 0.178 | 25.971 ± 0.284 | 33.375 ± 0.191 |
| 256 | 129.142 ± 1.149 | 101.546 ± 0.838 | 104.145 ± 2.346 | 133.730 ± 2.568 |

Timing error bars separate at all sizes, approximately 20–24% faster for this workload. Every pass reports 80 bytes per operation. This is Windows x64/.NET 10 RPF relayout, without rendering, and does not establish a native WPF advantage or performance on other runtimes or operating systems. Reports: `artifacts/element-cache-abba-{a1,b1,b2,a2}/results`; closure provenance: `artifacts/dimension-cache-compose.log`. A preceding CPU profile attributed 24 of 151 qualifying samples to HasSizeConstraints inclusively.

The extended candidate GcVerbose run used 262,144 invocations per iteration. Filtering solely on the benchmark method retains only three allocation ticks because the method is often absent from recorded stacks. Including the owned StackPanel measure/arrange frames retains 591 ticks and 62,890,288 sampled bytes: all are UIElement enumerators, split between MeasureCore (298 ticks) and ArrangeCore (293). No allocation sample is attributed to the constraint cache. This owned-frame filter includes warmup and measured layout within the trace; it is not a marked per-operation allocation window or proof of zero allocation. Trace: `artifacts/element-cache-profile`; attribution: `artifacts/element-cache-owned-attribution.txt`.

## StackPanel traversal allocations

The 13 October comparison replaces only the two boxed child enumerators with the existing typed list enumerator. Orientation reads, arithmetic and traversal order remain unchanged. Baseline and candidate each passed the same geometry preflight; five semantic tests passed before the change, and all 1,840 presentation tests passed afterward across .NET 8–11. MTP reports 100% line and branch coverage for StackPanel.

Frozen closures are `stackpanel-traversal-baseline` and `stackpanel-traversal-candidate`; only PresentationFramework differs. Windows x64/.NET 10, Workstation GC, affinity, eight warmups and twenty measurements match both sides. Mean ± reported error is in microseconds:

| Leaves | Baseline A1 | Candidate B1 | Candidate B2 | Baseline A2 |
| --- | ---: | ---: | ---: | ---: |
| 16 | 6.763 ± 0.053 | 6.662 ± 0.040 | 6.644 ± 0.073 | 6.800 ± 0.034 |
| 64 | 26.546 ± 0.099 | 26.018 ± 0.336 | 25.823 ± 0.183 | 27.012 ± 0.434 |
| 256 | 106.612 ± 0.924 | 103.054 ± 0.357 | 101.603 ± 0.692 | 107.667 ± 2.125 |

Both baseline passes allocate 80 bytes per relayout; both candidate passes report zero at every size. Timing ranges separate at 64 and 256 leaves, approximately 3.2% and 4.5% lower when comparing the average pass means. The 16-leaf timing ranges overlap, so its timing difference remains unresolved. This compares two RPF implementations without rendering; it does not establish an advantage over native WPF or on another OS/runtime. Reports are in `artifacts/stackpanel-traversal-abba-{a1,b1,b2,a2}/results`.

Paired GcVerbose captures use 262,144 invocations, one warmup and one measurement at each size. The baseline traces contain 591/591/592 qualifying allocation ticks (16/64/256 leaves), approximately 62.9 MB sampled per trace, all attributed to UIElement enumerators in StackPanel.MeasureCore and ArrangeCore. Candidate traces contain no qualifying allocation ticks or enumerator allocation site. The filter includes benchmark or owned StackPanel frames throughout each trace rather than a marked per-operation window; absence of sampled ticks alone does not prove absolute zero allocation. The independent MemoryDiagnoser counters establish the 80-byte per-operation reduction. Traces and attribution are `artifacts/stackpanel-traversal-gc-{baseline,candidate}` and the corresponding `-attribution.txt` files.


## Effective dimension bounds cache — 13 October 2026

Explicit Width and Height now constrain measurement before content layout, and automatic dimensions retain unclipped natural size while bounding the desired size reported to parents. Native public behavior probes and new TUnit tests establish these contracts. RichTextBox reports a bounded viewport desired size while retaining its document extents, and GroupBox keeps its default header at the left inset.

The first correctness implementation increased explicit-size layout cost by about 28–36% versus the earlier path. CPU sampling of that corrected baseline attributes 9,216 of 38,266 selected samples at 256 leaves to FrameworkElement.GetValue, and 7,370 to its constrained arrange resolver. These nearest owned frames cover selected workload stacks throughout the trace, not a marked steady-state window.

The retained candidate caches four effective dimension bounds. All six dimension properties invalidate the cache; active property publication reads live values without publishing, and a generation guard rejects snapshots interrupted by nested changes. Five additional precedence/callback tests pass before and after the optimization; a cold Height getter that changes Width also retains the new width after layout. This adds four doubles, a generation counter and a flag to each FrameworkElement; construction memory was not benchmarked.

Frozen runtimes `explicit-dimension-candidate` and `effective-bounds-candidate` differ only in PresentationFramework. The temporary benchmark explicitly left-aligns fixed-size leaves and supplies a root slot tall enough for every leaf, so both implementations pass identical geometry preflights. Windows x64/.NET 10, Workstation GC, affinity, eight warmups and twenty measurements are held constant. Mean ± reported error is in microseconds:

| Leaves | Correct baseline A1 | Cache B1 | Cache B2 | Correct baseline A2 |
| --- | ---: | ---: | ---: | ---: |
| 16 | 8.866 ± 0.076 | 6.104 ± 0.033 | 6.033 ± 0.044 | 8.918 ± 0.090 |
| 64 | 34.603 ± 0.155 | 23.462 ± 0.189 | 22.695 ± 0.165 | 35.399 ± 0.160 |
| 256 | 138.961 ± 1.146 | 94.158 ± 0.646 | 91.607 ± 0.325 | 141.024 ± 0.880 |

All baseline/candidate error ranges separate. Comparing average pass means, layout time falls approximately 31.8%, 34.1% and 33.7%; every pass reports zero bytes allocated per relayout. This establishes an improvement over corrected RPF in this workload, without rendering. It does not establish an advantage over WPF or another OS/runtime. Reports are in `artifacts/effective-bounds-abba-{a1,b1,b2,a2}/results`.

Paired GcVerbose captures use 32,768 invocations, one warmup and one measurement per size. Candidate traces have no qualifying owned allocation ticks. Baseline traces have none at 16/256 leaves and one 102,536-byte sampled tick at 64 leaves attributed to DependencyProperty.Register. That is fixed type initialization inside the whole-trace workload filter; a single tick does not resolve an allocation difference. MemoryDiagnoser independently reports zero steady relayout allocation on both sides. Traces and attribution are `artifacts/effective-bounds-gc-{baseline,candidate}` and the corresponding `-attribution.txt` files.

## Typed reactive notification dispatch

A local Windows x64 comparison isolates the reactive store change. Frozen `binding-element-name-candidate` and `typed-reactive-candidate` differ only in RPF.Core.dll/PDB. Both use the same .NET 10 library binaries; the jobs execute on .NET 10 and .NET 11 RC respectively. These are RPF comparisons, not WPF comparisons or Linux/macOS performance measurements.

BenchmarkDotNet 0.16.0-preview.1 runs eight warmups and twenty measurements with Workstation GC and affinity 0x554. Each four-pass sweep uses A/B/B/A order. Setup constructs TextBlocks, model sources and bindings outside measurement. Rebind replaces existing bindings through the dependency-property overload; TransferBack assigns target values; TransferForward raises model property changes. Both directions use real two-way bindings, alternate string values and validate every target/source before and after measurement.

CPU and GcVerbose traces identified a readonly ReactivePropertyChange<object> boxed at the Action<object, object> broadcast. Typed subscriber snapshots remove that boxing while retaining the public observable API, Primitives hooks, synchronous delivery, callback order and disposal synchronization. CAS updates handle concurrent detachment; disposed nodes clear references. Existing and new notification contracts pass across .NET 8–11.

Mean ± reported 99.9% interval half-width is in microseconds. A resolved result requires the candidate's outer repeated-run interval envelope to separate from the baseline's envelope; overlapping cases remain unresolved.

| Runtime | Case | Bindings | Baseline A1 | Typed B1 | Typed B2 | Baseline A2 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| net10 | Rebind | 128 | 72.813 ± 0.3638 | 71.871 ± 0.6974 | 80.206 ± 1.9452 | 75.794 ± 0.5831 |
| net10 | Rebind | 16 | 8.615 ± 0.3735 | 7.987 ± 0.0628 | 7.931 ± 0.0877 | 8.012 ± 0.0466 |
| net10 | TransferBack | 128 | 21.273 ± 0.1429 | 21.221 ± 0.1726 | 20.977 ± 0.1210 | 22.624 ± 0.1731 |
| net10 | TransferBack | 16 | 2.669 ± 0.1190 | 2.656 ± 0.0119 | 2.618 ± 0.0121 | 2.662 ± 0.0148 |
| net10 | TransferForward | 128 | 18.787 ± 0.0734 | 18.630 ± 0.0983 | 19.856 ± 0.5548 | 19.726 ± 0.4060 |
| net10 | TransferForward | 16 | 2.413 ± 0.0260 | 2.312 ± 0.0202 | 2.378 ± 0.0265 | 2.450 ± 0.0507 |
| net11 | Rebind | 128 | 64.611 ± 0.4510 | 63.220 ± 0.8893 | 61.773 ± 0.9316 | 64.450 ± 0.6055 |
| net11 | Rebind | 16 | 6.930 ± 0.0457 | 7.164 ± 0.0964 | 7.172 ± 0.0275 | 6.949 ± 0.0452 |
| net11 | TransferBack | 128 | 17.107 ± 0.1104 | 16.781 ± 0.1690 | 16.389 ± 0.0728 | 17.699 ± 0.0868 |
| net11 | TransferBack | 16 | 1.997 ± 0.0142 | 2.073 ± 0.0088 | 2.035 ± 0.0364 | 2.074 ± 0.0087 |
| net11 | TransferForward | 128 | 14.613 ± 0.0666 | 14.224 ± 0.1649 | 13.518 ± 0.0536 | 14.569 ± 0.1004 |
| net11 | TransferForward | 16 | 1.950 ± 0.0258 | 1.918 ± 0.0106 | 1.972 ± 0.0051 | 1.951 ± 0.0281 |

All six .NET 10 timing comparisons are unresolved. On .NET 11, 128-binding forward updates are approximately 4.9% faster and write-back approximately 4.7% faster; 16-binding attachment is approximately 3.3% slower. The remaining cases are unresolved. The retained tradeoff reduces update allocation and improves the larger .NET 11 update workload, with a small measured attachment cost; it does not establish a universal speed advantage.

Forward and write-back allocation fall from 1,024 to 384 bytes per 16-binding batch and from 8,192 to 3,072 bytes per 128-binding batch: 62.5% less in both runtime sweeps. Attachment allocation also falls, although the attachment timings above remain the relevant tradeoff. The model's PropertyChangedEventArgs account for the remaining update allocation in this fixture.

Paired .NET 10 GcVerbose plus CPU sampling captures show approximately 48,000 boxed-change allocation ticks in each 128-binding baseline/current trace and no ReactivePropertyChange allocation ticks in the typed trace. Its few owned allocation ticks come from initialization sites; they do not prove a steady-state allocation or an allocation-free application. Attribution selects exact store, binding, FrameworkElement and dependency-property types, including nested callback types, rather than the harness namespace. These are whole-trace samples, not a marker-delimited steady-state window.

Reports: `artifacts/binding-typed-net10-{a1,b1,b2,a2}/results` and `binding-typed-net11-{a1,b1,b2,a2}/results`; summaries: `binding-typed-net10-summary.log` and `binding-typed-net11-summary.log`. Trace sets and attribution: `binding-forward-{baseline,current,typed}-gc` and corresponding `-attribution.log` files. Earlier compatibility-change sweeps are recorded separately under `binding-compat-net10` and `binding-compat-net11`; their baseline predates the dependency-property identity correction.
