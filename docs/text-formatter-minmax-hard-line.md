# Paragraph widths and emergency justification

## Windows Desktop 11 comparisons

The Windows x64 comparison called `FormatMinMaxParagraphWidth` directly. Both LF and CRLF ended the first hard line of Arial 10 `aa` at 11.12 DIP. The maximum of `FormattedText` can include later lines.

The wider matrix covered 26 strings, three wrapping modes and indents of −7, 0 and 7 DIP. All 234 width pairs agreed within 0.00001 DIP. A second matrix used a generated TrueType font at 10 DIP with 21 strings and two wrapping modes. All 42 pairs agreed at the same tolerance. Examples below use zero indent and `WrapWithOverflow`.

| Text | Font | Minimum DIP | Maximum DIP |
|---|---|---:|---:|
| `a\tbb` | Arial | 45.56 | 51.12 |
| `aa\u00ADbb` | Arial | 14.45 | 22.24 |
| `a\u2060bb` | Arial | 16.68 | 16.68 |
| `A\t\tBB` | Generated | 52 | 92 |
| `A\t  ` | Generated | 34 | 40 |
| `A\u00ADB\u00ADC` | Generated | 10 | 18 |

The generated font has no hyphen glyph. The native comparison used Windows fallback. The portable TUnit fixture disables fallback and measures the hyphen separately to account for its missing-glyph advance.

## Total-fit lines

The native paragraph cache supplied legal breakpoints for four Arial 10 strings at six target widths. Recreating those lengths in RPF matched all 24 line widths and the incremental caret adjustments in ideal units, including Hebrew runs and a combining sequence. In `abcdefghijk` at 40 DIP, seven letters occupied 35.576667 DIP before justification. The six boundary increments in 1/300 DIP were 221, 221, 221, 221, 221 and 222. Additional fractional widths confirmed cumulative rounding. The managed implementation batches adjustments by shaped run.

The comparison used native break lengths. It does not establish identical breakpoint selection. A separate hit-test probe confirmed that a low surrogate, a nonspacing mark and a zero-width non-joiner within a cluster use the trailing advance. A paragraph end after Hebrew text uses the line width. See [formatter measurements](../benchmarks/RPF.TextLayout.Benchmarks/FormatterParagraphEvidence.md) for performance evidence.

## Ordinary lines

Windows x64 comparisons used WPF 11 and RPF with Arial at 10 DIP in ideal mode. For text flowing against the paragraph direction, WPF reports caret positions one ideal unit before the visual edges. This applies to Hebrew in a left-to-right paragraph and Latin in a right-to-left paragraph. The end of the paragraph remains at the line width.

- Nine strings at integer widths from 1 through 64 DIP matched in length, dependent length and truncation in all 576 cases. Five additional sweeps at 1/300 DIP intervals from one ideal unit through 60 DIP matched every transition in the sum of length and dependent length. For ordinary text the observed lookahead limit is the available width plus its integer quotient by 32. For example, two Arial `a` glyphs occupy 3,336 units. At 3,235 units the formatter already depends on the third character.
- Five strings at 15, 30 and 60 DIP produced 39 wrapped and 21 unwrapped line records, following up to four successive lines per input. Lengths, newlines, trailing whitespace, dependency, truncation, overflow, widths, height, baseline, extent and character ellipsis collapse at 12 DIP matched to six decimal places. The inputs included multiple spaces, long words, LF and CRLF.
- With the controlled test face at 36 DIP, `AAAA BBBB` consumes five characters and depends on two more. At 18 DIP, `AAAAAAAA` consumes three, depends on one and reports truncation. In `A\u200DB`, the first two characters share the 6 DIP advance equally.
- Of 45 Arial control cases at 12, 16 and 100 DIP, 34 matched across widths, lengths, dependency, overflow, caret distances rounded to 0.001 DIP, forward navigation and indexed glyph runs. In `ab\u00ADcd` at 16 DIP the visible hyphen ends at 14.45 DIP. At 12 DIP the same three characters occupy 11.12 DIP with no hyphen glyph.

The .NET 11 TUnit formatter suite passed 399 cases on Windows and 399 on Fedora x64 with no failures or skips. The related media suite passed all 53 cases on Fedora. On Windows 52 passed and one Thai word-break test skipped because ICU was unavailable. See [control benchmarks](../benchmarks/RPF.TextLayout.Benchmarks/FormatterControlEvidence.md) for Windows Release measurements.

The 11 remaining differences fall into three groups. For `ab\u2060cd` and `ab\uFEFFcd` WPF reports dependencies of two at 12 DIP and one at 16 DIP, while RPF reports one and two respectively. For `A\u200DB` with and without U+0301 after the joiner, the native first cluster advances 6.116667 DIP and RPF advances 6.67 DIP. At 100 DIP in `abcd\u00AD e`, WPF separates the space and final letter into two indexed runs. RPF groups them. These inputs remain in the inventory.

## Regression coverage

Windows x64 and Fedora 45 x64 each passed all 389 formatter cases under .NET 11 without skips. The related media selection passed 53 of 53 on Fedora and 52 of 53 on Windows. The Windows ICU Thai dictionary check skipped because the library was unavailable. Fedora used the portable assemblies built on Windows with the Linux runtime. MTP inspection of the Windows Cobertura capture reported 79 of 81 lines and 40 of 42 branches covered in `LineMinMax`. The managed platform workflow includes the formatter and dictionary suites.

## First hard-line benchmark

### Timed workload

`MinMaxHardLineBenchmarks.Measure` creates a fresh `FormattedText` and reads `MinWidth`, including construction and production formatter work. Input is `aa` followed by 0, 10 or 100 `\nbbbbb` lines, prepared once in setup. The fresh instance avoids measuring only the cached property accessor.

Windows 11 10.0.26300.9974, Intel Core Ultra 9 185H, x64, SDK 11.0.100. BenchmarkDotNet 0.15.8, InProcessEmitToolchain, six warmups and ten measured iterations, one launch per input. Profilers were off for timing. The comparison measured the original first-line change, independently of the break-unit measurements above. The same harness and GC defaults were used. Distinct baseline/change assembly hashes were checked; an initial stale net10 assembly candidate was discarded and rebuilt. Final comparisons ran serially after this task's builds and traces ended. Other system workloads were not controlled, so these are local observations rather than a cross-platform performance guarantee. The standard out-of-process BDN net11 job rejected the runtime as `NotRecognized`; in-process runs completed all three matching cases.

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

### Separate profiles and allocation audit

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
