# Native chooser shutdown inside Application.Run

Observed on Windows x64 on 2026-11-26 with genuine .NET/WPF 11.0.0, roll-forward disabled, from `C:\Temp\rpf-dotnet-11-ga`. This is separate from the direct-dispatcher oracle.

The opt-in TUnit test creates an Application with ShutdownMode.OnExplicitShutdown on an STA thread, enters Application.Run, opens a native OpenFolderDialog from a queued dispatcher callback, and calls Dispatcher.InvokeShutdown after finding the exact chooser title in the same process. Owned and ownerless cases must run in separate processes because WPF Application is a process singleton.

Both cases showed this order:

1. Application.Run-enter and ShowDialog-enter.
2. Chooser observed; InvokeShutdown-enter.
3. ShutdownStarted, with started=false and finished=false.
4. InvokeShutdown-return, with started=true and finished=false; chooser alive.
5. One-second observation: chooser visible and enabled; started=true and finished=false.
6. Exact-title, same-process watchdog posts WM_CLOSE after 25 seconds.
7. ShowDialog-return result=false, with started=true and finished=false.
8. ShutdownFinished, with started=true and finished=false.
9. Application.Run-return exitCode=0, with started=true and finished=true.

No FolderOk or exception was observed. The owned chooser retained its visible disabled native owner; the ownerless chooser had an invisible disabled native owner in the same process. Immediate visibility snapshots varied during chooser initialization, so the one-second observation is retained independently.

The initial exploratory tests failed because they intentionally retained the direct-dispatcher oracle ordering; those failure receipts remain as `application-run-{true,false}.trx`. The retained test asserts the observed Application.Run ordering. Build passed with zero warnings/errors.

Both final TUnit runs passed one test each, with zero failures and zero skips. Final run child PIDs were 22636 (owned) and 16220 (ownerless). Computer Run enumerated both exact chooser windows after the shutdown request; no focus manipulation or input was used. Raw journals are `%TEMP%\rpf-application-run-shutdown-22636-True.log` and `%TEMP%\rpf-application-run-shutdown-16220-False.log`. Final TRX files are `bin/Debug/net11.0-windows/TestResults/application-run-final-{true,false}.trx`.

To reproduce, launch the Wpf.dll through Computer Run using `C:\Temp\rpf-dotnet-11-ga\dotnet.exe`, with arguments:

```text
C:\Projects\RPF\validation\OpenFolderManagedContract\Wpf\bin\Debug\net11.0-windows\Wpf.dll
--treenode-filter
/*/*/OpenFolderApplicationRunShutdownOracleTests/*
--test-parameter
RPF_FOLDER_APPLICATION_RUN_SHUTDOWN_ORACLE=1
--report-trx
--report-trx-filename
application-run-ownerless.trx
```

For the owned case, add a separate `--test-parameter` followed by `RPF_FOLDER_APPLICATION_RUN_OWNED=1`, and choose a distinct TRX filename. The test leaves a process-specific temporary initial folder in place.

The Mtpunittestmcp server exposes coverage queries only; no coverage data was found for this validation project, and no coverage claim is made. This oracle establishes cancellation ordering for Dispatcher.InvokeShutdown during Application.Run. It does not establish Application.Shutdown behavior, selection acceptance after shutdown begins, RPF runtime behavior, Linux, macOS, physical input, or Native AOT support.