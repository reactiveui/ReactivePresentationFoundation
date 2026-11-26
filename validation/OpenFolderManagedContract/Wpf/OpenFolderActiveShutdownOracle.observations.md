# Native active chooser shutdown observation

Observed on Windows on 2026-11-26 using the GA .NET/WPF 11.0.0 runtime at `C:\Temp\rpf-dotnet-11-ga`.

`OpenFolderActiveShutdownOracleTests` waits until its uniquely titled native chooser exists in the test process, then queues `InvokeShutdown` on that chooser's dispatcher. It records lifecycle events and flags and validates their ordering with TUnit assertions. The watchdog requests cancellation of only that same-process, exact-title chooser after 25 seconds.

| Observation | Owned chooser | Ownerless chooser |
| --- | --- | --- |
| `ShutdownStarted` flags | started=false, finished=false | started=false, finished=false |
| `ShutdownFinished` flags | started=true, finished=false | started=true, finished=false |
| Flags after `InvokeShutdown` returns | started=true, finished=true | started=true, finished=true |
| Chooser HWND alive after `InvokeShutdown` returns | false | true |
| `ShowDialog` result | false after shutdown | false after explicit chooser cancellation |
| `FolderOk` during cancellation | absent | absent |

Both cases have this observed ordering: `ShowDialog-enter`, chooser observed, `InvokeShutdown-enter`, `ShutdownStarted`, `ShutdownFinished`, `InvokeShutdown-return`, `ShowDialog-return`, observation end. The ownerless chooser remains on the original `ShowDialog` stack after the dispatcher has finished shutdown.

Final strengthened run: process 11464, 2 tests passed, 0 failed. Owned shutdown entered at 219 ms, returned at 327 ms with the chooser gone, and `ShowDialog` returned false at 357 ms. Ownerless shutdown entered at 203 ms, returned at 204 ms with the chooser alive, and `ShowDialog` returned false at 9624 ms after Computer Run closed that exact chooser HWND 919364. No exception was recorded. These elapsed times describe one observation, not timing requirements.

Raw independent journals remain at `%TEMP%\rpf-active-shutdown-11464-True.log` and `%TEMP%\rpf-active-shutdown-11464-False.log`. Earlier independent journals include process 29748. The final TRX is `bin/Debug/net11.0-windows/TestResults/active-shutdown-cancel-final.trx`. Build passed with zero warnings/errors. The Cobertura collector emitted an empty package list; Mtpunittestmcp reported the project absent, so this run makes no coverage claim.

Acceptance after ownerless shutdown remains unverified. A separate exploratory run left a surviving chooser visible but not foreground; Computer Run `activate_window` and `find_ui_elements` returned generic errors, and a bounded task switch did not foreground it. No accept input or FolderOk event was observed. Its 25-second watchdog cancelled the chooser. That exploratory acceptance case was removed from the retained cancellation tests. No inference about post-shutdown acceptance or callback thread affinity is warranted.

On 26 November 2026, read-only native metadata was added at chooser discovery,
immediately after `InvokeShutdown` returns, and once at least one second after
observation start when the chooser survives shutdown. In process 31388, the
ownerless chooser `0x8204BC` was alive, visible and enabled both immediately
after shutdown and at the one-second sample. Its native owner `0x520674` was
alive, invisible and disabled, and belonged to the same process. Thus the
ownerless WPF call nevertheless had a native owner. In a prior run (process
27012), the immediate chooser visibility flag was false while the enabled flag
was true, demonstrating that the immediate sample depends on native dialog
timing. These are individual `IsWindow`, `IsWindowVisible`, `IsWindowEnabled`
and `GetWindow(GW_OWNER)` snapshots, not a guarantee of input accessibility.

Computer Run verified the exact surviving chooser in process 31388 as not
foreground; `find_ui_elements` returned a generic error. No focus or acceptance
input was attempted. The exact-window watchdog requested cancellation at 25.2 s;
`ShowDialog` returned false and no `FolderOk` was observed. The owned chooser
was gone immediately after shutdown. Both TUnit cases passed with no skips;
the build completed with zero warnings and errors. The runtime configuration
pins both .NET and Windows Desktop to 11.0.0 with roll-forward disabled. The
TRX is `bin/Debug/net11.0-windows/TestResults/active-shutdown-metadata-settled-20261126.trx`;
the journals are `%TEMP%\rpf-active-shutdown-31388-{True,False}.log`. No
post-shutdown acceptance, callback affinity, Linux or macOS behavior was tested.

Run through Computer Run with executable `C:\Temp\rpf-dotnet-11-ga\dotnet.exe` and these separate arguments:

```text
C:\Projects\RPF\validation\OpenFolderManagedContract\Wpf\bin\Debug\net11.0-windows\Wpf.dll
--treenode-filter
/*/*/OpenFolderActiveShutdownOracleTests/*
--test-parameter
RPF_FOLDER_ACTIVE_SHUTDOWN_ORACLE=1
--report-trx
--report-trx-filename
active-shutdown-cancel-final.trx
```

The test creates a process-specific temporary initial folder and intentionally leaves it in place. This is a Windows WPF oracle, not Linux/macOS or RPF runtime verification.

## Fedora baseline

An opt-in public RPF GTK comparison was built from current source on Fedora 45
WSL2 with .NET 11.0.0. On both isolated X11 and headless Weston Wayland, the
owned and ownerless cases failed because `InvokeShutdown` threw before raising
the shutdown event: `Dispatcher shutdown is prevented by an active owner-thread
operation.` The test driver cancelled the chooser after capturing the exception,
so all four failures completed without timeouts or skips. The test source was
verified against the compiler's portable PDB. Results and logs are under
`/home/rpf/active-folder-shutdown-results-{x11,wayland}` and
`/home/rpf/active-folder-shutdown-{x11,wayland}.log`.

The subsequent Linux implementation retains a session-specific caller channel
after dispatcher shutdown and handles owner retirement separately. Final RPF
verification is recorded in [the shutdown validation receipt](../GtkShutdownSession.md).
WPF acceptance after shutdown, real desktop input, visual behavior, and macOS
remain unverified. Separate [Application.Run observations](OpenFolderApplicationRunShutdownOracle.observations.md)
cover that outer-loop case.
