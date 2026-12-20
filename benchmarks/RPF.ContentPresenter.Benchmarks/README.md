# ContentPresenter benchmark

This BenchmarkDotNet workload measures a `ContentControl` whose control template is a `Border` around a `ContentPresenter`. It covers string, element and data content; the data content uses an implicit `DataTemplate`. It has three cases:

- `Relayout` alternates the layout width and measures and arranges the control again.
- `SwapContent` replaces the content with another value of the same kind and lays the control out.
- `ApplyTemplate` creates a control, applies its template and presents the content for the first time.

Run each target in Release without a profiler, for example:

```bash
dotnet build benchmarks/RPF.ContentPresenter.Benchmarks -c Release
dotnet benchmarks/RPF.ContentPresenter.Benchmarks/bin/Release/net11.0/RPF.ContentPresenter.Benchmarks.dll --filter '*ContentPresenterBenchmarks*' --inProcess --warmupCount 6 --iterationCount 20 --iterationTime 250 --artifacts /tmp/rpf-presenter-bdn
```

For EventPipe captures, run the built DLL with `--trace <Text|Element|Data>`. This runs 200,000 relayouts and content swaps. Add `swap` as a third argument to run only the swaps. Capture sampled thread time and `gc-verbose` separately from timing, and keep traces outside the repository.

## Linux measurement, 2026-12-20

In-process comparisons used the same host and settings: six warmups and 20 measured 250 ms iterations. Values are mean microseconds per operation ± BenchmarkDotNet error (half of the 99.9% confidence interval). The baseline is the source before ContentPresenter derived from `FrameworkElement`. The host ran other build and test processes at the same time. Results whose intervals overlap are marked inconclusive.

| Runtime | Case | Content | Baseline (µs) | Changed (µs) | Result |
| --- | --- | --- | ---: | ---: | --- |
| .NET 10 | Relayout | Text | 54.65 ± 1.47 | 46.51 ± 0.74 | faster |
| .NET 10 | Relayout | Element | 22.33 ± 0.47 | 17.18 ± 0.35 | faster |
| .NET 10 | Relayout | Data | 54.25 ± 0.62 | 46.57 ± 1.10 | faster |
| .NET 10 | SwapContent | Text | 16.77 ± 0.28 | 23.91 ± 0.57 | slower |
| .NET 10 | SwapContent | Element | 46.81 ± 1.40 | 33.51 ± 1.31 | faster |
| .NET 10 | SwapContent | Data | 31.93 ± 0.78 | 25.23 ± 0.72 | faster |
| .NET 10 | ApplyTemplate | Text | 199.06 ± 14.61 | 170.83 ± 14.23 | inconclusive |
| .NET 10 | ApplyTemplate | Element | 135.76 ± 10.83 | 124.35 ± 11.25 | inconclusive |
| .NET 10 | ApplyTemplate | Data | 260.73 ± 23.19 | 218.44 ± 18.78 | faster (intervals barely separate) |
| .NET 11 | Relayout | Text | 54.66 ± 1.12 | 45.67 ± 0.94 | faster |
| .NET 11 | Relayout | Element | 22.83 ± 0.95 | 17.39 ± 0.25 | faster |
| .NET 11 | Relayout | Data | 55.03 ± 2.12 | 46.02 ± 0.72 | faster |
| .NET 11 | SwapContent | Text | 17.29 ± 0.71 | 23.95 ± 1.52 | slower |
| .NET 11 | SwapContent | Element | 45.97 ± 1.89 | 34.38 ± 2.08 | faster |
| .NET 11 | SwapContent | Data | 31.01 ± 1.40 | 25.34 ± 0.96 | faster |
| .NET 11 | ApplyTemplate | Text | 191.16 ± 18.54 | 175.53 ± 10.63 | inconclusive |
| .NET 11 | ApplyTemplate | Element | 134.30 ± 10.91 | 126.07 ± 12.85 | inconclusive |
| .NET 11 | ApplyTemplate | Data | 250.02 ± 21.30 | 216.32 ± 18.64 | inconclusive |

Swapping one string for another is slower. As in WPF, the presenter now keeps its `DataContext` equal to its content, so each string swap sets the presenter's data context, which updates the inherited context of the `TextBlock` below it. In the sampled-thread-time traces of the swap-only workload (.NET 11), `FrameworkElement.set_DataContext` and the inherited refresh under it account for about 7% of the changed samples and do not appear in the baseline. Both traces put most leaf samples in frames that could not be attributed to RPF code (`RuntimeType.IsPrimitiveImpl`, `Buffer.BulkMoveWithWriteBarrier`), so these shares are approximate and were not confirmed with a second profiler.

Separate `gc-verbose` traces of the same swap-only workload (.NET 11, 200,000 string swaps) sampled about 668 MB of allocation weight in the baseline and 826 MB in the changed code, roughly 3.3 KB and 4.1 KB per swap. In both, most of the weight is property-system bookkeeping: `ValuePublicationPhase` (about 383 MB in each), `EffectiveValueCandidate` and `EffectiveValueEntry`. The changed code adds types that the inherited data-context refresh allocates: `List<(DependencyProperty, DynamicResourceExtension)>` (38 MB), `HashSet<DependencyObject>` (25 MB), array enumerators and `object[]` (20 MB each), `InheritedChildRefresh` and `LocalValueEntry[]` (16 MB each), and `InheritanceContextWalk` (10 MB). Sampled weights include harness and startup work. They are not exact totals and do not prove any path allocation-free. Removing them needs an allocation-free inherited-value refresh in the property system, which this change does not attempt.

Verified on Linux. Not verified on Windows or macOS.
