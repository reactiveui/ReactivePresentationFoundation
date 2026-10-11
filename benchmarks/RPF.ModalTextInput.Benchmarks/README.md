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

The first candidate correction was measured with the same settings and machine:

| Explicit dimensions | SizeToContent | .NET 10 candidate | .NET 11 candidate |
|---|---|---:|---:|
| No | Manual | 899.3 ± 29.48 | 804.4 ± 39.46 |
| No | Width | 397.7 ± 26.04 | 430.6 ± 28.89 |
| No | Height | 389.2 ± 26.84 | 431.0 ± 32.81 |
| No | WidthAndHeight | 415.0 ± 27.27 | 373.1 ± 31.12 |
| Yes | Manual | 790.4 ± 28.39 | 709.2 ± 35.22 |
| Yes | Width | 517.5 ± 46.50 | 486.5 ± 55.05 |
| Yes | Height | 491.6 ± 69.60 | 544.6 ± 84.25 |
| Yes | WidthAndHeight | 400.1 ± 22.93 | 383.7 ± 26.72 |

The .NET 10 explicit/manual and explicit/width intervals do not overlap their
baselines; on .NET 11 automatic/height, explicit/width and explicit/height do
not overlap.
This indicates potential regressions in this workload, though its warnings,
in-process execution and the different client layout sizes limit attribution.
The other intervals overlap. This first candidate was subsequently revised.

The corresponding candidate `GcVerbose` traces recorded 574 and 569
allocation samples on .NET 10 and 11, with no reported lost events, versus
516 and 511 baseline samples. Sampled dispatcher event-removal arrays were
approximately 10.2 MB and 10.7 MB in the candidate, versus approximately
5.3 MB on each baseline. These sampling weights include setup, font work and
rendering; they do not establish exact bytes per window or the cause of the
timing difference. Candidate sampled-thread-time for `Window.Show` was
46.74% inclusive / 0% self on .NET 10 and 55.36% / 0% on .NET 11.
The `.NET 10` sample was again dominated by GC waiting (22.90% self).

The workload closes each window but does not pump the dispatcher between
operations. Closing can queue deferred unload work and shutdown handlers until
the dispatcher runs; accumulation may explain some of the changing iteration
times and event-removal samples. A balanced dispatcher-pumping workload and a
fresh unchanged-code comparison were needed before attributing the observed
differences to the sizing change.

### Dispatcher-pumped comparison

The workload was then changed to pump through application-idle priority after
each close. The unchanged build used an isolated checkout of `eab8d0c32`
with the same existing unrelated source and build-file edits as the candidate;
both used the same benchmark source. Windows x64 in-process runs used six
warmups and 20 iterations of 250 ms. Means and 99.9% error bounds in
microseconds per operation:

The candidate measurements precede the later correction that distinguishes an
initial framed report from a genuine one-axis user resize. That final change
requires another timed and traced comparison.

| Explicit | SizeToContent | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---|---|---:|---:|---:|---:|
| No | Manual | 768.3 ± 16.74 | 791.6 ± 14.41 | 827.3 ± 27.21 | 776.7 ± 23.99 |
| No | Width | 245.0 ± 11.00 | 267.0 ± 10.68 | 234.4 ± 10.90 | 273.9 ± 7.88 |
| No | Height | 237.8 ± 9.44 | 268.1 ± 15.08 | 236.8 ± 9.48 | 259.9 ± 8.76 |
| No | WidthAndHeight | 246.9 ± 11.41 | 248.2 ± 6.78 | 229.3 ± 9.46 | 236.1 ± 9.30 |
| Yes | Manual | 670.5 ± 9.47 | 660.7 ± 11.57 | 660.8 ± 18.82 | 589.0 ± 12.52 |
| Yes | Width | 264.0 ± 21.47 | 281.4 ± 12.63 | 259.6 ± 8.66 | 267.1 ± 14.45 |
| Yes | Height | 250.6 ± 11.51 | 279.8 ± 11.52 | 235.4 ± 7.27 | 264.0 ± 11.53 |
| Yes | WidthAndHeight | 235.5 ± 12.09 | 240.1 ± 10.62 | 223.1 ± 10.32 | 218.4 ± 7.94 |

Several intervals do not overlap, including slower single-axis content-sizing
cases and a faster .NET 11 explicit/manual case. Other intervals overlap.
Because the corrected implementation lays out a different client size, these
measurements do not isolate overhead; they also use a fake backend and several
distributions are multimodal. No general speedup or regression is established.

Separate 1,000-operation `GcVerbose` traces, including setup and rendering,
recorded 470/475 allocation samples on .NET 10 and 465/469 on .NET 11
(baseline/changed), with no reported lost events. Sampled
`ValuePublicationPhase` weights were approximately 3.94/5.97 MB on .NET 10
and 4.48/4.79 MB on .NET 11, attributed to
`DependencyObject.BeginValuePublication`. These weights are statistical,
not exact bytes per operation, and the additional property and layout work
has not been separated from setup. Dispatcher event-removal arrays did not
appear among the largest sampled sites in the pumped baseline.

Sampled-thread-time `Window.Show` self/inclusive proportions were
0%/44.47% baseline and 0%/44.40% changed on .NET 10, and 0%/52.51% and
0%/48.57% on .NET 11. These are not isolated CPU costs. The implementation
still performs two bounds queries for an applied paired layout; removing one
without changing public API or breaking reentrant geometry remains unverified.

### Final candidate comparison

After correcting first-report user-resize detection, the same pumped workload
and settings were rerun on the candidate. The baseline columns remain the
unchanged checkout above. Results are microseconds per operation with 99.9%
error bounds:

| Explicit | SizeToContent | .NET 10 baseline | .NET 10 final | .NET 11 baseline | .NET 11 final |
|---|---|---:|---:|---:|---:|
| No | Manual | 768.3 ± 16.74 | 958.5 ± 103.70 | 827.3 ± 27.21 | 855.4 ± 57.36 |
| No | Width | 245.0 ± 11.00 | 265.6 ± 15.18 | 234.4 ± 10.90 | 251.6 ± 9.73 |
| No | Height | 237.8 ± 9.44 | 277.1 ± 10.07 | 236.8 ± 9.48 | 250.4 ± 10.41 |
| No | WidthAndHeight | 246.9 ± 11.41 | 261.7 ± 9.04 | 229.3 ± 9.46 | 231.3 ± 14.21 |
| Yes | Manual | 670.5 ± 9.47 | 687.9 ± 31.21 | 660.8 ± 18.82 | 688.8 ± 36.83 |
| Yes | Width | 264.0 ± 21.47 | 277.1 ± 13.92 | 259.6 ± 8.66 | 263.5 ± 9.06 |
| Yes | Height | 250.6 ± 11.51 | 281.1 ± 14.39 | 235.4 ± 7.27 | 254.6 ± 11.12 |
| Yes | WidthAndHeight | 235.5 ± 12.09 | 249.5 ± 12.58 | 223.1 ± 10.32 | 225.1 ± 3.65 |

On .NET 10 the automatic/manual and both height-only cases have
non-overlapping intervals with the final measurement higher. The .NET 11
intervals overlap; the remaining .NET 10 intervals overlap. The automatic/manual
final result was particularly variable. The operation does different layout
work after the correctness change, and the fake backend excludes native
window costs, so attribution remains unresolved.

Final `GcVerbose` traces of 1,000 explicit/manual operations recorded 475 and
469 samples on .NET 10 and 11, respectively, with no reported lost events.
`ValuePublicationPhase` at `DependencyObject.BeginValuePublication`
accounted for about 5.54 MB and 5.44 MB of sampled weight; the baseline was
3.94 MB and 4.48 MB. These are statistical weights including setup and
rendering, not exact per-operation allocations. The changed layout requires
publishing native outer dimensions and arranging the client area separately;
avoiding the observed publication work without changing that behavior has not
been demonstrated. Final `Window.Show` sampled-thread-time self/inclusive
proportions were 0%/46.74% on .NET 10 and 0%/42.56% on .NET 11, versus
0%/44.47% and 0%/52.51% in the baseline. These proportions include waits and
are not isolated CPU times.

## Folder selection reconciliation (7 December 2026)

`FolderMixedSelectionBenchmarks` runs the real managed selection state through a previous selection, navigation, and a current report with 1, 4, or 16 new children. The mixed report also includes a previous-folder path. This is a managed-state workload; it does not establish that AppKit emits this report. On Windows 11, Intel Core Ultra 9 185H, BenchmarkDotNet 0.15.8 in-process, Release, 6 warmups and 20 iterations of 250 ms, the mean and BenchmarkDotNet error bounds in nanoseconds were:

| Children | Mixed | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---:|:---:|---:|---:|---:|---:|
| 1 | No | 222.5 ± 8.48 | 207.2 ± 7.44 | 198.0 ± 4.62 | 200.4 ± 2.41 |
| 4 | No | 349.8 ± 11.87 | 339.4 ± 8.89 | 322.2 ± 5.49 | 349.3 ± 9.23 |
| 16 | No | 800.2 ± 4.16 | 789.7 ± 8.95 | 729.9 ± 8.84 | 786.2 ± 16.89 |
| 1 | Yes | 156.0 ± 3.92 | 251.9 ± 8.16 | 137.8 ± 4.56 | 264.4 ± 8.55 |
| 4 | Yes | 196.2 ± 4.02 | 482.7 ± 8.51 | 162.5 ± 2.43 | 492.9 ± 7.69 |
| 16 | Yes | 367.3 ± 14.47 | 1,413.8 ± 12.53 | 297.1 ± 3.18 | 1,436.4 ± 31.41 |

The baseline rejects mixed reports; the changed implementation validates and formats their new children. These rows therefore do different work. The unchanged controls' intervals overlap except for the 4- and 16-child .NET 11 cases; attribution of those differences is unresolved. The baseline binary used the unchanged platform DLL with the same surrounding assemblies as the changed binary.

Separate GcVerbose traces ran two million mixed operations. For the changed .NET 10/.NET 11 runs, samples attributed to `FolderDialogNameState.SelectionChanged` included respectively 478/486 MB of `System.String`, 348/356 MB of `System.Char[]`, and 250/255 MB of `StringBuilder` sampled weight. Formatting the retained selection accounts for work absent from the baseline; the filtered array is reused instead of cloned. Other samples were attributed outside RPF methods due to inlining, including baseline strings and arrays, so the figures include harness/setup and cannot establish exact per-operation allocation or a complete comparison. Sampled-thread-time reports attributed baseline `Program.Main` self/inclusive 73.93%/92.67% (.NET 10) and 85.49%/91.99% (.NET 11), while changed reports showed `Object.MemberwiseClone` 83.64%/84.14% and 90.88%/90.88%; symbol attribution and inlining prevent a reliable bottleneck conclusion. Raw traces and the inspection tool are under `C:\Temp`.

## Folder environment expansion (7 December 2026)

`FolderEnvironmentBenchmarks` resolves an entered existing temporary folder through `FolderDialogNameState.TryResolve`, including normal path validation and filesystem existence checks. The token case uses a process-local environment variable set during setup; the plain case contains no percent character. On Fedora 45 WSL, Intel Core Ultra 9 185H, BenchmarkDotNet 0.15.8 in-process, Release, 6 warmups and 20 iterations of 250 ms, the paired means and BenchmarkDotNet error bounds in nanoseconds were:

| Input | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---|---:|---:|---:|---:|
| Plain | 935.6 ± 21.91 | 861.3 ± 15.70 | 789.1 ± 15.54 | 683.9 ± 17.38 |
| Environment token | 10,137.8 ± 490.62 | 10,071.2 ± 314.77 | 10,029.6 ± 506.48 | 10,029.4 ± 249.43 |

The plain-case intervals do not overlap and the changed result is lower for this workload; token-case intervals overlap and are inconclusive. Results include filesystem checks and do not measure full native dialog presentation. The same source and dependencies were used for both builds except for the expansion change.

Separate GcVerbose traces ran 100,000 plain-name operations per runtime. At `FolderDialogNameSyntax.ExpandUnixEnvironmentVariables`, baseline .NET 10/.NET 11 sampled weights included 11.29/11.18 MB of `System.Char[]`, 9.48/9.59 MB of `StringBuilder`, and 6.82/7.35 MB of `System.String`. No allocations were sampled at that method in the changed traces. These are statistical weights including setup and are not exact allocation totals or evidence of zero allocations. Other sampled allocations remain, including strings at `TrimTrailingSeparators` and arrays at `FolderDialogNameState.TryResolveCancellable`; changing those is outside this measurement.

In separate sampled-thread-time traces, `Interop.Sys.Stat` self/inclusive proportions were 36.86%/36.86% and 35.70%/35.70% on .NET 10 baseline/changed, and 59.69%/59.69% and 58.00%/58.00% on .NET 11. Class initialization and harness startup were also sampled, so these are not isolated native call timings. Raw traces and the allocation inspection tool are outside the repository under `/home/rpf` and `C:\Temp`.
