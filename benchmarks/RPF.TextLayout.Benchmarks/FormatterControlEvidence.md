# Formatter control evidence

Release builds for net10.0 and net11.0 passed with zero warnings or errors using RPFWithoutAppleTargets=true and BuildProjectReferences=false. Baseline binaries matched merged PR172 before edits. Optimized binaries include direct final shaping storage and shared source substrings.

Windows 11 x64 on Intel Core Ultra 9 185H with .NET SDK 11.0.100, .NET 10.0.15 and .NET 11.0.0. Both hosts use concurrent workstation GC. BenchmarkDotNet 0.15.8 in-process emit runs five warmups and fifteen 250ms iterations. Reported error is the half-width of the 99.9% confidence interval. All final timing pairs ran after profiling ended.

FormatLine formats and disposes an ordinary short line with soft hyphens, word joiners or ZWJ. HitDistances performs five prepared public lookups for Latin, combining, Hebrew or ZWJ text. Sources and setup stay outside measurement. Results cover these representative short inputs and do not establish behavior at other paragraph sizes or on other platforms.

## Independent profiles

Eight EventPipe traces cover separate baseline and optimized CPU and GcVerbose runs on both runtimes. Each run repeats three formatting calls and two hit-distance workloads 500,000 times. The CPU collector uses SampleProfiler stacks through dotnet-sampled-thread-time. Counts below give sampled self and inclusive time for the public FormatLine stack.

| Runtime | Baseline samples | Optimized samples | Baseline self / inclusive | Optimized self / inclusive |
| --- | --- | --- | --- | --- |
| net10 | 2245 | 1928 | 1 / 2076 | 0 / 1581 |
| net11 | 2020 | 2410 | 4 / 1943 | 0 / 2113 |

CPU stack attribution varies with JIT inlining and trace coverage. These counts locate formatting costs and do not prove a speedup. Timing below supplies the performance comparison.

## Allocation audit

GcVerbose captures about 62,000 allocation ticks per run. The external TraceEvent reader attributes each tick to the nearest RPF call site and lists setup or harness separately. Summing the reported tick estimates gives the following approximate byte rates per mixed iteration containing three FormatLine operations and ten hit lookups.

| Runtime | Baseline bytes | Optimized bytes |
| --- | --- | --- |
| net10 | 13251 | 13433 |
| net11 | 13253 | 13437 |

These statistical rates include setup and harness costs and are not exact object sizes. The approximately 1.4% difference is unresolved at this sampling precision. Optimized net10 shaping Int32 arrays account for approximately 721 MB over the run while AddShaped LineSegment accounts for 813 MB. Direct final storage removes transient shaping copies. When digit substitution leaves the source unchanged, shaping and layout use the same substring. Owned line segments, ShapedRunData and invisible-control advances remain needed for independent returned lines and source-position preservation. No mutable buffer pooling was added. Existing allocation-heavy FormatLine construction remains outside steady-state rendering. No zero-allocation claim is made.

Raw traces, ETLX files, analysis and timing logs remain outside the repository under `C:/Temp/rpf218`. No Linux or macOS performance run was available.

## Final paired timings


FormatLine values are microseconds per call.

| Runtime | Input | Baseline ± error | Optimized ± error |
| --- | --- | --- | --- |
| net10 | SoftHyphen | 2.650 μs ± 0.3977 μs | 2.380 μs ± 0.0710 μs |
| net10 | WordJoiner | 2.647 μs ± 0.0674 μs | 2.314 μs ± 0.0738 μs |
| net10 | Zwj | 1.427 μs ± 0.1072 μs | 1.205 μs ± 0.0262 μs |
| net11 | SoftHyphen | 2.519 μs ± 0.0666 μs | 2.089 μs ± 0.0156 μs |
| net11 | WordJoiner | 2.474 μs ± 0.0316 μs | 2.032 μs ± 0.0153 μs |
| net11 | Zwj | 1.212 μs ± 0.0209 μs | 1.112 μs ± 0.0174 μs |

HitDistances values are nanoseconds per five lookups.

| Runtime | Input | Baseline ± error | Optimized ± error |
| --- | --- | --- | --- |
| net10 | Combining | 43.35 ns ± 3.014 ns | 32.84 ns ± 0.969 ns |
| net10 | Latin | 41.64 ns ± 0.815 ns | 34.84 ns ± 0.791 ns |
| net10 | Rtl | 41.32 ns ± 3.136 ns | 36.79 ns ± 0.424 ns |
| net10 | Zwj | 40.45 ns ± 0.848 ns | 35.06 ns ± 0.885 ns |
| net11 | Combining | 44.22 ns ± 0.875 ns | 39.94 ns ± 0.965 ns |
| net11 | Latin | 43.40 ns ± 0.967 ns | 40.74 ns ± 0.516 ns |
| net11 | Rtl | 43.13 ns ± 0.917 ns | 39.48 ns ± 0.588 ns |
| net11 | Zwj | 43.54 ns ± 1.390 ns | 40.72 ns ± 0.594 ns |

The net10 soft-hyphen intervals overlap and are inconclusive. Other measured timing intervals do not overlap and favor the optimized candidate. FormatLine improves approximately 13–16% on net10 for word joiner and ZWJ, and 8–18% on net11 across all three inputs. Hardware scheduling and thermal drift limit extrapolation beyond this session. Allocation sampling does not establish a reduction in total allocation volume.
