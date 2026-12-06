# Modal text-input benchmark

This fixture creates an owner window and a focused popup over a fake native backend. Each measured operation resets the dispatcher input method to `Off`, enqueues one native `ModeChanged` notification, and calls the real owner `PlatformWpfWindow.Pump`. Setup verifies that the popup is the keyboard recipient and that an unsuppressed notification reaches the input method. The `Suppressed` parameter enters a dialog input suppression lease on the popup.

The state reset is part of the measured operation. In an implementation that incorrectly delivers the notification while the popup is suppressed, every iteration changes `On` to `Off` before dispatching the notification. With correct suppression, only the first reset changes state. Therefore a comparison includes the consequences of delivering the event, including the reset and its notification, and does not isolate just the cost of the suppression check.

Build each runtime in Release with `-p:RPFWithoutAppleTargets=true -m:1`. The serialized build avoids concurrent writes in the project graph when the benchmark-only friend-access property is present. For example:

```powershell
dotnet build benchmarks/RPF.ModalTextInput.Benchmarks/RPF.ModalTextInput.Benchmarks.csproj -c Release -f net10.0 -p:RPFWithoutAppleTargets=true -m:1
dotnet run --project benchmarks/RPF.ModalTextInput.Benchmarks/RPF.ModalTextInput.Benchmarks.csproj -c Release -f net10.0 --no-build -- --filter '*PumpModeChange*' --inProcess --warmupCount 6 --iterationCount 20 --iterationTime 250 --artifacts <scratch-directory>
```

Repeat with `net11.0`, using an idle machine and the same settings for baseline and change. The in-process toolchain shares the benchmark process and does not provide process isolation. Its confidence intervals describe the captured samples, not other machines or native window backends.

For separate EventPipe captures, execute the built DLL with `--trace unsuppressed` or `--trace suppressed`. Each runs five million operations of the same fixture. Capture CPU sampling and `gc-verbose` separately from timing, and keep traces outside the repository. Startup and teardown are included in each trace; distinguish their allocations from the repeated operation.

On Windows x64 on 6 December 2026, the unchanged and revised routes were measured with six warmups and 20 measured iterations of 250 ms, using the in-process toolchain and .NET 10.0.15 and 11.0.0. Values below are mean nanoseconds per operation with 99.9% confidence intervals:

| Runtime and popup | Before | Revised |
|---|---:|---:|
| .NET 10, unsuppressed | 872.4 ± 39.22 | 894.8 ± 36.11 |
| .NET 10, suppressed | 862.0 ± 11.97 | 267.8 ± 12.12 |
| .NET 11, unsuppressed | 782.9 ± 23.07 | 828.1 ± 36.85 |
| .NET 11, suppressed | 798.1 ± 16.29 | 285.3 ± 9.96 |

The unsuppressed intervals overlap, so neither comparison establishes a timing change. An earlier .NET 11 result showed a non-overlapping difference for an intermediate implementation; sampled CPU data did not isolate a cause, and that result is not a measurement of the final route. Suppressed results include the intentionally different state-change and reset behavior described above, so they do not isolate dispatch overhead.

Separate `GcVerbose` traces sampled approximately 240 MB of `InputMethodStateChangedEventArgs` across five million unsuppressed operations on both runtimes before and after the change, split between dispatch and the benchmark's state reset. The revised suppressed traces sampled no steady-state instances of that event-argument type; startup allocations remained, and sampling cannot establish zero allocations. For suppressed operations, sampled CPU self/inclusive proportions in `DrainTextInput` were 23.77%/28.16% before and 5.77%/19.07% after on .NET 10, and 24.38%/30.92% before and 5.96%/21.96% after on .NET 11. Corresponding `Pump` proportions were 1.50%/38.79% and 5.79%/58.74% on .NET 10, and 1.05%/40.33% and 5.32%/63.72% on .NET 11. Samples include setup and are proportions, not exact per-operation costs. The retained event-argument allocation supports input-method change notifications; removing it would change that event contract.
