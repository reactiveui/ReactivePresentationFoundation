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
