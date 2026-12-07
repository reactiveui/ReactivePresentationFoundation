# Border rendering benchmark

This BenchmarkDotNet workload measures an arranged uniform `Border` on redraw. Each operation changes between two frozen, equivalent background brushes to invalidate the retained drawing, creates a `DrawingRecorder`, and records the border. Square and rounded corners and widths of 100 and 400 DIPs are covered. It includes dependency-property invalidation and recording overhead; it does not measure an entire frame or steady-state replay.

Run each target in Release without a profiler, for example:

```powershell
dotnet run --project benchmarks/RPF.Border.Benchmarks -c Release -f net11.0 -- --filter '*BorderRenderingBenchmarks*' --inProcess --warmupCount 6 --iterationCount 20 --iterationTime 250 --artifacts C:/Temp/rpf-border-bdn
```

For separate EventPipe captures, execute the built DLL with `--trace`; this runs two million redraw operations. Capture sampled thread time and `gc-verbose` independently of timing. Keep traces outside the repository and distinguish startup and recorder allocations from the border itself.

## Windows measurement, 2026-12-07

In-process BenchmarkDotNet comparisons used the same host and settings, six warmups and 20 measured 250 ms iterations. Values below are mean microseconds per operation ± BenchmarkDotNet error (99.9% confidence interval half-width). The baseline is the unchanged border before this change; changed uses the inset drawing and frozen-pen cache with cache-lifetime invalidation. These runs preceded the separate snapping-inheritance metadata change. They use a frozen solid brush and do not measure gradient geometry, mutable brushes, compositor cost or other platforms.

| Runtime | Width | Rounded | Baseline (µs) | Changed (µs) |
| --- | ---: | --- | ---: | ---: |
| .NET 10 | 100 | no | 3.027 ± 0.0455 | 1.663 ± 0.0825 |
| .NET 10 | 100 | yes | 2.960 ± 0.0229 | 1.753 ± 0.0406 |
| .NET 10 | 400 | no | 3.066 ± 0.0367 | 1.637 ± 0.0629 |
| .NET 10 | 400 | yes | 3.068 ± 0.0556 | 1.857 ± 0.0767 |
| .NET 11 | 100 | no | 2.862 ± 0.0274 | 1.765 ± 0.0440 |
| .NET 11 | 100 | yes | 2.796 ± 0.0256 | 1.757 ± 0.0560 |
| .NET 11 | 400 | no | 2.770 ± 0.0382 | 1.578 ± 0.0582 |
| .NET 11 | 400 | yes | 2.726 ± 0.0107 | 1.796 ± 0.0722 |

Separate GC allocation-tick traces sampled approximately 580 MB (.NET 10) and 593 MB (.NET 11) of `Pen` allocation weight in the baseline over two million operations. The changed code reuses the frozen pen in the tested case. Rectangle commands, recorder objects and dependency-property work still allocate during invalidation; sampled weights include harness and startup, and are neither exact totals nor proof of zero allocation. Windows sampled-thread-time traces are wall-time stack samples, not direct CPU measurements. For example, `UIElement.CopyRecordedCommands` represented 52.89% exclusive and 60.82% inclusive of changed .NET 11 samples; attribution is sensitive to inlining, sampling and the synthetic workload. Raw reports and traces were kept under `C:/Temp/rpf-border-*`.

## Pixel-snapping inheritance

`SnappingInheritanceBenchmarks` toggles a parent panel's snapping value and reads its last child. The baseline does not propagate the value, so it does less work and is a performance reference rather than a behaviorally equivalent implementation. Each tree is built outside measurement. The same Windows in-process settings above were used on 7 December 2026. Mean microseconds per toggle ± error:

| Runtime | Children | Baseline (µs) | Inherited (µs) |
| --- | ---: | ---: | ---: |
| .NET 10 | 1 | 0.8390 ± 0.01661 | 3.188 ± 0.0577 |
| .NET 10 | 16 | 0.8579 ± 0.02016 | 27.698 ± 0.3131 |
| .NET 10 | 128 | 0.9005 ± 0.04661 | 210.757 ± 6.8470 |
| .NET 11 | 1 | 0.7622 ± 0.02439 | 2.645 ± 0.0728 |
| .NET 11 | 16 | 0.7643 ± 0.03566 | 24.585 ± 0.6488 |
| .NET 11 | 128 | 0.7853 ± 0.02059 | 185.951 ± 6.4179 |

Separate allocation-tick traces covered 100,000 toggles with 16 children. In the inherited .NET 11 run, sampled weights included approximately 297 MB attributed to `ValuePublicationPhase` at `FrameworkElement.RefreshContextChildren`, 138 MB to `InheritedPropagationCertificate` and 127 MB to `InheritedChildRefresh`; these are statistical weights and include the tracing workload. The unchanged baseline did not propagate to children. These allocations and scaling are a remaining optimization target, not evidence of allocation-free propagation. In sampled-thread-time traces, `RuntimeType.IsPrimitiveImpl` accounted for 63.03% exclusive and `Buffer.BulkMoveWithWriteBarrier` for 24.77% exclusive in the inherited .NET 11 run; inlining and samples limit attribution. These figures are not full-frame rendering or CPU-time measurements.
