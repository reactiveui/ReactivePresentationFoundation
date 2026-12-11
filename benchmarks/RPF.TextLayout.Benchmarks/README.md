# Wrapped text benchmark

This benchmark measures four wrapped labels from the dashboard's binding-validation workspace with the portable Skia text backend. Each operation creates and measures new `TextBlock` instances at a 220-DIP width. It exercises repeated prefix shaping; it does not measure a native window, the compositor, or cold application startup.

Build and run from the repository root:

```powershell
dotnet build benchmarks/RPF.TextLayout.Benchmarks/RPF.TextLayout.Benchmarks.csproj -c Release -m:1
dotnet benchmarks/RPF.TextLayout.Benchmarks/bin/Release/net10.0/RPF.TextLayout.Benchmarks.dll --filter '*WrappedTextBenchmarks*' --inProcess --warmupCount 5 --iterationCount 15
```

On 13 November 2026, separate in-process BenchmarkDotNet runs on a Windows 11 i7-12650H using .NET 10.0.14 measured 65.43 ± 0.41 ms before bounded shaper reuse and 1.757 ± 0.030 ms afterward. Managed allocation was 770.16 KB and 640.65 KB per operation respectively. These are warm detached-control measurements on one machine, not general startup or cross-platform guarantees. The normal out-of-process BenchmarkDotNet harness exceeded its two-minute build limit on that machine, so the reported runs used the in-process toolchain in separate application processes.

For an end-to-end check, three alternating cold launches of the same Windows portable dashboard output differed only in the `RPF.Wpf.Skia` assembly. Constructing and showing the validation window together took 3.01, 7.33 and 7.25 seconds before the change, and 0.74, 0.70 and 0.61 seconds with the initial pool implementation. All six runs produced passing collection and validation receipts. A subsequent launch with the final, testable factory implementation took 1.05 seconds for construction and `Show` together. These observations do not replace interactive visual checks or establish Fedora or native desktop performance.

A separate GC-verbose EventPipe recording of the optimized benchmark contained about 2.01 GB of sampled allocation weight across the full benchmark process. About 46.2 MB of sampled weight had a `SkiaShaperPool` frame; the largest attributed types were the glyph and position arrays returned by SkiaSharp. The samples also included about 2.8 MB attributed to the pool's stack objects. These sampled totals include warmup and harness activity and are not per-operation allocation counts; use the BenchmarkDotNet managed allocation column for that comparison.

## Block container range text

`BlockContainerRangeTextBenchmarks` reads `TextRange.Text` for a whole document of 64 paragraphs with 0, 8 or 64 block containers. A container now adds a paragraph break to the text, as `TextRangeBase.GetTextInternal` writes it.

On 10 December 2026, on a 4-core Linux container, in-process BenchmarkDotNet runs (10 warmup, 25 iterations) of the unchanged and changed builds in separate processes gave these means with the 99.9% error half-interval:

| Runtime | Containers | Before | After |
|---|---:|---:|---:|
| net10.0 | 0 | 1.997 ± 0.295 µs | 1.923 ± 0.014 µs |
| net10.0 | 8 | 3.528 ± 0.293 µs | 4.477 ± 0.299 µs |
| net10.0 | 64 | 4.515 ± 0.308 µs | 5.233 ± 0.171 µs |
| net11.0 | 0 | 1.932 ± 0.191 µs | 2.012 ± 0.066 µs |
| net11.0 | 8 | 3.270 ± 0.221 µs | 4.136 ± 0.268 µs |
| net11.0 | 64 | 4.562 ± 0.254 µs | 5.685 ± 0.541 µs |

Documents without containers are unchanged (overlapping intervals). Documents with containers read about 0.7 to 1.1 µs slower, which is the longer text; the intervals do not overlap. No EventPipe allocation trace or profile was collected, so this records no allocation finding. Windows and macOS were not run, and a single machine with a short in-process run is the measurement limit.
