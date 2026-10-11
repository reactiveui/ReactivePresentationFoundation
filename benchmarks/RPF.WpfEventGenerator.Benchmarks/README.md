# WPF event generator target measurements

This workload compares the committed `Directory.Build.targets` with a working copy
that passes `-p:PublishAot=false` to its nested SDK file app. It invokes the real
`RPFGenerateWpfEventApi` target, copied without changes into external snapshots,
with the real schema and generator source. `RPF.WindowsBase` and
`RPF.PresentationFramework` cover small and large generated outputs. Global setup
warms both variants and checks that the generated sources match exactly.

The outer target and benchmark use Release on net10.0 / net11.0. The real target
does not forward Configuration to the nested file app, so that app retains its
SDK default Debug configuration in both variants. SDK selection is pinned per
snapshot. Empty Directory.Build files isolate unrelated repository build hooks
and analyzers equally in both variants; measurements therefore do not describe
the cost of a complete repository build. Source/schema copying and snapshot
preparation are outside timing; target evaluation, the target's own source copy,
nested SDK invocation and generator operation are inside timing.

## Reproduction

Use a fresh directory outside the repository. Raw results and traces must remain
outside the repository.

```powershell
./Prepare-Snapshots.ps1 -ScratchRoot C:/Temp/rpf-wpf-generator-new -BaselineRevision 0eab860b8
$env:RPF_GENERATOR_BENCHMARK_ROOT = 'C:/Temp/rpf-wpf-generator-new'
dotnet run -c Release -f net10.0 -- --filter '*' --unrollFactor 1 --artifacts C:/Temp/rpf-wpf-generator-new/bdn-net10
dotnet run -c Release -f net11.0 -- --filter '*' --unrollFactor 1 --artifacts C:/Temp/rpf-wpf-generator-new/bdn-net11
dotnet run -c Release -f net11.0 -- --alternating RPF.WindowsBase 25
dotnet run -c Release -f net10.0 -- --alternating RPF.PresentationFramework 50
dotnet run -c Release -f net10.0 -- --alternating RPF.WindowsBase 50
```

The in-process BenchmarkDotNet toolchain works around BenchmarkDotNet 0.15.8's
unrecognized .NET 11 runtime moniker. Each measured operation still starts a fresh
`dotnet msbuild` process and its nested SDK/generator processes. Five warmups,
15 measured iterations, one invocation and unroll factor one are used. Both
variants disable shared compilation and CLI telemetry. The alternating command
is a supplemental paired-order check with five warmup pairs, not a substitute
for BenchmarkDotNet. Warm-cache timings exclude first restore and cold compilation.

The candidate is the working `Directory.Build.targets`; check its SHA256 against
the value below before comparing a later checkout. The candidate remains
uncommitted while its net10 regression is investigated.

A scratch-only follow-up changed the candidate's nested file app to Release while
leaving the baseline's default Debug setting. On net10, PresentationFramework was
587.5 ± 6.37 ms versus 612.4 ± 15.70 ms, and WindowsBase was 589.1 ± 13.23 ms
versus 611.0 ± 14.89 ms (baseline / candidate, 99.9% intervals). The first
intervals do not overlap; the second do. The outputs matched in setup. This did
not demonstrate a correction to the slowdown, so the experiment was not applied
to the working target and was not extended to net11.

## Windows evidence, 2026-12-08

Windows 11 10.0.26300.9974; Intel Core Ultra 9 185H; Concurrent Workstation GC;
SDKs 10.0.404 and 11.0.100; runtimes 10.0.15 and 11.0.0. Baseline revision
`0eab860b8f32e6c46147d4c0a81017a873723c9b`; candidate targets SHA256
`4A9A36CF68A5B58581A4F506694EC8439707884F9D294BA8403AEA4BD8D53BB8`.
Scratch: `C:/Temp/rpf-wpfgenerator-1208`.

Initial successful BenchmarkDotNet pass (mean ± half 99.9% confidence interval):

| Runtime | Owner | Baseline | Candidate |
| --- | --- | ---: | ---: |
| net10 | PresentationFramework | 617.2 ± 27.04 ms | 634.4 ± 35.45 ms |
| net10 | WindowsBase | 619.8 ± 20.21 ms | 641.9 ± 26.48 ms |
| net11 | PresentationFramework | 539.1 ± 25.88 ms | 544.4 ± 26.58 ms |
| net11 | WindowsBase | 499.9 ± 16.15 ms | 580.3 ± 49.68 ms |

All intervals overlap except the initial net11 WindowsBase pass. A subsequent
WindowsBase BenchmarkDotNet pass was 485.8 ± 18.51 ms versus 503.5 ± 21.77 ms
(overlapping intervals). An alternating-order run with 25 operations per variant
was 486.04 ± 14.29 ms versus 495.90 ± 14.10 ms (approximate 99.9% Student-t
intervals). The first apparent 16% slowdown was not reproduced; its cause remains
unresolved. These results establish neither a performance improvement nor a
consistent regression.

A second alternating-order run after expanded allocation collection was
502.00 ± 13.57 ms versus 511.22 ± 10.45 ms, again with overlapping approximate
99.9% intervals (25 operations per variant). Alternating order therefore did not
reproduce the initial slowdown. The exact reason for the first outlier pass has
not been identified.

Profiler-off BenchmarkDotNet pass after expanded allocation trace collection,
before the EventPipe CPU captures:

| Runtime | Owner | Baseline | Candidate |
| --- | --- | ---: | ---: |
| net10 | PresentationFramework | 629.4 ± 26.26 ms | 639.5 ± 16.87 ms |
| net10 | WindowsBase | 622.2 ± 22.12 ms | 634.1 ± 18.34 ms |
| net11 | PresentationFramework | 509.7 ± 27.84 ms | 530.1 ± 20.91 ms |
| net11 | WindowsBase | 506.4 ± 22.37 ms | 509.5 ± 10.24 ms |

All intervals in this pass overlap; this pass alone establishes no timing change.
Generated outputs match in every successful setup: WindowsBase 23,787 bytes and
PresentationFramework 44,334 bytes. The later checks below provide stronger
evidence of a small net10 slowdown.

### After-CPU BenchmarkDotNet repeat

After the EventPipe CPU captures, both runtimes were rerun with profilers off,
using the same snapshots, workload, Release harness and GC settings. Complete
results from `bdn-net10-after-cpu/results` and `bdn-net11-after-cpu/results`
(mean ± half 99.9% confidence interval):

| Runtime | Owner | Baseline | Candidate |
| --- | --- | ---: | ---: |
| net10 | PresentationFramework | 589.6 ± 7.75 ms | 603.4 ± 3.13 ms |
| net10 | WindowsBase | 584.2 ± 5.45 ms | 596.7 ± 4.07 ms |
| net11 | PresentationFramework | 494.8 ± 24.17 ms | 491.9 ± 6.59 ms |
| net11 | WindowsBase | 495.6 ± 22.28 ms | 511.3 ± 28.35 ms |

The net10 intervals do not overlap: candidate means are 2.34% and 2.14% slower
for PresentationFramework and WindowsBase respectively. Both net11 intervals
overlap and are inconclusive. The net10 result prompted the paired repeats below;
it must not be omitted because earlier passes were inconclusive.

### Net10 paired-order repeat

After the net11 run exited, four serial runs used the existing `--alternating`
entry point: PresentationFramework A, WindowsBase A, WindowsBase B, then
PresentationFramework B. Each run has five warmup pairs and 50 measured pairs,
with baseline/candidate order reversed every round. These use the same net10.0
Release harness, real target, snapshots and warmed caches; no source changed.
Each setup again checked identical generated output. No other benchmark or
profiler process was active at the start or end, and the profiling environment
variables checked at startup were absent. CLI telemetry was disabled.

Values below are mean ± approximate half 99.9% Student-t interval. The paired
difference is calculated from candidate minus baseline within each round, using
50 differences, 49 degrees of freedom and critical value 3.500163. No observations
were discarded. Percentages divide the mean difference by the baseline mean.

| Owner / run | Baseline | Candidate | Paired difference | Mean difference |
| --- | ---: | ---: | ---: | ---: |
| PresentationFramework A | 598.12 ± 10.48 ms | 613.06 ± 12.65 ms | +14.94 ± 16.13 ms | +2.50% |
| PresentationFramework B | 595.73 ± 7.71 ms | 609.61 ± 10.02 ms | +13.88 ± 11.80 ms | +2.33% |
| WindowsBase A | 594.61 ± 8.26 ms | 611.76 ± 10.01 ms | +17.15 ± 10.95 ms | +2.88% |
| WindowsBase B | 594.13 ± 8.62 ms | 610.57 ± 10.11 ms | +16.43 ± 12.36 ms | +2.77% |

PresentationFramework A remains inconclusive because its paired interval includes
zero. PresentationFramework B and both WindowsBase paired intervals exclude zero.
The ordinary per-variant intervals overlap in all four runs; those comparisons
alone are inconclusive. Pairing supplies additional evidence, clearest for
WindowsBase where both repeats agree, of a small net10 regression of roughly
2–3% for this warm target workload. The earlier conclusion that no repeatable
regression was established no longer describes all the evidence. The initial
net11 16% result is still not reproduced by these net10 checks.

Order affects individual samples. WindowsBase A's mean paired differences split
into +28.59 ± 14.67 ms when baseline runs first and +5.71 ± 13.88 ms when candidate
runs first; WindowsBase B gives +14.51 ± 14.30 ms and +18.35 ± 22.48 ms respectively
(25 pairs per order, approximate 99.9% intervals). The split is not stable across
repeats, and no causal startup mechanism has been isolated. The machine was free
of competing benchmark/profiler workloads, but ordinary desktop processes were
active: a two-second preflight sample recorded 2.02 CPU-seconds for ChatGPT and
0.77 for the invoking PowerShell process. This was not a fully idle or controlled
thermal environment. Fixed alternating order and sequential process timings can
retain autocorrelation; the interval calculations do not model it. Do not infer
complete-build costs, cross-platform effects or a precise general regression rate.
The paired follow-up did not change production code. The separate Release
experiment above did not establish a correction.

Raw samples `alternating-net10-{pf,wb}-{a,b}.csv`, the calculation script
`Analyze-Net10Pairs.ps1`, `alternating-net10-analysis.json`, and preflight CPU and
environment records remain under the scratch root, outside the repository.

## Allocation and CPU captures

EventPipe uses `Microsoft-Windows-DotNETRuntime:0x8003:5`, the dotnet-trace
`gc-verbose` provider configuration, inherited by the real target's complete
process tree, with `{pid}.nettrace` output paths. This captures the generator
process separately from outer MSBuild and nested SDK/harness costs. The first
capture accidentally retained CLI telemetry; `gc-v2-*` and `gc-repeat-*` disable
telemetry consistently with the benchmark and supersede it for comparison.
`gc-v2-analysis.txt` and `gc-repeat-analysis.txt` contain parsed type/call-site
weights. The analysis tool and raw traces remain in the scratch directory.

The initial telemetry-disabled generator traces sampled strings created by
`StringBuilder.ToString`, StringBuilder/char-array growth, UTF-8 decoding, and
reflection/cache objects in the candidate. Nearest RPF site is the real generator's
`Program.<Main>`. Single-process allocation weights were 727,640 / 1,262,880 bytes
on net10 and 626,336 / 1,290,552 bytes on net11 (baseline / candidate). These are
sampled weights, not exact allocated totals; the initial six to eleven events per
process were too few to establish an allocation regression. Repeated captures
cover ten fresh generator processes per variant/runtime, each producing the same
sampled weights as the initial capture: aggregate baseline/candidate weights are
7,276,400 / 12,628,800 bytes on net10 and 6,263,360 / 12,905,520 bytes on net11.
These remain sampled weights, not exact totals or unprofiled allocation rates.
No zero-allocation claim is made.
The generator's complete string output is existing behavior and was not optimized
by this target-policy change.

The runtimeconfig files explain a material attribution limit. Baseline's implicit
AOT settings turn off `System.Diagnostics.Tracing.EventSource.IsSupported` and
`System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported`, along
with other feature switches. The candidate's managed file app removes those
settings. Candidate-only DynamicResolver/reflection/cache samples may therefore
include tracing startup work enabled by the profiler itself. This has not been
isolated experimentally. The observed profiled allocation difference supports
no conclusion about unprofiled allocation regressions. Do not treat sampled
weights as exact byte counts or remove this limitation when reporting results.

User-wide dotTrace 2026.3.1 captured `Sampling` with `ThreadTime` and
`--profile-child` for both variants on both SDKs, producing three process snapshots
per invocation under `cpu-net*-*.dtp` and companion files. CPU captures were run
separately from timing. The CLI does not export analyzed self/inclusive method
times; snapshots have not been inspected in the UI. CPU bottleneck attribution
from those snapshots therefore remains unverified.

### EventPipe sampled stack attribution

A separate collection invokes the real PresentationFramework target 30 times per
variant/runtime, alternating baseline/candidate order each round. It retains the
real nested generator's unchanged source, schema, runtimeconfig and Debug build;
no synthetic loop replaces production work. Telemetry is disabled. Process-tree
capture uses `Microsoft-DotNETCore-SampleProfiler:0:5` plus
`Microsoft-Windows-DotNETRuntime:0x18:5` for loader/JIT events, with
`DOTNET_EnableEventPipe=1` and `{pid}.nettrace` output paths. TraceEvent 3.2.5 resolves
stacks and selects only processes named `GenerateWpfEventApi`, excluding both
outer MSBuild and the nested SDK host. All 120 target invocations succeeded and
the four final generated files have identical SHA256
`419F276A2A98E7B20053B55038FD5C5DD7EF48F9B9A3D5F9974717D5BC8367D7`.

| Runtime | Variant | Generator traces | Managed samples | External samples | Samples beneath RPF Main |
| --- | --- | ---: | ---: | ---: | ---: |
| net10 | Baseline | 30 | 83 | 170 | 249 |
| net10 | Candidate | 30 | 190 | 312 | 112 |
| net11 | Baseline | 30 | 59 | 178 | 159 |
| net11 | Candidate | 30 | 183 | 228 | 88 |

The median interval between consecutive samples on the same generator thread is
1.9985 / 1.9986 ms on net10 and 2.0014 / 1.9989 ms on net11
(baseline / candidate). The following **sampled stack weights**, in milliseconds,
are sample counts multiplied by that median interval, summed across 30 processes.
Self means the resolved leaf frame; inclusive counts a method once per stack.
Rows include all stacks in the selected generator processes, not just descendants
of Main. Inclusive rows overlap and must not be added. Values are rounded to
0.1 ms and are neither exact method durations nor confidence intervals.

| Runtime | Resolved method | Baseline self / inclusive | Candidate self / inclusive |
| --- | --- | ---: | ---: |
| net10 | `Program.<Main>$` | 22.0 / 497.6 | 14.0 / 223.8 |
| net10 | `JsonDocument.Parse(string, JsonDocumentOptions)` | 18.0 / 243.8 | 18.0 / 127.9 |
| net10 | `File.ReadAllText(string, Encoding)` | 18.0 / 193.9 | 6.0 / 48.0 |
| net10 | `SearchValues.Create(ReadOnlySpan<char>)` | 67.9 / 123.9 | 60.0 / 107.9 |
| net10 | `EventSource.InitializeDefaultEventSources()` | 0 / 0 | 4.0 / 755.5 |
| net11 | `Program.<Main>$` | 14.0 / 318.2 | 18.0 / 175.9 |
| net11 | `JsonDocument.Parse(string, JsonDocumentOptions)` | 18.0 / 122.1 | 8.0 / 70.0 |
| net11 | `File.ReadAllText(string, Encoding)` | 8.0 / 152.1 | 2.0 / 64.0 |
| net11 | `SearchValues.Create(ReadOnlySpan<char>)` | 14.0 / 54.0 | 4.0 / 36.0 |
| net11 | `EventSource.InitializeDefaultEventSources()` | 0 / 0 | 4.0 / 531.7 |

These samples locate the real generator's schema/file reading and JSON parsing
call chains. Candidate EventSource initialization has 378 / 266 inclusive samples
on net10 / net11, with reflection/attribute discovery beneath it; no such frame
appears in the baseline. This confirms that the profiled startup paths differ,
consistent with the runtimeconfig switches above. It does not establish how much
of that difference occurs without tracing, or prove an improvement from the
candidate's lower sampled Main weight.

EventPipe's sample profiler observes managed thread stacks, including external
transitions, JIT and potentially blocking native calls. These captures have no
kernel scheduler or native CPU stacks, so the weights must not be reported as
exclusive CPU consumption. A resolved leaf can be the last managed caller of
unresolved native work. Fresh generators have only a few samples each; repetition
increases the aggregate but does not remove startup perturbation or sampling
uncertainty. No CPU hotspot ranking, zero-cost claim, or unprofiled speedup or
regression is established. Scheduler-aware CPU attribution remains unverified.
Raw captures, `Collect-CpuEventPipe.ps1`, the `cpu-reader` tool and full per-method
counts are outside the repository under `cpu-eventpipe-net*`,
`cpu-eventpipe-analysis.txt` and `cpu-eventpipe-analysis.json` in the scratch root.

The failed initial default-toolchain and SDK-contaminated runs contain no valid
timing evidence. Only successful in-process passes reported above are evidence.
Linux/macOS timings, cold-build performance and complete repository build costs
were not measured by this workload.
