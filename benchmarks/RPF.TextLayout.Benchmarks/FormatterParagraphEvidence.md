# Paragraph formatter performance evidence

Windows x64; .NET 10.0 and 11.0; Release; default text measurer; workstation concurrent GC. Direct `TextFormatter.FormatMinMaxParagraphWidth` and `FormatLine` with `TextAlignment.Justify`, paragraph width 240 DIP, 12 DIP text, repeated Latin words at 10/100/1000 characters. Ten-character input is a terminal-line control. Source, paragraph properties and formatter are prepared outside measurement. Formatting itself remains inside measurement.

BenchmarkDotNet uses InProcessEmitToolchain, five warmups, fifteen measurements, 250 ms iteration target. Values below are mean ± half of the 99.9% confidence interval, in microseconds. Baseline assemblies were built before production edits and copied outside the repository. No profiler was attached during timing.

| Runtime | Operation | 10 | 100 | 1000 |
|---|---|---:|---:|---:|
| net10 baseline | MinMaxWidth | 1.700 ± .0441 | 11.458 ± .1802 | 103.738 ± .8824 |
| net10 baseline | JustifiedLine | 1.452 ± .0697 | 7.620 ± .1272 | 44.732 ± .6693 |
| net11 baseline | MinMaxWidth | 1.561 ± .0179 | 10.977 ± .1812 | 101.612 ± 1.1525 |
| net11 baseline | JustifiedLine | 1.307 ± .0084 | 7.411 ± .0351 | 45.022 ± .5136 |

One .NET 10 JustifiedLine distribution was bimodal; outliers were removed by BenchmarkDotNet. These initial passes precede the final emergency and hit-distance workloads. Final paired results below supersede them for comparison.

Initial EventPipe sampled-thread-time and gc-verbose captures use 100,000 pairs of 1000-character MinMaxWidth and JustifiedLine operations. Final captures extend each loop iteration with a forced emergency line and warmed combining/RTL hit-distance calls. Startup and setup are included in traces; allocation records identify the nearest RPF frame and distinguish records lacking RPF frames as setup/harness. Weighted allocation amounts are sampling estimates, not exact totals or per-operation counts. The .NET 10 trace contains 7,570 CPU sample events; .NET 11 has 7,848. On .NET 11 LineMinMax.Walk has 1,421 self / 1,476 inclusive samples; FaceRunShaper.TryShape 747 / 4,957; LineBuilder.Build 336 / 342. Samples express observed sampled thread time, not calibrated CPU milliseconds. Font shaping dominates inclusive formatter costs.

Baseline .NET 10 gc-verbose attributes 44,602 ticks / about 4.76 GB weighted sampled bytes to Int32[] at FaceRunShaper.TryShape; 30,555 / 3.26 GB to Double[] at the same site; 7,896 / 842 MB to String at LineFetcher.Fetch. .NET 11 reports 68,431 / 7.30 GB for Int32[] and 46,285 / 4.94 GB for Double[] at FaceRunShaper.TryShape, and 6,815 / 728 MB for String at LineFetcher.Fetch. Different sampled distributions do not establish a runtime allocation difference. These operations allocate substantially; zero allocations are not claimed.

Raw benchmark logs, CSV/Markdown reports, baseline assemblies, CPU/gc `.nettrace` captures and analysis: `C:/Temp/rpf214/`. One-off C# trace reader is outside the repository. Linux and macOS performance are not measured. Builds use `RPFWithoutAppleTargets=true` because this host lacks the macOS workload. Final candidate evidence follows below.

## Preliminary measurements before boundary-list removal

The first candidate has new temporary boundary storage in emergency justification. Its final combined traces sampled `ValueTuple<int,int>[]` nearest `LineBuilder.CollectLetterBoundaries`: net10 approximately 856 MB weighted bytes / 8,032 ticks; net11 approximately 815 MB / 7,643 ticks, over 100,000 emergency operations. These weighted amounts are estimates, not exact bytes. The evidence prompted removal of temporary boundary lists; candidate traces and timings must be repeated after that change. Prior captures remain under `final-candidate{10,11}-*` for audit.

The combined final baseline/candidate CPU traces contain 11,190 / 10,043 samples on net10 and 10,790 / 9,606 on net11. Baseline/candidate `LineMinMax.Walk` self/inclusive counts: net10 1,368/1,421 versus 695/794; net11 1,385/1,451 versus 761/905. These signatures differ because the candidate now accepts paragraph context. Samples identify where work occurs; sampled counts are not calibrated CPU duration and are not substituted for profiler-free timings.

The warmed hit-distance workload prepares five hits outside measurement: start, cluster interior, next cluster, paragraph terminator leading edge and terminator trailing edge. Inputs are ASCII Latin, Latin combining marks and Hebrew in an LTR paragraph. One benchmark operation performs all five public calls. This covers the affected Hebrew terminator direction, while the ordinary justified FormatLine workload alone does not cover the emergency branch. The emergency workload binds the internal `RecreateLine` method to a delegate during setup and measures a no-space line forced to half the source length, with extra width of half one natural character. Reflection and delegate binding are outside measured operations.

## Revised candidate traces

The revised candidate replaces temporary boundary lists with two-pass traversal and `LineJustification` state. Both runtime Release production builds pass with zero warnings/errors. Four revised CPU/gc traces completed successfully. No `ValueTuple<int,int>[]` boundary storage was sampled in either revised allocation trace; this observation does not prove zero allocation. Existing formatter allocations remain, including shaped glyph arrays, `LineLayout`, `ShapedRunData`, fetched text and line storage. Setup and harness samples remain separately identified in raw reports. No change to retained-object ownership or a retained-heap claim is made.

| Runtime | Trace | Total sample events | LineMinMax.Walk self / inclusive | FaceRunShaper.TryShape self / inclusive |
|---|---|---:|---:|---:|
| net10 | baseline | 11,190 | 1,368 / 1,421 | 1,237 / 6,910 |
| net10 | revised | 9,822 | 492 / 604 | 665 / 6,776 |
| net11 | baseline | 10,790 | 1,385 / 1,451 | 769 / 6,888 |
| net11 | revised | 9,912 | 562 / 690 | 680 / 6,808 |

These are sampled thread-time units (event counts), with self counting the leaf frame and inclusive counting each distinct frame in its stack. They describe sample attribution rather than exact CPU milliseconds; profiler-free timings below determine the observed timing result. Hit lookups are too brief relative to the combined shaping workload to establish their CPU cost from these traces; their focused BenchmarkDotNet workload provides timing evidence.

The revised capture uses the same prepared 1000-character inputs and 100,000 iterations as the baseline combined capture. Prior candidate evidence is retained; its candidate11 final timing run was stopped when the revised implementation became available and is not performance evidence. All final timing passes below run after profiling, with no profilers attached and no concurrent planned functional builds/tests. Baseline and revised hosts use the identical benchmark assembly and dependencies except the preserved versus revised `PresentationCore` assembly. Reversible harness setup creates sources and binds reflection delegates before measurement; production formatting and fresh per-operation cache creation remain within measured emergency operations.

## Final paired timing results

Each cell is mean ± 99.9% CI half-width. Formatter rows use microseconds; five-hit batches use nanoseconds. All four passes executed all 12 matching cases. Baseline and revised were run sequentially on this same Windows host with identical workloads and GC settings, after profiling ended.


.NET 10

| Operation | Input / characters | Baseline | Revised |
|---|---|---:|---:|
| HitDistances | Combining | 32.24 ns ± 0.591 ns | 43.02 ns ± 0.611 ns |
| HitDistances | Latin | 40.91 ns ± 0.598 ns | 45.03 ns ± 0.136 ns |
| HitDistances | Rtl | 48.24 ns ± 1.655 ns | 45.01 ns ± 0.484 ns |
| MinMaxWidth | 10 | 1.669 us ± 0.0310 us | 1.143 us ± 0.0067 us |
| JustifiedLine | 10 | 1.464 us ± 0.0642 us | 1.386 us ± 0.0272 us |
| EmergencyLine | 10 | 1.431 us ± 0.0251 us | 1.540 us ± 0.0534 us |
| MinMaxWidth | 100 | 11.003 us ± 0.0610 us | 7.722 us ± 0.0502 us |
| JustifiedLine | 100 | 7.280 us ± 0.0535 us | 6.956 us ± 0.0322 us |
| EmergencyLine | 100 | 7.399 us ± 0.2914 us | 7.384 us ± 0.0604 us |
| MinMaxWidth | 1000 | 100.454 us ± 0.9477 us | 70.582 us ± 0.4334 us |
| JustifiedLine | 1000 | 42.527 us ± 0.3567 us | 42.077 us ± 0.2810 us |
| EmergencyLine | 1000 | 59.875 us ± 0.3437 us | 61.319 us ± 0.7778 us |

.NET 11

| Operation | Input / characters | Baseline | Revised |
|---|---|---:|---:|
| HitDistances | Combining | 23.28 ns ± 0.076 ns | 35.06 ns ± 0.077 ns |
| HitDistances | Latin | 30.04 ns ± 0.071 ns | 37.25 ns ± 0.116 ns |
| HitDistances | Rtl | 30.28 ns ± 0.177 ns | 37.44 ns ± 0.303 ns |
| MinMaxWidth | 10 | 1.556 us ± 0.0107 us | 1.140 us ± 0.0164 us |
| JustifiedLine | 10 | 1.305 us ± 0.0081 us | 1.318 us ± 0.0059 us |
| EmergencyLine | 10 | 1.363 us ± 0.0087 us | 1.443 us ± 0.0093 us |
| MinMaxWidth | 100 | 10.636 us ± 0.0726 us | 7.588 us ± 0.0470 us |
| JustifiedLine | 100 | 7.096 us ± 0.0406 us | 6.639 us ± 0.0330 us |
| EmergencyLine | 100 | 6.902 us ± 0.0634 us | 7.165 us ± 0.0638 us |
| MinMaxWidth | 1000 | 97.628 us ± 0.9837 us | 69.901 us ± 0.4497 us |
| JustifiedLine | 1000 | 41.463 us ± 0.2517 us | 40.298 us ± 0.7336 us |
| EmergencyLine | 1000 | 59.585 us ± 0.3146 us | 59.960 us ± 0.3707 us |

Minimum/maximum paragraph-width timing is lower at all measured sizes on both runtimes. At 1000 characters the mean changes from 100.454 ± .9477 to 70.582 ± .4334 us on net10 and 97.628 ± .9837 to 69.901 ± .4497 us on net11, approximately 30% and 28% lower, with disjoint intervals. This result applies to the measured paragraph input; it does not establish a universal formatter improvement.

Ordinary justified formatting at 100 characters is lower on both runtimes. At 1000 characters net10 intervals overlap, so its difference is inconclusive; net11 is lower with disjoint intervals. Ten-character terminal-line control intervals overlap on both runtimes. One net10 baseline JustifiedLine distribution was multimodal; raw reports retain the warning and outlier removals. Other passes varied materially over the session; use the final pairs above, not a favorable cross-pass selection.

Correctness changes have measured costs. Emergency formatting at 10 characters is higher with disjoint intervals on both runtimes. At 100 characters net10 overlaps (inconclusive) and net11 is higher; at 1000 net10 is about 2.4% higher with disjoint intervals, while net11 overlaps (inconclusive). The changed emergency result now actually expands letters, so it performs work absent from the baseline behavior; this is a behavior-cost comparison, not an equivalent-result optimization comparison.

Five-hit batches are slower for combining and Latin inputs on both runtimes, with disjoint intervals. RTL batches are lower on net10 and higher on net11. The largest absolute increase is approximately 12 ns per five-hit batch on net11 combining text. Hit semantics changed for combining interiors and Hebrew terminators, so this measured cost must accompany the functional correction; no broad hit-testing speedup is claimed.

Raw final paired timing prefixes: `C:/Temp/rpf214/revised-timing-{baseline10,revised10,baseline11,revised11}`. Revised profiles: `revised{10,11}-{dotnet-sampled-thread-time,gc-verbose}.nettrace`; unchanged baseline combined profiles: `final-baseline{10,11}-...`. All traces have successful child exits. Measurements used the working tree before commit. Linux, macOS and Native AOT performance remain unmeasured.
