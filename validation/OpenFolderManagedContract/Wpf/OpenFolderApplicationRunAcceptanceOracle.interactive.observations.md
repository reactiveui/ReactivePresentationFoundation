# Interactive acceptance after shutdown: unverified diagnostic

The separate opt-in OpenFolderApplicationRunAcceptanceOracleTests fixture preserves all existing cancellation oracles. It builds against genuine WPF 11.0.0, roll-forward disabled, with zero warnings/errors. It creates one application per child process, opens a native chooser inside Application.Run, and requests InvokeShutdown only after observing the exact same-process chooser.

Its acceptance hypothesis requires InvokeShutdown-return before exactly one FolderOk on the original caller; started=true/finished=false in FolderOk and ShowDialog-return; result=true and the exact seeded initial folder; ShowDialog-return before ShutdownFinished; and Application.Run-return with started=true/finished=true. Callback thread, access, count, selection and order are journaled. A 90-second same-title/same-process WM_CLOSE watchdog bounds the chooser, and an independent 110-second process deadline bounds startup or cleanup failure.

## Attempt on 2026-11-26

Both runs were launched through CodexComputerRun after dry runs. Owned child PID13072/chooser526140 and ownerless child PID31604/chooser18351746 were enumerated foreground=true. Both journals independently proved InvokeShutdown had returned with started=true, finished=false, chooserAlive=true, visible=true and enabled=true.

For each exact handle, find_ui_elements with role=button/max_elements=30 returned: An error occurred invoking 'find_ui_elements'. No acceptance input was sent. No alternate keyboard, coordinate or native-input route was used. Activation was unnecessary because both exact chooser windows were already foreground.

The watchdog closed each exact chooser after approximately 90 seconds. Both returned false with callback count0, followed by ShutdownFinished and Application.Run-return exitCode0. Each TUnit run honestly failed its successful-acceptance assertions: total1/passed0/failed1/skipped0. This reflects blocked interaction, not an observed WPF acceptance defect.

The uniquely named temporary folder trees were retained with the diagnostic evidence.

Retain the fixture as an unverified opt-in diagnostic. It skips without explicit opt-in and must not be cited as evidence that successful acceptance after shutdown was observed. A later attempt requires functioning semantic desktop tooling or explicitly changed interaction authorization.

## Evidence

- Build: C:/Temp/rpf-interactive-acceptance-oracle-build4.log
- Binary: C:/Temp/rpf-interactive-acceptance-oracle/bin/Wpf/debug/Wpf.dll
- Owned raw journal: %TEMP%/rpf-application-run-acceptance-13072-True.log
- Ownerless raw journal: %TEMP%/rpf-application-run-acceptance-31604-False.log
- Screenshots: C:/Temp/rpf-interactive-acceptance-oracle/{owned,ownerless}-blocked.png
- TRX: C:/Temp/rpf-interactive-acceptance-oracle/owned-results/acceptance-owned.trx
- TRX: C:/Temp/rpf-interactive-acceptance-oracle/ownerless-results/acceptance-ownerless.trx

Use C:/Temp/rpf-dotnet-11-ga/dotnet.exe and the binary above, with:
--treenode-filter /*/*/OpenFolderApplicationRunAcceptanceOracleTests/*
--test-parameter RPF_FOLDER_APPLICATION_RUN_ACCEPTANCE_ORACLE=1
--report-trx --report-trx-filename acceptance-ownerless.trx
--results-directory C:/Temp/rpf-interactive-acceptance-oracle/ownerless-results

Owned mode additionally needs:
--test-parameter RPF_FOLDER_APPLICATION_RUN_OWNED=1

Run ownership modes as separate processes. The chooser title contains the actual test-host child PID; the launch wrapper PID differs. Observe the journal's InvokeShutdown-return before input, verify the exact chooser foreground, then use semantic controls. Stop if semantic lookup or activation fails.
