# Dependency property change benchmarks

`PropertyChangeBenchmarks` measures one dependency property write per operation, with values boxed once in setup:

- `SetChangingValue`: alternates the `Opacity` of a `Border`.
- `SetChangingValueWithCallback`: alternates a property whose metadata has a `PropertyChangedCallback`.
- `SetBindingSource`: alternates the `Opacity` of a `Border` that is the source of a binding on another border.
- `SetInheritedValue`: alternates `TextElement.FontSize` on a `StackPanel` with 10 or 100 `TextBlock` children.
- `SetAndClearValue`: sets the `Opacity` of a `Border` and clears it.
- `SetCurrentChangingValue`: alternates the `Opacity` of a `Border` through `SetCurrentValue`.
- `SetCoercedValue`: alternates a `Slider` value between a value in range and one that is coerced to `Maximum`.
- `SetUnchangedValue`: writes the value the `Border` already has.

Run in Release without a profiler, for example:

```bash
dotnet build benchmarks/RPF.PropertySystem.Benchmarks -c Release
dotnet benchmarks/RPF.PropertySystem.Benchmarks/bin/Release/net11.0/RPF.PropertySystem.Benchmarks.dll --filter '*' --inProcess
```

For EventPipe captures, run the built DLL with `--trace <workload> <operations>`. The workloads are `set`, `callback`, `binding`, `inherited`, `clear`, `current`, `coerced` and `unchanged`.

## Measurements

Linux (Ubuntu 24.04, Intel Xeon 2.10 GHz, 4 cores shared with other build and test jobs), Release, BenchmarkDotNet 0.15.8
in-process, 5 warm-up and 15 measured iterations, .NET 10.0.16 and .NET 11.0.1. The baseline is the source before the change
records of a property change were reused. Each runtime was measured twice in the same session, baseline first and then
change first. Values are mean ± error in nanoseconds.

| Benchmark | Runtime | Baseline, pass 1 | Change, pass 1 | Change, pass 2 | Baseline, pass 2 |
| --- | --- | --- | --- | --- | --- |
| `SetChangingValue` | net10.0 | 1162.7 ± 24.9 | 1201 ± 19.8 | 984.7 ± 35.3 | 958.9 ± 30.7 |
| `SetChangingValue` | net11.0 | 1104.5 ± 15.2 | 1139.9 ± 8.3 | 925.7 ± 49.5 | 922.6 ± 22.9 |
| `SetChangingValueWithCallback` | net10.0 | 1134.3 ± 18.5 | 1160 ± 14.6 | 1138.6 ± 48.5 | 1115.2 ± 21.9 |
| `SetChangingValueWithCallback` | net11.0 | 1086.5 ± 13.4 | 1117.2 ± 8.2 | 1104.8 ± 60.4 | 1082.6 ± 43.7 |
| `SetBindingSource` | net10.0 | 2895.6 ± 43.2 | 2928 ± 23.7 | 2449.1 ± 42.3 | 2462.1 ± 61.4 |
| `SetBindingSource` | net11.0 | 2800.5 ± 52.1 | 2874.6 ± 91.8 | 2446.6 ± 71.6 | 2383.3 ± 88.3 |
| `SetAndClearValue` | net10.0 | 3277.2 ± 52.4 | 3492 ± 115.4 | 2789.1 ± 55.7 | 2952.9 ± 88.9 |
| `SetAndClearValue` | net11.0 | 3105.7 ± 63.6 | 3220.5 ± 49.2 | 2853.6 ± 82.7 | 2821.1 ± 69.4 |
| `SetCurrentChangingValue` | net10.0 | 1364.9 ± 14.5 | 1497 ± 17.4 | 1171.1 ± 25.8 | 1160.2 ± 11.5 |
| `SetCurrentChangingValue` | net11.0 | 1324.5 ± 19.6 | 1396.8 ± 27.9 | 1144.0 ± 23.3 | 1287.4 ± 69.2 |
| `SetCoercedValue` | net10.0 | 1639.9 ± 16.5 | 1763 ± 31.1 | 1639.4 ± 48.0 | 1643.5 ± 28.5 |
| `SetCoercedValue` | net11.0 | 1567.2 ± 28.8 | 1713.6 ± 36.3 | 1639.0 ± 62.4 | 1729.0 ± 66.0 |
| `SetUnchangedValue` | net10.0 | 983.7 ± 14.5 | 1029 ± 18.8 | 772.2 ± 11.1 | 804.4 ± 10.2 |
| `SetUnchangedValue` | net11.0 | 950.8 ± 16.3 | 960.7 ± 10.7 | 775.4 ± 12.3 | 846.3 ± 30.8 |
| `SetInheritedValue`, 10 children | net10.0 | 24660 ± 377 | 24690 ± 436 | | |
| `SetInheritedValue`, 10 children | net11.0 | 24340 ± 380 | 23830 ± 229 | | |
| `SetInheritedValue`, 100 children | net10.0 | 225100 ± 4432 | 225950 ± 2559 | | |
| `SetInheritedValue`, 100 children | net11.0 | 222420 ± 3512 | 224880 ± 3285 | | |

The timing is inconclusive. Most intervals overlap. Where they do not, the direction changes between the passes: the
first pass has the change slower by 3% to 10% and the second pass has it faster by 4% to 11%, and the drift between the
passes (up to 20% for the same binary) is larger than any difference. A sampled CPU profile of 3,000,000 `SetChangingValue`
operations on .NET 11 took 3,074 samples with the change against 3,588 for the baseline, which supports no regression.

EventPipe `GcVerbose` traces of the `--trace` workloads on .NET 11, after subtracting the 4.7 MB the setup allocates,
give these steady-state allocations per operation:

| Workload | Baseline | Change | What remains |
| --- | --- | --- | --- |
| `set`, `callback`, `unchanged` | 392 B | 0 B | |
| `clear` (a set and a clear) | 648 B | 0 B | |
| `binding` | 640 B | 24 B | the boxed `double` the binding reads through the CLR `Opacity` getter |
| `current` | 432 B | 80 B | one `CurrentValueRequest` |
| `coerced` (`Slider`) | 552 B | 184 B | one `RoutedPropertyChangedEventArgs<double>`, one `CurrentValueRequest` and the boxed coerced `double` |
| `inherited`, 10 children | 6425 B | 4115 B | inheritance propagation records per child |

The baseline allocations were a `ValuePublicationPhase`, an `EffectiveValueCandidate` and an `EffectiveValueEntry` per
change, a `List<(DependencyProperty, DynamicResourceExtension)>` per clear and a `List<object>` of validation errors per
binding transfer. WPF also allocates the event arguments of `RangeBase.ValueChanged` and the box of a coerced value, and
one `ModifiedValue` per current or coerced value.

Verified on Linux. Not verified on Windows or macOS.
