# Installed system composite font collisions

The Windows Server 2025 diagnostic run `50715070717` identified duplicate `Global User Interface` sources in `GlyphTypefaceSubsetTests.SystemFontsAreConsistent`. `SystemFontCatalog` read an installed composite file and appended the four built-in composites afterwards. Lookup already gives built-in names precedence. Installed enumeration now omits file composites with those names, using the same case-insensitive comparison and whitespace trimming as lookup. The check runs after parsing the family name, before constructing an unused `SystemCompositeFont`. Explicit locations, which do not include built-ins, retain their files.

## Correctness

- Windows 11 x64, SDK 11.0.100, Release `net11.0`: the four installed-copy cases fail on unchanged production code; the explicit-location case passes. With the fix, all five pass. They cover every built-in name, case differences, preservation of another installed composite, family uniqueness, typeface counts, built-in lookup metrics, and explicit-file metrics.
- Full Windows Media run with the fix: 4888 total, 4872 passed, 16 skipped, zero failed. Existing unobserved `FakeFtpServer` shutdown task exceptions were reported; this run does not resolve them.
- Fedora 45 x64, .NET 11.0.0: all five regression cases pass. The broader `/*/*/*Font*/*` selection passes 235 tests, none skipped. These runs use the portable Windows-built assemblies under WSL.
- The focused Windows Cobertura report was inspected through Mtpunittestmcp: `ReadCompositeFiles` has 9/11 covered lines (81.82%) and 61.11% branch coverage. Its existing unreadable-file catch is outside that focused fixture; existing composite-location tests also pass in the full suite.
- PresentationCore and the benchmark build in Release for `net10.0` and `net11.0`, with zero warnings/errors. macOS and the hosted installed-font rerun remain unverified. No API inventory entry is removed.

TUnit results are under ignored `artifacts/font-collision-baseline`, `font-collision-fixed`, `font-collision-full`, `font-collision-fedora`, and `font-collision-fedora-fonts`.

## Timing

`SystemCompositeCatalogBenchmarks.EnumerateInstalledComposites` rebuilds the installed catalog from four files with built-in family names, with either zero or 32 additional custom composites. Each measured operation performs directory enumeration, parsing, catalog construction, and accesses the public `Fonts.SystemFontFamilies` and `Fonts.SystemTypefaces` collections. The directory replacement seam is bound once to a delegate in setup; reflection and fixture creation are outside measurement. Built-in definitions are warmed in setup. This measures first-use catalog construction repeatedly, rather than the cached property getter or a rendering frame.

Baseline and changed binaries were preserved separately and run sequentially on the same Windows 11 machine (10.0.26300.9974, Intel Core Ultra 9 185H). BenchmarkDotNet 0.15.8 used the in-process toolchain, concurrent workstation GC, five warmup iterations and 12 measurement iterations of 750 ms per case. Final comparisons ran with profilers off, after separate profiling. Runtime versions are .NET 10.0.15 and .NET 11.0.0. Error is the half-width of the 99.9% confidence interval. Host variance is substantial; overlapping intervals are inconclusive.

| Runtime | Additional custom families | Baseline mean ± error | Changed mean ± error |
|---|---:|---:|---:|
| net10.0 | 0 | 255.8 ± 62.06 µs | 199.2 ± 11.38 µs |
| net10.0 | 32 | 2829.0 ± 1347.56 µs | 1429.0 ± 54.47 µs |
| net11.0 | 0 | 209.8 ± 8.92 µs | 212.0 ± 13.21 µs |
| net11.0 | 32 | 1477.0 ± 13.79 µs | 1485.3 ± 8.78 µs |

All four comparisons overlap and are inconclusive. No performance improvement or regression is claimed.

## Separate profiles and allocations

Baseline and changed .NET 11 workloads each rebuilt the 36-file catalog 3000 times after one setup warmup; operation-attributed totals include that warmup invocation. Separate EventPipe traces used `gc-verbose` and `dotnet-sampled-thread-time` (the installed dotnet-trace version's managed sample-profiler profile). Raw traces, preserved binaries, BenchmarkDotNet reports, and the one-off TraceEvent inspection utility are outside the repository at `C:/Temp/rpf-fontcatalog-perf`.

The sample-profiler traces contain 3502 baseline and 3993 changed samples. At the reported 1 ms interval, `ReadCompositeFiles` accounts for approximately 3175/3471 ms inclusive and 2/1 ms self sampled stack time, respectively; `CompositeFontParser` construction accounts for 1827/1946 ms inclusive and 2/0 ms self. These are sampled stack estimates with native and waiting-time limitations, not elapsed timing or a performance comparison. Parsing and opening files dominate the observed stack ancestry; no CPU improvement is inferred.

Allocation ticks whose stack contains the measured operation attribute 1,539,783,728 baseline bytes in 14,224 ticks and 1,521,528,648 changed bytes in 14,167 ticks, approximately 513/507 KB per rebuild. Setup and harness/runtime stacks account for a separate 1,074,152 bytes in ten ticks in each capture. Allocation ticks sample allocation intervals; their type attribution is approximate, and the small total difference does not establish a precise allocation improvement.

The largest sampled categories are XML decoder and character buffers at `CompositeFontParser` construction (baseline approximately 446/434 MB, changed 497/371 MB across 3000 rebuilds), and URI/file-stream/handle allocations under `SystemFontCatalog.ReadCompositeFiles`. Family, typeface, canonical-reference arrays and composite map/event wiring allocations also remain. The streams and reader buffers belong to one catalog construction and are disposed after parsing; the resulting family/typeface/map objects belong to that catalog. System enumeration is lazy and caches its result, so this work occurs outside steady-state frame processing.

The change avoids constructing and wiring shadowed file composites, and avoids their duplicate family/typeface entries. It introduces no new buffer or collection. The XML reader must still inspect each file's actual family name: skipping a presumed built-in filename would miss arbitrarily named files and incorrectly drop custom content. Sharing mutable XML readers or caching names by path without file-change invalidation would change lifetime/concurrency behavior. Those alternatives were rejected for correctness; a wider parser/cache optimization was not attempted. This evidence makes no zero-allocation claim.

Reproduce the benchmark with `dotnet run --project benchmarks/RPF.FontInstance.Benchmarks -c Release -f net11.0 -- --filter '*SystemCompositeCatalogBenchmarks*' --inProcess --warmupCount 5 --iterationCount 12 --iterationTime 750`. Use `-f net10.0` for the other runtime. For separate captures, the benchmark executable accepts `--catalog-profile 3000 32`; collect it under `dotnet-trace collect --profile gc-verbose` or `--profile dotnet-sampled-thread-time`.
