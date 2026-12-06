# GTK custom-place probe benchmark

This workload invokes the source-linked `GtkFolderCustomPlacesProbe` through
the validation adapter. It measures an empty collection and collections of one
or eight entries with an open or already-closed chooser. Open nonempty cases
wait for the worker result, so scheduling and existing worker allocations are
included. The fixture does not measure a native GTK chooser or filesystem I/O.

On Windows 11, BenchmarkDotNet 0.15.8 measured the unchanged and changed
probe in Release on .NET 10.0.15 and 11.0.0. Its standard toolchain does not
recognize .NET 11; the .NET 11 runs used `--inProcess`, while .NET 10 used the
default toolchain. Compare only within each runtime and toolchain. Both timing
comparisons were repeated with profiling off after separate EventPipe runs.

```powershell
dotnet run --project benchmarks/RPF.FolderPlaces.Benchmarks -c Release -f net10.0 -p:PublishAot=false -p:IsAotCompatible=false -- --filter '*'
dotnet run --project benchmarks/RPF.FolderPlaces.Benchmarks -c Release -f net11.0 -p:PublishAot=false -p:IsAotCompatible=false -- --filter '*' --inProcess
```

For allocation or sample-profile traces, run the benchmark assembly with
`--trace open` or `--trace closed` under `dotnet-trace`; tracing is separate
from timing. The source-linked fixture is a test executable, so the benchmark
disables the testing-platform entry point for its own process.

## Measurements on 6 December 2026

The profiler-off repeat used a Core Ultra 9 185H, Windows 11 build 26300.9974,
workstation GC and the default BenchmarkDotNet job. Values are mean ± the
BenchmarkDotNet 99.9% confidence interval, in nanoseconds per probe:

| Runtime | Places | Open | Baseline | Changed |
|---|---:|:---:|---:|---:|
| .NET 10 | 0 | no | 35.95 ± 0.72 | 36.77 ± 0.74 |
| .NET 10 | 0 | yes | 51.46 ± 0.64 | 53.06 ± 0.56 |
| .NET 10 | 1 | no | 36.65 ± 0.35 | 36.89 ± 0.70 |
| .NET 10 | 1 | yes | 1,846.59 ± 36.55 | 1,943.09 ± 21.16 |
| .NET 10 | 8 | no | 36.71 ± 0.51 | 37.21 ± 0.76 |
| .NET 10 | 8 | yes | 4,258.89 ± 71.18 | 4,955.36 ± 63.47 |
| .NET 11 | 0 | no | 37.48 ± 0.38 | 37.55 ± 0.77 |
| .NET 11 | 0 | yes | 57.09 ± 1.15 | 59.39 ± 0.46 |
| .NET 11 | 1 | no | 38.10 ± 0.55 | 38.17 ± 0.78 |
| .NET 11 | 1 | yes | 1,659.91 ± 24.06 | 1,827.10 ± 29.84 |
| .NET 11 | 8 | no | 38.69 ± 0.37 | 38.17 ± 0.37 |
| .NET 11 | 8 | yes | 4,095.21 ± 71.75 | 4,136.14 ± 82.66 |

Overlapping intervals are inconclusive. The repeat's populated open cases were
slower in several cases, but an earlier same-session comparison showed the
opposite direction for the one-place .NET 11 and eight-place .NET 10 and 11
cases. The work uses a separate worker and varies with scheduling; these runs
do not establish the cause or a stable performance change. The timings do not
demonstrate end-to-end chooser performance.

Separate 12-second .NET 10 EventPipe allocation samples for an open one-place
probe found existing `Place[]`, probe, `string[]`, lock, worker ticket, action
and list allocations. The baseline and changed traces sampled respectively
6,327 and 6,872 `Place[]` ticks (weighted 674 MB and 733 MB) and 5,240 and
5,720 probe ticks (weighted 559 MB and 610 MB), with nearest available RPF
frames in the adapter/constructor; `string[]` ticks attributed to `Read()` were
4,129 and 4,262 (440 MB and 454 MB). The sampling intervals ran different
numbers of operations, and inlining limited call-site attribution, so these are
not per-operation rates or an allocation comparison. Closed-probe traces also
sampled probe, lock and `List<Place>` allocations. No zero-allocation claim is
made.

Separate sampled-thread traces for the open workload reported GC polling at
37.67% self/inclusive baseline and 38.29% changed, semaphore waiting at
31.00% self / 32.61% inclusive baseline and 30.74% / 32.33% changed, and the
adapter at 13.41% self / 30.08% inclusive baseline and 13.55% / 30.23% changed.
The busy-wait test harness and concurrent worker influence these percentages;
they do not identify a production UI bottleneck. Raw reports and traces are
outside the repository under `C:/Temp/rpf-place-*`.
