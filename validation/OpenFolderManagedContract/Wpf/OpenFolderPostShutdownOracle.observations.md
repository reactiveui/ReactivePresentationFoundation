# New ownerless chooser after dispatcher shutdown

On Windows, 26 November 2026, a fresh ownerless WPF `OpenFolderDialog` was
shown on an isolated STA after `Dispatcher.InvokeShutdown()` had returned and
both shutdown flags were true. The opt-in TUnit oracle uses a unique title and
checks the process ID before its watchdog posts `WM_CLOSE` to the exact chooser
after ten seconds. It never forces focus.

The final run (test child process 25972) recorded, in order:

1. `ShutdownStarted`: `HasShutdownStarted=false`, `HasShutdownFinished=false`.
2. `ShutdownFinished`: `HasShutdownStarted=true`, `HasShutdownFinished=false`.
3. `InvokeShutdown` returned with both flags true.
4. A newly constructed chooser entered `ShowDialog` with both flags true.
5. The watchdog found the matching same-process HWND. Its immediate native
   snapshot reported visible=false and enabled=true. Computer Run separately
   observed the exact title and HWND 10225310 as a visible foreground window;
   this later observation does not establish a precise visibility transition.
6. The watchdog requested its closure. `ShowDialog` returned `false` with both
   shutdown flags true. No `FolderOk` or exception was recorded.

The strengthened TUnit test passed once (one executed, zero failed), with a
zero-warning, zero-error build. The result is
`bin/Debug/net11.0-windows/TestResults/post-shutdown-oracle-final.trx` and the
independent journal is `%TEMP%/rpf-post-shutdown-25972.log`. An earlier run
(process 19976) also passed and recorded the same lifecycle. The executable was
launched with `C:\Temp\rpf-dotnet-11-ga\dotnet.exe`; the runtime config pins
both .NET and Windows Desktop to 11.0.0 and disables roll-forward.

Run the built oracle through Computer Run with these separate arguments:

```text
C:\Projects\RPF\validation\OpenFolderManagedContract\Wpf\bin\Debug\net11.0-windows\Wpf.dll
--treenode-filter
/*/*/OpenFolderPostShutdownOracleTests/*
--test-parameter
RPF_FOLDER_POST_SHUTDOWN_ORACLE=1
--report-trx
--report-trx-filename
post-shutdown-oracle-final.trx
```

The test intentionally leaves a process-specific temporary initial folder.
It covers cancellation, not accepting a folder or callback behavior after
shutdown. It is a Windows WPF observation, not RPF, Linux, or macOS validation.
The Mtpunittestmcp server exposes coverage queries but no test runner here; its
query of the earlier empty collector report found no Wpf project, so no coverage
claim is made.
