# Empty formatted text metrics evidence

Windows x64, Release, .NET 10 and 11, BenchmarkDotNet in-process toolchain, five warmups and fifteen measured iterations, same machine and default GC. Each operation constructs FormattedText and reads Width, Height, Baseline and WidthIncludingTrailingWhitespace. A deterministic ITextMeasurer returns text.Length * fontSize and fontSize. Lengths 0, 32 and 1024 cover empty and nonempty input. Constructor work is included; service registration and input generation are setup. No MemoryDiagnoser is used.

| Runtime | Length | Baseline ns ± BDN error | Candidate ns ± BDN error |
|---|---:|---:|---:|
|10|0|105.2 ± 16.93|60.04 ± 2.185|
|10|32|288.6 ± 26.75|245.35 ± 9.171|
|10|1024|3203.6 ± 665.62|2745.56 ± 61.988|
|11|0|91.16 ± 8.741|51.85 ± 1.450|
|11|32|279.86 ± 27.625|234.04 ± 6.277|
|11|1024|2842.45 ± 126.256|2691.22 ± 55.888|

The empty cases have nonoverlapping reported intervals. Nonempty net11/1024 overlaps and is inconclusive. Brief trace collection overlapped the net10 nonempty pass, and a build overlapped its final case; those nonempty results are inconclusive. Profilers were off during both empty timed cases and the net11 candidate timing. Baseline binaries were copied from C:/Temp/rpf-color-baseline-net{10,11}-bin; candidate binaries came from src/RPF.PresentationCore/bin/Release/net{10,11}.0. This is evidence for an uncommitted candidate, not a parity claim.

## CPU and allocation captures

Separate ten-million-operation empty workloads were collected with Microsoft-DotNETCore-SampleProfiler and gc-verbose EventPipe. Raw captures are C:/Temp/rpf-empty-{baseline,changed}{10,11}-{cpu,gc}.nettrace; GC analysis text uses the same stem with .txt. The existing scratch TraceEvent reader at C:/Temp/rpf-packed-trace-reader attributes allocation tick weights to nearest RPF frames. Weighted bytes are sampled estimates, not exact object sizes or retained heap. Constructor allocations often have no resolved RPF frame and appear as setup/harness; FormattedText, Style and Style[] belong to construction within the measured operation.

Baseline BuildLayout sampled self/inclusive CPU: net10 34.80%/45.77%; net11 39.13%/50.50%. Candidate BuildLayout no longer appears in the top CPU entries; inlining limits attribution and no absolute CPU cost is inferred from percentages.

Allocation weights across 10M operations: baseline Line[] at BuildLayout 2.074GB/net10, 2.069GB/net11; absent from candidate top entries. Layout remains about 560MB baseline and 562MB candidate; List<Line> about 313MB baseline and 319MB candidate. FormattedText construction remains about 2.72GB, Style about 641–646MB and Style[] about 234–237MB. These are not zero-allocation workloads. Remaining Layout/List allocations require follow-up if optimizing further; this benchmark does not establish their necessity or alternatives.

## Reproduction

The project normally references production projects. For isolated comparisons pass `-p:RpfBinaryDirectory=<absolute snapshot directory>` when building, together with explicit `-p:TargetFramework=net10.0 -p:TargetFrameworks=net10.0` (or net11.0). System.IO.Packaging is explicit so binary-reference builds resolve WindowsBase initialization dependencies.

Run the resulting DLL with `--filter '*Metrics*' --inProcess --warmupCount 5 --iterationCount 15 --artifacts <scratch directory>`. Run `dotnet-trace collect --profile gc-verbose --output <scratch>.nettrace -- dotnet <benchmark.dll> --trace` for allocation capture; replace profile with `--providers Microsoft-DotNETCore-SampleProfiler` for CPU. Keep collectors separate from timed runs. Linux and macOS performance were not measured.
