# Reactive observable benchmarks

`ObservableBenchmarks` measures the generated observables of `RPF.Reactive` on the portable backend, on the benchmark thread, which owns
the elements:

| Benchmark | Operation |
|---|---|
| `PropertySubscribeDispose` | `border.ObserveWidth()`, subscribe (the current value is delivered) and dispose |
| `PropertyNotify` | one observed change of `Opacity`, with reused boxed values; the observer counts |
| `PropertyChangeUnobserved` | the same change on a border without an observable, for comparison |
| `EventSubscribeDispose` | `border.ObserveUnloaded()`, subscribe and dispose |
| `EventNotify` | `RaiseEvent` of an observed `Loaded` with reused arguments |
| `EventPlainHandler` | the same event observed by a plain handler, for comparison |

`GeneratorBenchmarks` runs `ObservableMembersGenerator` over the WPF assemblies of the process (the RPF `WindowsBase`,
`PresentationCore`, `PresentationFramework`, `System.Xaml`, `ReachFramework`, `System.Printing` and
`System.Windows.Input.Manipulations`): `FirstRun` on a new driver, `RunAfterSourceEdit` on a driver that ran before, after a syntax tree
is added or removed.

`--trace [notifications]` runs a warmed loop that changes an observed property and raises an observed event with reused values and
arguments, and prints the bytes the measured part allocated on its thread, for an EventPipe `gc-verbose` trace.

```bash
dotnet build benchmarks/RPF.Reactive.Benchmarks/RPF.Reactive.Benchmarks.csproj -c Release -f net11.0
dotnet benchmarks/RPF.Reactive.Benchmarks/bin/Release/net11.0/RPF.Reactive.Benchmarks.dll --filter '*' --inProcess
dotnet-trace collect --profile gc-verbose -- dotnet benchmarks/RPF.Reactive.Benchmarks/bin/Release/net11.0/RPF.Reactive.Benchmarks.dll --trace 1000000
```

## Results

Linux x64, 4 cores, Release, BenchmarkDotNet 0.15.8 `--inProcess` default job, .NET 10.0 and 11.0.1. The unchanged source and the
change ran back to back in one session per runtime, on a machine that other builds shared. Mean ± error (99.9% interval half-width).

| Benchmark | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
|---|---|---|---|---|
| `FirstRun` | 17.74 ± 0.19 ms | 22.12 ± 0.54 ms | 23.05 ± 0.46 ms | 21.93 ± 0.44 ms |
| `RunAfterSourceEdit` | 20.05 ± 0.23 ms | 22.47 ± 0.42 µs | 22.62 ± 0.47 ms | 21.46 ± 0.38 µs |
| `PropertySubscribeDispose` | 378.1 ± 3.4 ns | 369.9 ± 7.1 ns | 368.7 ± 2.9 ns | 348.2 ± 5.0 ns |
| `PropertyNotify` | 1,041.9 ± 9.2 ns | 1,129.1 ± 22.3 ns | 978.0 ± 7.3 ns | 1,028.7 ± 20.2 ns |
| `PropertyChangeUnobserved` | 989.4 ± 2.9 ns | 1,044.8 ± 20.5 ns | 941.8 ± 14.3 ns | 964.6 ± 16.0 ns |
| `EventSubscribeDispose` | 314.7 ± 1.4 ns | 325.0 ± 5.7 ns | 308.8 ± 3.2 ns | 296.2 ± 6.0 ns |
| `EventNotify` | 85.5 ± 0.6 ns | 99.8 ± 0.9 ns | 98.9 ± 1.0 ns | 93.6 ± 1.3 ns |
| `EventPlainHandler` | 89.8 ± 1.3 ns | 104.5 ± 2.1 ns | 101.5 ± 1.0 ns | 94.8 ± 1.1 ns |

- An edit of the project's source no longer regenerates anything: `RunAfterSourceEdit` falls from about 20 ms to about 22 µs, about
  900 times faster, on both runtimes.
- `FirstRun` moved in opposite directions on the two runtimes (slower on .NET 10, faster on .NET 11) by more than the error bounds; the
  change adds a references-only compilation, so the first run is not expected to be faster. Inconclusive.
- The comparison handlers (`PropertyChangeUnobserved`, `EventPlainHandler`), whose code did not change, moved by up to 16% between the
  runs of this session, so the shifts of the other rows within that range are inconclusive. The observed event costs no more than the
  plain handler on every run.

A second, quieter session ran the property benchmarks twice more per runtime, alternating the unchanged source and the change:

| Benchmark | Round | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
|---|---|---|---|---|---|
| `PropertySubscribeDispose` | 1 | 365.3 ± 3.2 ns | 325.5 ± 4.4 ns | 351.7 ± 3.5 ns | 315.2 ± 1.7 ns |
| `PropertySubscribeDispose` | 2 | 357.8 ± 1.3 ns | 320.1 ± 1.5 ns | 350.8 ± 2.9 ns | 323.5 ± 6.1 ns |
| `PropertyNotify` | 1 | 1,027.2 ± 16.7 ns | 1,026.4 ± 6.0 ns | 964.2 ± 8.9 ns | 952.2 ± 5.5 ns |
| `PropertyNotify` | 2 | 1,020.8 ± 3.4 ns | 1,005.6 ± 5.6 ns | 991.9 ± 10.0 ns | 966.1 ± 5.9 ns |
| `PropertyChangeUnobserved` | 1 | 972.7 ± 9.9 ns | 974.8 ± 3.9 ns | 910.8 ± 5.1 ns | 904.3 ± 2.4 ns |
| `PropertyChangeUnobserved` | 2 | 972.4 ± 5.5 ns | 965.0 ± 6.9 ns | 946.3 ± 10.0 ns | 926.5 ± 10.2 ns |

- Subscribing to and disposing a property observable is 8 to 11% faster on every round, outside the error bounds; the generated
  members now subscribe through one typed subscription instead of the `Select` operator.
- An observed property change costs 40 to 55 ns more than an unobserved one, before and after; the differences between before and after
  in `PropertyNotify` are within the drift of the unobserved row and inconclusive.

Allocation: an EventPipe `gc-verbose` trace of `--trace 1000000` on .NET 11, before and after, has no sampled allocation in an
`RPF.Reactive` frame. The loop allocates 392 bytes per iteration with or without observers, all in the portable
`DependencyObject.SetValue` (`ValuePublicationPhase`, `EffectiveValueCandidate`, `EffectiveValueEntry`); raising the observed event
allocates nothing. Subscribing and disposing allocate the subscription objects and were not traced.

Verified on Linux. Not verified on Windows or macOS.
