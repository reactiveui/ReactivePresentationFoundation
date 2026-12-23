# Shared face advance cache concurrency

The baseline is `51137aa83a29946cc1da5f93d0502b764bd7257e`. A shared `FaceAdvanceCache` used an ordinary dictionary with concurrent reads and writes. Cold parallel formatting reproduced process failure during both runtime profile attempts. The fix uses a `ConcurrentDictionary<ushort, double>` with one write stripe and lock-free warmed reads. The value overload of `GetOrAdd` avoids allocating value factories. The cache remains owned by its face and has at most 65,536 glyph keys.

The metrics view contains a readonly glyph count and accessor. Its accessor reads retained metrics arrays; `OpenTypeFontData` initializes optional data through default thread-safe `Lazy<T>`, and CFF decoding creates per-call spans and decoder state. Duplicate concurrent metric reads are safe.

## Verification

Release builds of the media tests and standalone benchmark pass for `net10.0` and `net11.0`, with no warnings. The two dedicated TUnit tests pass on Windows and Fedora 45 WSL (`RPF-Fedora45-Dev`, `TMPDIR=/tmp`) on both runtimes: 2 passed, 0 failed, 0 skipped per platform/runtime. Fedora ran the portable assemblies built from this Windows source checkout. macOS was not verified. `RPFWithoutAppleTargets=true` was set for builds.

The parallel regression covers eight callers, eight new cache instances, and 4,096 glyph IDs per cache, including missing glyphs. It compares exact double bit patterns during concurrent insertion and all warmed values afterwards. The allocation regression warms 10,000 reads and measures another 10,000 reads with thread-local allocation counters: zero managed bytes. This counter is a focused regression check, not a substitute for tracing. MTP MCP inspected the coverage: `GetAdvance` has 100% line and branch coverage; unchanged glyph-map methods are outside these tests.

## Timing

BenchmarkDotNet 0.15.8 runs the actual `FormattedText` construction and `Width` computation for 32 and 1,024 characters with one and eight callers. Each operation includes paragraph formatting; text preparation is outside measurement. Eight-caller cases include `Parallel.For` overhead. In-process execution uses copied Release binaries to preserve the exact baseline and candidate assemblies. Both use Concurrent Workstation GC, Windows 11 10.0.26300.9974, Intel Core Ultra 9 185H, 16 physical / 22 logical cores, .NET 10.0.15 and .NET 11.0.0. Each case has six warmups and twelve 500 ms measured iterations. Errors are half-widths of 99.9% confidence intervals. Overlapping intervals are inconclusive. This is a shared development host; scheduling and background activity limit generalization.

The initial per-face lock candidate was rejected: on .NET 11 its eight-caller 1,024-character case measured 1,970.336 ± 156.7986 microseconds. The corresponding unchanged .NET 11 baseline was 348.975 ± 40.1271 microseconds in the initial pass.

Final paired measurements follow separate profiling with all profilers off.

| Runtime | Characters / callers | Baseline µs | Concurrent cache µs | Interpretation |
| --- | --- | ---: | ---: | --- |
| .NET 10 | 32 / 1 | 5.794 ± 0.3828 | 6.489 ± 0.2709 | Small measured overhead |
| .NET 10 | 32 / 8 | 21.869 ± 1.5047 | 20.951 ± 1.7666 | Inconclusive |
| .NET 10 | 1024 / 1 | 159.677 ± 8.2371 | 154.488 ± 6.5998 | Inconclusive |
| .NET 10 | 1024 / 8 | 326.615 ± 2.4894 | 334.068 ± 34.7853 | Inconclusive |
| .NET 11 | 32 / 1 | 6.768 ± 0.2569 | 6.866 ± 0.3235 | Inconclusive |
| .NET 11 | 32 / 8 | 23.081 ± 0.6301 | 22.598 ± 0.8591 | Inconclusive |
| .NET 11 | 1024 / 1 | 156.736 ± 5.5499 | 152.659 ± 7.0615 | Inconclusive |
| .NET 11 | 1024 / 8 | 329.555 ± 24.4922 | 334.074 ± 28.5613 | Inconclusive |

Retain the concurrent cache for correctness. The shortest .NET 10 single-caller case costs approximately 0.695 µs per full format operation in this pass. Every other paired interval overlaps; no speedup is claimed. This retains concurrent formatting throughput without the large lock contention observed in the rejected implementation.

Reproduction: build `benchmarks/RPF.FaceAdvance.Benchmarks` in Release for both runtimes with the baseline or candidate cache, copy each complete output separately, and run each runtime's DLL with `--filter '*FaceAdvance*' --inProcess --warmupCount 6 --iterationCount 12 --iterationTime 500 --artifacts <outside-repo-path>`. `--profile` runs the allocation/CPU workload. Do not run collectors during timing.

## CPU and allocation traces

Raw output and one-off trace reader stay outside the repository at `C:/Temp/cache188-perf/`; TUnit receipts are under `C:/Temp/cache188-final-test10`, `cache188-final-test11`, and `/tmp/cache188-final10` / `final11` on Fedora. The reader uses TraceEvent and attributes allocation ticks to the nearest RPF media stack frame.

Separate EventPipe SampleProfiler (`Microsoft-DotNETCore-SampleProfiler:0:4`) and `gc-verbose` captures each run 100,000 public formatting batches, eight callers and 1,024 characters, on both runtimes. The baseline is warmed sequentially before parallel work because cold parallel baseline initialization crashes. The candidate cold setup succeeds. The measured main loop is identical. Successful baseline and candidate captures contain hundreds of thousands of stack samples and plentiful allocation ticks; failed cold baseline captures are excluded from comparison.

No sampled allocation is attributed to `FaceAdvanceCache` in either successful baseline or candidate GC trace. This does not prove cold initialization is allocation-free. The concurrent dictionary allocates its table, stripe and bucket storage, and nodes for new glyph entries; these are retained by the face cache. This trades cold cache storage for safe concurrent publication without serializing every warmed glyph read. A per-face lock was tried and rejected due to measured contention. Cache initialization is setup rather than a frame operation. Whole formatting remains allocation-heavy: nearest RPF sites include `FaceRunShaper.TryShape` (`Int32[]`, `Double[]`), `Segment.AddTo` (arrays), and `LineFetcher.Fetch` (`String`). Those existing allocations are outside this focused cache repair. No whole-formatter allocation or performance claim is made.

CPU traces are stack-sampling evidence only; no CPU bottleneck or speedup is inferred from these profiled runs. Baseline/candidate sample counts differ with execution duration and scheduling.

| Runtime / implementation | All stack samples | Samples with an RPF media frame | Samples whose top frame is RPF media |
| --- | ---: | ---: | ---: |
| .NET 10 baseline | 246,610 | 72,071 | 21,817 |
| .NET 10 concurrent cache | 280,414 | 81,365 | 26,359 |
| .NET 11 baseline | 240,635 | 72,483 | 21,482 |
| .NET 11 concurrent cache | 257,789 | 77,944 | 24,140 |
