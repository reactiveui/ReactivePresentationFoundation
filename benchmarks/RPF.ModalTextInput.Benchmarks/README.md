# Modal text-input benchmark

This fixture creates an owner window and a focused popup over a fake native backend. Each measured operation resets the dispatcher input method to `Off`, enqueues one native `ModeChanged` notification, and calls the real owner `PlatformWpfWindow.Pump`. Setup verifies that the popup is the keyboard recipient and that an unsuppressed notification reaches the input method. The `Suppressed` parameter enters a dialog input suppression lease on the popup.

The state reset is part of the measured operation. A mode notification reports the dispatcher input method's state; it is not a text-editing operation, so it must remain observable while text input is suppressed. A comparison with an implementation that discarded it includes the different state-reset and notification work, and does not isolate just the cost of the suppression check.

Build each runtime in Release with `-p:RPFWithoutAppleTargets=true -m:1`. The serialized build avoids concurrent writes in the project graph when the benchmark-only friend-access property is present. For example:

```powershell
dotnet build benchmarks/RPF.ModalTextInput.Benchmarks/RPF.ModalTextInput.Benchmarks.csproj -c Release -f net10.0 -p:RPFWithoutAppleTargets=true -m:1
dotnet run --project benchmarks/RPF.ModalTextInput.Benchmarks/RPF.ModalTextInput.Benchmarks.csproj -c Release -f net10.0 --no-build -- --filter '*PumpModeChange*' --inProcess --warmupCount 6 --iterationCount 20 --iterationTime 250 --artifacts <scratch-directory>
```

Repeat with `net11.0`, using an idle machine and the same settings for baseline and change. The in-process toolchain shares the benchmark process and does not provide process isolation. Its confidence intervals describe the captured samples, not other machines or native window backends.

For separate EventPipe captures, execute the built DLL with `--trace unsuppressed` or `--trace suppressed`. Each runs five million operations of the same fixture. Capture CPU sampling and `gc-verbose` separately from timing, and keep traces outside the repository. Startup and teardown are included in each trace; distinguish their allocations from the repeated operation.

The following historical measurements compared the original route with commit `cd9c3254e`, which incorrectly treated mode notifications as suppressed text. They are retained for the earlier experiment, not as evidence that discarding a mode change is correct. On Windows x64 on 6 December 2026, the routes were measured with six warmups and 20 measured iterations of 250 ms, using the in-process toolchain and .NET 10.0.15 and 11.0.0. Values below are mean nanoseconds per operation with 99.9% confidence intervals:

| Runtime and popup | Before | Revised |
|---|---:|---:|
| .NET 10, unsuppressed | 872.4 ± 39.22 | 894.8 ± 36.11 |
| .NET 10, suppressed | 862.0 ± 11.97 | 267.8 ± 12.12 |
| .NET 11, unsuppressed | 782.9 ± 23.07 | 828.1 ± 36.85 |
| .NET 11, suppressed | 798.1 ± 16.29 | 285.3 ± 9.96 |

The unsuppressed intervals overlap, so neither comparison establishes a timing change. An earlier .NET 11 result showed a non-overlapping difference for an intermediate implementation; sampled CPU data did not isolate a cause, and that result is not a measurement of the final route. Suppressed results include the intentionally different state-change and reset behavior described above, so they do not isolate dispatch overhead.

Separate `GcVerbose` traces sampled approximately 240 MB of `InputMethodStateChangedEventArgs` across five million unsuppressed operations on both runtimes before and after the change, split between dispatch and the benchmark's state reset. The revised suppressed traces sampled no steady-state instances of that event-argument type; startup allocations remained, and sampling cannot establish zero allocations. For suppressed operations, sampled CPU self/inclusive proportions in `DrainTextInput` were 23.77%/28.16% before and 5.77%/19.07% after on .NET 10, and 24.38%/30.92% before and 5.96%/21.96% after on .NET 11. Corresponding `Pump` proportions were 1.50%/38.79% and 5.79%/58.74% on .NET 10, and 1.05%/40.33% and 5.32%/63.72% on .NET 11. Samples include setup and are proportions, not exact per-operation costs. The retained event-argument allocation supports input-method change notifications; removing it would change that event contract.

After identifying the mode-notification distinction, a separate Windows x64 comparison used an isolated `cd9c3254e` archive as the baseline, with an analyzer-required comment placement corrected without changing behavior. The revised build used the same snapshot with only the text-input routing correction. Both Release builds had analyzers enabled; the archive produced a MinVer warning because it has no Git metadata. Each case used six warmups and 20 iterations of 250 ms with the in-process toolchain. Mean nanoseconds per operation and 99.9% confidence intervals were:

| Runtime and popup | Baseline | Mode-state correction |
|---|---:|---:|
| .NET 10, unsuppressed | 846.6 ± 24.79 | 775.0 ± 28.09 |
| .NET 10, suppressed | 263.4 ± 3.41 | 748.3 ± 8.76 |
| .NET 11, unsuppressed | 788.9 ± 10.86 | 734.8 ± 21.80 |
| .NET 11, suppressed | 269.7 ± 6.15 | 705.3 ± 5.74 |

The unsuppressed intervals do not overlap in this run; the corrected route handles the dispatcher-wide mode notification without resolving a popup recipient. The suppressed comparisons measure different behavior: the baseline discards the notification, while the correction updates state and raises the applicable event. Separate five-million-operation `GcVerbose` traces sampled approximately 240 MB of `InputMethodStateChangedEventArgs` for unsuppressed baseline and both corrected cases on each runtime, with approximately 118 MB attributed to the dispatch path and the remainder predominantly to the benchmark's reset. The suppressed baseline sampled no such steady-state event arguments because it discarded the notification. These are statistical samples, and startup allocations include font and byte-array initialization.

CPU sampling for the corrected suppressed workload attributed self/inclusive proportions of 10.84%/61.73% to `GetValue` and 7.08%/53.58% to `ReportImeMode` on .NET 10; the corresponding .NET 11 proportions were 10.18%/67.09% and 3.29%/55.88%. The baseline unsuppressed proportions were 24.18%/60.58% and 4.01%/52.14% on .NET 10, and 20.10%/59.66% and 3.64%/45.85% on .NET 11. Inclusive samples overlap and include setup; they are not absolute execution times. The event-argument allocations are part of publishing input-method state changes. The fake backend does not measure native IME delivery.

## Reentrant focus loss

`ImeFocusBenchmarks` pumps native-style preedit notifications to either editor, with focus retained or moved during the start or update callback. Each measured invocation uses 16 independently prepared hosts; iteration setup and cleanup are outside the timed batch. `--trace-ime text|rich none|start|update` runs the same batches with phase events so samples can be attributed to the pump rather than setup. The fake backend does not measure a native input method.

On Windows x64, isolated baseline and changed source builds used .NET 10.0.15 and 11.0.0, six warmups and 20 measured iterations with the in-process toolchain. Mean milliseconds per editor and 99.9% confidence intervals were:

| Runtime and case | Baseline | Changed |
|---|---:|---:|
| .NET 10, TextBox / none | 4.591 ± 0.675 | 4.912 ± 0.638 |
| .NET 10, TextBox / start | 1.353 ± 0.111 | 0.237 ± 0.009 |
| .NET 10, TextBox / update | 3.546 ± 0.203 | 2.087 ± 0.104 |
| .NET 10, RichTextBox / none | 2.918 ± 0.139 | 3.613 ± 0.470 |
| .NET 10, RichTextBox / start | 1.091 ± 0.056 | 1.713 ± 0.104 |
| .NET 10, RichTextBox / update | 1.866 ± 0.098 | 2.220 ± 0.115 |
| .NET 11, TextBox / none | 4.055 ± 0.602 | 4.585 ± 0.517 |
| .NET 11, TextBox / start | 1.213 ± 0.070 | 0.270 ± 0.018 |
| .NET 11, TextBox / update | 3.353 ± 0.232 | 2.025 ± 0.105 |
| .NET 11, RichTextBox / none | 3.004 ± 0.358 | 3.572 ± 0.239 |
| .NET 11, RichTextBox / start | 1.006 ± 0.106 | 1.643 ± 0.064 |
| .NET 11, RichTextBox / update | 1.695 ± 0.101 | 2.170 ± 0.104 |

Every case warned that iterations were short, and several distributions were multimodal. A repeat of the ordinary rich-text case had overlapping intervals on both runtimes, so its comparison is inconclusive. Focus-loss cases perform different work: the baseline left a composition active, while the change completes it. The observed differences therefore do not isolate implementation overhead and are not a general performance claim.

Phase-filtered .NET 10 rich-text/start traces included 8,496 complete baseline and 6,400 complete changed operations, with a partial final phase and no reported lost events. Sampled `FlowDocument.Clone` allocation weight was approximately 22 MB and 32 MB respectively; totals are statistical estimates, not exact bytes per operation. Pump-phase sampled-thread-time self/inclusive proportions for `RichTextBox.Capture` were 0.019%/31.19% baseline and 0%/47.48% changed, and for `FlowDocument.Clone` were 0.078%/31.13% and 0.017%/47.46%. GC waits dominated these samples, so they are not pure CPU times. Completion now performs rich-document edit and snapshot work absent from the defective baseline. The editor uses cloned snapshots for document and selection state; whether some cloning can be avoided without changing formatting, undo, or text-change semantics remains open, and no alternative has yet been validated.

## Focus restored during completion

The `Restore` case completes preedit on focus loss and refocuses the editor from the completion event. Each iteration pumps 16 freshly prepared editors; setup and cleanup are outside the timed operation. A Windows x64 in-process comparison used .NET 10.0.15 and 11.0.0, six warmups and 20 measured iterations for all eight editor/focus cases. Restore means in milliseconds per editor, with BenchmarkDotNet's 99.9% error bounds, were:

| Runtime and editor | Baseline | Changed |
|---|---:|---:|
| .NET 10, TextBox | 4.149 ± 0.220 | 3.969 ± 0.343 |
| .NET 10, RichTextBox | 2.952 ± 0.254 | 3.148 ± 0.229 |
| .NET 11, TextBox | 3.276 ± 0.263 | 3.271 ± 0.205 |
| .NET 11, RichTextBox | 2.919 ± 0.196 | 2.585 ± 0.134 |

The first three intervals overlap. The last barely separates, but short-iteration and multimodal warnings, as well as large outliers in other cases, prevent a reliable performance conclusion. The baseline leaves native input disabled while the change preserves the new owner, so the restore cases also perform different work. The fake backend does not measure native IME delivery.

Separate 20-second EventPipe sampled-thread-time and `GcVerbose` traces of TextBox/restore used phase events to exclude setup and cleanup. The baseline and changed traces contained 2,768 and 2,832 complete operations on .NET 10, and 2,688 each on .NET 11; each ended partway through another batch, with no reported lost events. Sampled allocation weights were approximately 6.55 GB and 6.68 GB on .NET 10, and 6.34 GB each on .NET 11. They are statistical weights, not exact allocation totals or proof of zero allocations. The pump includes rendering: `LineSegment` from `GeometryAlgorithms.FromPolygons` and dependency-property value publication dominate the sampled allocations in both versions. These existing rendering allocations require separate investigation against the zero-allocation rendering requirement.

For `SkiaVisualRenderer.CreateGeometryPath`, sampled self/inclusive proportions were 7.47%/10.25% baseline and 6.84%/9.44% changed on .NET 10; on .NET 11 they were 6.51%/9.09% and 6.51%/9.61%. These are sampled thread-time proportions, not isolated CPU costs; .NET 10 samples were dominated by GC waits. Focus ownership adds a weak-table generation object per native host, retained only with that host; the trace sampling did not resolve its size or rate, and no per-focus allocation claim is made. The benchmark's baseline and changed results do not establish whether that allocation can be eliminated while retaining host-identity ownership and lifetime behavior.

## Window creation sizing baseline

The `WindowCreationBenchmarks` workload creates, shows and closes a fresh
window through `PlatformWpfWindow`, using a simulated 16 × 39-DIP frame and
native geometry. Its setup verifies the staged chrome, show, poll, geometry and
close paths; it does not measure an operating-system window. On Windows x64,
the unchanged implementation was measured on .NET 10.0.15 and .NET 11.0.0
with BenchmarkDotNet 0.15.8 in-process, six warmups and 20 iterations of 250 ms.
Means and 99.9% error bounds in microseconds per operation were:

| Explicit dimensions | SizeToContent | .NET 10 baseline | .NET 11 baseline |
|---|---|---:|---:|
| No | Manual | 899.9 ± 54.73 | 824.5 ± 24.69 |
| No | Width | 409.6 ± 27.71 | 377.9 ± 25.33 |
| No | Height | 407.1 ± 26.31 | 370.6 ± 23.38 |
| No | WidthAndHeight | 381.9 ± 26.93 | 357.1 ± 22.77 |
| Yes | Manual | 707.6 ± 25.43 | 713.5 ± 36.28 |
| Yes | Width | 421.3 ± 26.10 | 382.0 ± 34.61 |
| Yes | Height | 402.4 ± 31.09 | 380.0 ± 19.46 |
| Yes | WidthAndHeight | 385.1 ± 22.83 | 370.1 ± 26.64 |

Several distributions were multimodal. These measurements are baseline only,
not a performance comparison. Separate EventPipe sampled-thread-time and
`GcVerbose` traces used 1,000 explicit/manual operations plus setup. On
.NET 10, `Window.Show` accounted for 45.81% inclusive and 0% self sampled
thread time; on .NET 11 it was 48.31% inclusive and 0% self. GC waiting
accounted for 20.70% self on .NET 10; on .NET 11 the largest self sample was
`Buffer.BulkMoveWithWriteBarrier` at 30.88%. These are sampled thread-time
proportions, not isolated CPU costs.

The allocation traces had 516 and 511 allocation samples on .NET 10 and 11
respectively, with no reported lost events. The largest identified RPF sites
included dependency-property value publication and dispatcher event removal;
they also included setup, font loading and rendering. Sampled bytes are
statistical weights, not exact per-operation allocations. Changed-code
measurements and phase-separated allocation attribution are still required
before making a keep-or-revert performance decision.
