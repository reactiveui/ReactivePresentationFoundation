# Rooted drive custom-place candidate: 9 December 2026

This records an uncommitted candidate for the Unix custom-place paths. On the
tested WPF 11 Windows host, the rooted drive spellings `C:/Windows` and
`C:\a:first` throw before later places. The pre-change Fedora implementation
passed them through; the candidate rejects them. The benchmark uses those two
inputs and `C:\nonexistent-rpf\child` as a control. Its GTK adapter checks
acceptance through the worker with an injected existence callback; it does not
establish native Shell item or filesystem equivalence. Production resolver and
probe calls are inside the measured operation; real native chooser and
filesystem latency are outside it.

The baseline and candidate are measured sequentially on Fedora 45 under WSL,
Release .NET 10 and .NET 11, BenchmarkDotNet in-process, five warmups and 15
iterations with profilers off. The candidate rejects inputs the baseline
accepted, so those timings compare different operations and cannot establish a
speedup or regression. Preserved sources and binaries are under
`C:/Temp/rpf-rooted-source-baseline-20261209` and
`C:/Temp/rpf-rooted-bench-{baseline,candidate}-20261209`. The first launcher
failed before matching any workload due to WSL quoting; it is excluded.

The profiler-free post-profile results below are mean ± BenchmarkDotNet's
99.9% error in nanoseconds. Each run executed all six selected workloads.

| Runtime | Entry | Input | Baseline | Candidate |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | rooted-colon | 1704.11 ± 45.35 | 12500.45 ± 281.12 |
| .NET 10 | shared | rooted-colon | 23.20 ± 0.63 | 2098.56 ± 14.37 |
| .NET 10 | GTK | rooted-control | 1706.30 ± 34.28 | 1909.59 ± 31.86 |
| .NET 10 | shared | rooted-control | 24.02 ± 0.35 | 27.26 ± 0.41 |
| .NET 10 | GTK | rooted-slash | 1724.40 ± 55.43 | 12598.17 ± 210.64 |
| .NET 10 | shared | rooted-slash | 23.11 ± 0.17 | 2105.41 ± 30.51 |
| .NET 11 | GTK | rooted-colon | 1533.42 ± 27.98 | 9281.64 ± 215.06 |
| .NET 11 | shared | rooted-colon | 21.66 ± 0.22 | 1450.25 ± 29.27 |
| .NET 11 | GTK | rooted-control | 1431.80 ± 20.09 | 1472.19 ± 32.74 |
| .NET 11 | shared | rooted-control | 22.83 ± 0.26 | 23.46 ± 0.16 |
| .NET 11 | GTK | rooted-slash | 1407.27 ± 36.04 | 9918.97 ± 356.81 |
| .NET 11 | shared | rooted-slash | 20.78 ± 0.28 | 1490.95 ± 12.98 |

For the control, the .NET 11 GTK intervals overlap, so that comparison is
inconclusive. The other control intervals do not overlap. The accepted path now scans
the remaining characters for invalid delimiters, unlike the baseline. Raw
results are under `C:/Temp/rpf-rooted-final-{baseline,candidate}-{net10.0,net11.0}-20261209`.

In the .NET 10 control repeat, GTK measured 1839.63 ± 32.73 ns baseline and
1811.22 ± 25.44 ns candidate; shared measured 24.89 ± 0.42 ns and
25.27 ± 0.31 ns. Both pairs overlap and are inconclusive. The .NET 11 GTK repeat
also overlaps: 1497.40 ± 45.73 ns baseline and 1500.55 ± 28.42 ns candidate.
The .NET 11 shared repeat measured 21.57 ± 0.19 ns baseline and 23.08 ± 0.22 ns
candidate; its intervals do not overlap. The accepted-path scan is new, but the
samples did not isolate a cause, and this repeat leaves a measured performance
cost to investigate. Raw repeats are under
`C:/Temp/rpf-rooted-control-final-{baseline,candidate}-{net10.0,net11.0}-20261209`.

An isolated scalar-loop alternative was compared with the current span search
using the shared resolver on Fedora, with the same rooted-drive behavior on both
sides. The benchmark setup verified the actual shared and GTK paths for accepted
controls, and both source-linked variants passed 153 Fedora resolver cases on
.NET 10. The profiler-free measurements used five warmups and 15 iterations;
values are mean ± 99.9% error in ns. `short` has one suffix character,
`control` uses `C:\nonexistent-rpf\child`, and `long` has 128 suffix
characters. `late-colon` adds a final colon after the long suffix and both
variants reject it.

| Runtime | Input | Span search | Scalar loop |
| --- | --- | ---: | ---: |
| .NET 10 | short | 22.95 ± 0.14 | 22.66 ± 0.11 |
| .NET 10 | control | 24.45 ± 0.25 | 29.14 ± 0.48 |
| .NET 10 | long | 28.63 ± 0.22 | 76.51 ± 0.99 |
| .NET 10 | late-colon | 2007.95 ± 13.38 | 2111.02 ± 32.15 |
| .NET 11 | short | 24.24 ± 0.69 | 21.81 ± 0.73 |
| .NET 11 | control | 22.58 ± 0.15 | 27.94 ± 0.23 |
| .NET 11 | long | 27.03 ± 0.80 | 75.14 ± 0.65 |
| .NET 11 | late-colon | 1617.68 ± 75.89 | 1636.66 ± 28.15 |

The .NET 11 late-colon intervals overlap and are inconclusive. The scalar
loop was not adopted: its typical and long accepted controls were slower in
these runs. Its short input was faster, but no short-path hybrid or repeat has
been evaluated. This experiment does not resolve the earlier comparison with
the pre-validation baseline. Source snapshots and full logs are under
`C:/Temp/rpf-rooted-scan-experiment-20261209` and
`C:/Temp/rpf-rooted-scan-measure-{current,scalar}-{net10.0,net11.0}-20261209`.
The controls compare scanner behavior only; they do not establish WPF parity
for overlong components.

In the separate control CPU captures, the shared benchmark loop accounted for
99.56% self and 99.60% inclusive sample share in both versions. The reports
did not isolate the delimiter scan, so they cannot establish it as the measured
bottleneck. GTK control samples were dominated by worker scheduling and waits.
The shared control's few allocation samples in both versions were attributed to
runtime or diagnostic setup; the GTK control sampled probe, place-array, action
and executor queue allocations from the adapter. Sampling is not proof of zero
allocations or a per-operation allocation measurement.

Separate 12-second EventPipe samples on Fedora .NET 11 are retained under
`C:/Temp/rpf-rooted-traces-20261209`. For the shared rejected case, the sample
report attributes 57.14% self and 57.27% inclusive sample share to exception
dispatch, and 8.93% self and 66.20% inclusive to the resolver. The candidate
GTK trace attributes 7.52% self and 7.56% inclusive to exception dispatch;
worker waits and harness scheduling take substantial shares. These percentages
describe the collected process, including the harness, and are not precise
per-operation timings.

GcVerbose samples attribute `System.ArgumentException` to the shared resolver
and GTK probe and `System.SByte[]` to exception dispatch; the GTK adapter also
allocates probe instances and place arrays. The baseline shared trace recorded
only runtime or diagnostic setup among its few samples. Sampled byte totals are
not bytes per operation because the workloads execute different numbers of
operations. The exception is required by the observed WPF contract; these
traces do not establish retained sizes or zero allocations.
