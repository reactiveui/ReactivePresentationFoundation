# Separator-before-colon candidate: 9 December 2026

This evidence concerns an uncommitted custom-place candidate on Windows 11 x64,
using Release .NET 10.0.15 and .NET 11.0.0. `DrivePlaceBenchmarks` measures
the shared resolver with deterministic callbacks and the production GTK worker
through its probe adapter. `slash-colon` is `missing-rpf/a:first`, and
`backslash-colon` is `missing-rpf\a:first`. The baseline accepts the former;
the candidate throws as observed in WPF. Their timings therefore compare
different behavior, not a speedup or regression. The backslash case is a control;
the adapter's acceptance result alone does not prove filesystem or AddPlace
equivalence. Real chooser and filesystem latency are excluded.

BenchmarkDotNet used the in-process toolchain, five warmups and 15 measured
iterations, with profilers off. Baseline and candidate sources and binaries are
preserved separately under `C:/Temp/rpf-separator-source-baseline-20261209`
and `C:/Temp/rpf-separator-bench-{baseline,candidate}-20261209`. A preliminary
run whose ordinary slash control failed its setup is excluded. The following
post-profile results are mean ± BenchmarkDotNet's 99.9% error, in nanoseconds.

| Runtime | Entry | Input | Baseline | Candidate |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | backslash-colon | 1521.55 ± 23.30 | 1655.80 ± 64.57 |
| .NET 10 | shared | backslash-colon | 19.81 ± 2.36 | 19.57 ± 2.58 |
| .NET 10 | GTK | slash-colon | 1596.76 ± 33.94 | 6902.82 ± 47.70 |
| .NET 10 | shared | slash-colon | 21.61 ± 0.84 | 2113.86 ± 30.76 |
| .NET 11 | GTK | backslash-colon | 1462.81 ± 26.64 | 1407.75 ± 18.22 |
| .NET 11 | shared | backslash-colon | 19.83 ± 0.17 | 20.84 ± 0.71 |
| .NET 11 | GTK | slash-colon | 1370.44 ± 20.06 | 6380.71 ± 36.14 |
| .NET 11 | shared | slash-colon | 19.69 ± 0.33 | 1772.89 ± 25.25 |

The .NET 10 shared backslash intervals overlap, so that comparison is
inconclusive. Other backslash intervals do not overlap, and the .NET 10 GTK
control was repeated to investigate movement in the asynchronous workload.
The repeat measured baseline 1551 ± 52.8 ns and candidate 1488 ± 9.7 ns,
moving in the opposite direction; its error intervals narrowly do not overlap.
The .NET 11 shared repeat measured baseline 18.17 ± 0.28 ns and candidate
18.11 ± 0.31 ns; the intervals overlap, so it is inconclusive. Differences
are not yet attributed to a specific cause. Raw results are in
`C:/Temp/rpf-separator-final-{baseline,candidate}-{net10.0,net11.0}-20261209`.

Separate 12-second .NET 11 EventPipe samples are under
`C:/Temp/rpf-separator-traces-20261209`. The sample-profiler report for the
candidate shared rejection attributed 60.24% of samples to exception dispatch
self time and 60.48% inclusive; the resolver's corresponding shares were
6.12% self and 66.59% inclusive. The baseline shared operation did not throw.
For the candidate GTK probe, exception dispatch accounted for 11.98% self and
12.08% inclusive, while worker waits and the benchmark's yield loop occupied
substantial sample shares. These are sampled shares over the collected process,
including harness and worker scheduling, not precise operation timings.

The separate GcVerbose traces sampled `System.ArgumentException` at the
candidate shared resolver and GTK probe, and `System.SByte[]` in exception
dispatch. The GTK adapter also samples probe instances, place arrays, actions
and executor queue nodes. The shared baseline's few allocation samples were
attributed to runtime and diagnostic setup. Sampled bytes over the traces are
not bytes per operation: the candidate and baseline perform different amounts
of work and the trace does not record operation counts. The changed path must
throw to match the observed contract; the trace does not establish zero
allocations, retained size, or a final performance sign-off.
