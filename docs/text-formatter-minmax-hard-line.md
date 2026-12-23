# First hard-line paragraph widths

The formatter now measures only the first hard line for `FormatMinMaxParagraphWidth`, matching a direct Windows WPF 11 comparison. This corrects both minimum and maximum widths; it does not close the remaining native minimum-width algorithm or total-fit letter expansion inventory entries.

## Functional evidence

On Windows x64, Desktop WPF 11.0.0, Arial 10, direct `TextFormatter.FormatMinMaxParagraphWidth` returned 11.12/11.12 for `aa\nbbbbb` and for CRLF. `FormattedText.Width` is independently multiline and should not be used as the maximum-width oracle for this API. Additional native probe observations were tab 45.56/51.12 and soft hyphen 14.45/22.24; those observations do not establish portable parity for those inputs.

Release net11.0 TUnit min/max tests passed 27/27 on Windows and 27/27 on Fedora 45, with zero failures or skips. The tests cover the existing min/max suite plus LF and CRLF boundaries. The former all-lines expectation in `TextFormatterTests.Line.UnicodeBreaking.cs` was corrected from native evidence. Mtpunittestmcp inspected the Windows Cobertura capture: `LineMinMax` 37/39 lines (94.87%), 17/18 branches (94.44%); `Measure`, `MeasureLine` and `Add` 100%. macOS execution and Native AOT for this change were not verified.

Both runtime benchmark builds passed with zero warnings/errors on Windows. Fedora's source archive build emitted MinVer warnings because the scratch extraction had no Git metadata; it built and ran successfully. An earlier Windows concurrent build encountered a SourceLink file lock; the serial rebuild passed. Initial analyzer findings were fixed in source, without suppressions.

## Timed workload

`MinMaxHardLineBenchmarks.Measure` creates a fresh `FormattedText` and reads `MinWidth`, including construction and production formatter work. Input is `aa` followed by 0, 10 or 100 `\nbbbbb` lines, prepared once in setup. The fresh instance avoids measuring only the cached property accessor.

Windows 11 10.0.26300.9974, Intel Core Ultra 9 185H, x64, SDK 11.0.100. BenchmarkDotNet 0.15.8, InProcessEmitToolchain, six warmups and ten measured iterations, one launch per input. Profilers were off for timing. Baseline is this batch's parent `LineMinMax.cs`; change is the first-line implementation. The same harness and GC defaults were used. Distinct baseline/change assembly hashes were checked; an initial stale net10 assembly candidate was discarded and rebuilt. Final comparisons ran serially after this task's builds and traces ended. Other system workloads were not controlled, so these are local observations rather than a cross-platform performance guarantee. The standard out-of-process BDN net11 job rejected the runtime as `NotRecognized`; in-process runs completed all three matching cases.

Mean ± half of the 99.9% confidence interval, microseconds:

| Runtime | Following lines | Baseline | Change |
| --- | ---: | ---: | ---: |
| .NET 10.0 | 0 | 3.776 ± 1.619 | 2.680 ± 0.3070 |
| .NET 10.0 | 10 | 35.623 ± 1.527 | 22.534 ± 1.1960 |
| .NET 10.0 | 100 | 342.502 ± 37.896 | 196.974 ± 8.9079 |
| .NET 11.0 | 0 | 2.668 ± 0.0419 | 2.723 ± 0.6063 |
| .NET 11.0 | 10 | 34.155 ± 4.2027 | 20.460 ± 0.9674 |
| .NET 11.0 | 100 | 359.640 ± 76.8900 | 204.707 ± 26.9276 |

The zero-following-lines intervals overlap on both runtimes: inconclusive. The semantic correction removes repeated shaping/measurement of later lines, and the following-line samples show lower means. Retain the change for the demonstrated API behavior; broad performance claims require quieter independent measurements.

## Separate profiles and allocation audit

Baseline and changed .NET 11 profiles ran `--minmax-profile`, 100,000 calls on the 100-following-lines input. EventPipe `Microsoft-DotNETCore-SampleProfiler` captured sampled CPU stacks; `gc-verbose` captured separate allocation traces. This dotnet-trace version reserves the literal `cpu-sampling` profile name for its Linux kernel collector, so the Windows trace enabled the .NET sampling provider directly. Profiles were separate from the final timed comparison.

Sampled self/inclusive time shares, baseline then change: `LineBreaker.Break` 12.38%/13.74% then 6.42%/7.56%; `FaceRunShaper.TryShape` 10.84%/19.72% then 5.88%/10.83%. Baseline `LineMinMax.Measure` accounted for 1.03% self and 38.61% inclusive; `LineMinMax.Walk` 8.41% self and 8.62% inclusive. Changed work remains dominated by the independent full `FormattedText` metrics path: `Buffer.BulkMoveWithWriteBarrier` 44.92% self/inclusive and `FormattedText.TryComputeFormatterMetrics` 1.17% self, 84.30% inclusive. Percentages have different denominators and are not absolute CPU speedup measurements.

A scratch C# TraceEvent reader inspected every GC allocation tick and its stack, attributing weighted sampled bytes to the nearest RPF call site. Across process startup and the repeated workload, baseline had 553,355 ticks representing 58,989,189,056 bytes; change had 321,422 ticks representing 34,263,463,776 bytes. These are sampling estimates, not exact per-type object sizes or retained heap measurements.

| Sampled allocation / nearest RPF call site | Baseline weighted bytes | Changed weighted bytes |
| --- | ---: | ---: |
| `Int32[]` / `FaceRunShaper.TryShape` | 8,562,817,272 | 4,377,125,712 |
| `Double[]` / `FaceRunShaper.TryShape` | 4,108,713,760 | 2,024,621,184 |
| `LineSegment` / `LineFetcher.Fetch` | 4,781,946,168 | 2,398,941,488 |
| `LineMinMax` / `LineMinMax.MeasureLine` | 948,555,936 | 10,340,200 |

The input string is prepared once outside the loop; the harness holds one benchmark instance. Framework startup, font caches and setup remain in the process-level traces, while the listed stacks identify the production allocations. The real entry point still allocates extensively for fresh formatted text, shaping buffers, line segments, glyphs and metrics. This is not a zero-allocation result and is not a warmed frame-processing allocation test. The alternative tested was the unchanged all-lines traversal; it does extra work and has the wrong API boundary. No pooling, cache, retained-heap claim or unrelated allocation optimization was introduced. Existing allocation costs beyond this boundary correction remain follow-up work.

Raw BDN results, hashes, CPU/GcVerbose `.nettrace` files and the one-off TraceEvent reader remain outside the repository under `%TEMP%/width165`. Available Windows/native logs are copied to ignored `artifacts/width165`; the Fedora passing summary was captured from its test session. Regression tests and the benchmark/profile entry point remain in the repository; the temporary oracle is not retained there.
