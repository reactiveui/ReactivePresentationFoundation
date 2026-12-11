# Empty and single-character colon prefixes: 9 December 2026

This records an uncommitted candidate. On the tested Windows host, WPF 11's
fake-COM configuration rejected the observed empty and single-character
non-drive prefixes before the next custom place. The baseline here is the
previous uncommitted candidate, which accepted them. GTK and shared resolver
benchmarks use their production entry points with deterministic callbacks, one
place per operation, and no real filesystem or native chooser latency. The
inputs are `:first` (empty), `1:first` (short), `11:first` (multi), and
`folder` (normal). Empty and short change from acceptance to exception, so
their timing numbers do not compare equivalent behavior.

Windows x64, Release .NET 10.0.15 and .NET 11.0.0, BenchmarkDotNet in-process,
five warmups and 15 measured iterations, profiling off. Values are mean ±
BenchmarkDotNet's 99.9% error, in ns. Both baseline and candidate were rerun
after separate profiling. Full raw results are under
`C:/Temp/rpf-colon-syntax-bdn-final-{before,after}-net{10,11}.0-20261209`.

| Runtime | Entry | Input | Before ns | After ns |
| --- | --- | --- | ---: | ---: |
| .NET 10 | GTK | empty | 1548.59 ± 37.12 | 6760.16 ± 36.32 |
| .NET 10 | GTK | short | 1484.38 ± 11.13 | 6704.27 ± 24.57 |
| .NET 10 | GTK | multi | 1466.01 ± 19.71 | 1508.42 ± 21.71 |
| .NET 10 | GTK | normal | 1525.53 ± 31.57 | 1559.14 ± 16.31 |
| .NET 10 | shared | empty | 22.92 ± 0.46 | 1973.35 ± 30.17 |
| .NET 10 | shared | short | 25.58 ± 0.66 | 1991.05 ± 17.93 |
| .NET 10 | shared | multi | 20.99 ± 0.38 | 25.55 ± 0.74 |
| .NET 10 | shared | normal | 49.87 ± 0.75 | 52.38 ± 0.58 |
| .NET 11 | GTK | empty | 1394.17 ± 13.02 | 5915.07 ± 59.18 |
| .NET 11 | GTK | short | 1386.78 ± 15.43 | 5987.44 ± 48.53 |
| .NET 11 | GTK | multi | 1386.01 ± 16.57 | 1378.70 ± 11.14 |
| .NET 11 | GTK | normal | 1449.73 ± 28.24 | 1428.46 ± 8.80 |
| .NET 11 | shared | empty | 22.79 ± 0.85 | 1721.88 ± 21.43 |
| .NET 11 | shared | short | 25.79 ± 1.10 | 1821.67 ± 72.68 |
| .NET 11 | shared | multi | 19.78 ± 0.47 | 22.24 ± 0.94 |
| .NET 11 | shared | normal | 45.18 ± 0.64 | 49.96 ± 1.14 |

The shared multi and normal controls showed non-overlapping intervals in the
first run. A repeat with the same settings produced .NET 10 before/after
18.48 ± 0.36 / 18.70 ± 0.49 ns for multi and 46.98 ± 1.04 / 46.36 ± 0.90 ns
for normal; .NET 11 produced 19.13 ± 0.52 / 19.05 ± 0.63 ns and
45.67 ± 1.09 / 44.29 ± 1.44 ns respectively. These repeat intervals overlap,
so the control differences are inconclusive across runs. Raw repeats are under
`C:/Temp/rpf-colon-syntax-bdn-controls-*`.

Separate 12-second .NET 11 EventPipe GcVerbose traces for `1:first` are under
`C:/Temp/rpf-colon-syntax-traces-20261209`. The baseline shared workload sampled
no RPF allocation; this is not proof of zero allocations. The candidate shared
trace attributed approximately 134 MB of sampled `ArgumentException` and
367 MB of sampled exception-dispatch `SByte[]` to
`FolderDialogPlaces.ResolveRelativeLiteralPlace`. Candidate GTK attributed
about 93 MB of sampled `ArgumentException` and 96 MB of exception-dispatch
`SByte[]` to `GtkFolderCustomPlacesProbe.ResolveUsablePath`; probe, ticket,
list and worker allocations also appeared. Sampled bytes cover different
operation counts and are not per-operation measurements. GTK probe setup is
inside the workload. Throwing matches the tested WPF error; avoiding it would
change that contract. No rendering or frame workload was measured.

Separate dotTrace Sampling snapshots were collected for both entry points and
versions using safer sampling. The installed command-line tool cannot inspect
their self and inclusive times; no CPU bottleneck or keep-or-revert decision is
claimed. Longer non-ASCII prefixes and the host-dependent A-drive Shell error
remain unresolved, as do native macOS and real Windows Shell display behavior.
