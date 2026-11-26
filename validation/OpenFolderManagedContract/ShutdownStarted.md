# Folder dialog during dispatcher shutdown

On 26 November 2026, the shared `OpenFolderShutdownOracleTests` test was run
interactively on Windows x64 against genuine WPF 11.0.0 and a current-source RPF
build. In each run, an ownerless native folder chooser opened from a fresh STA
dispatcher's `ShutdownStarted` handler. Cancelling the chooser returned `false`
without raising `FolderOk`; both public dispatcher shutdown flags were false at
dialog admission. Each TUnit run passed one test with no skips. The RPF run was
repeated with coverage; Mtpunittestmcp reported 6 of 93 lines in
`OpenFolderDialog` executed, reflecting this narrow cancellation scenario.

The test is opt-in: set `RPF_FOLDER_SHUTDOWN_ORACLE=1`, run the WPF or RPF test
executable with `--treenode-filter '/*/*/OpenFolderShutdownOracleTests/*'`, and
cancel the window titled `RPF folder shutdown oracle`. Each run uses a fresh STA
thread and has a 60-second deadline. The RPF coverage output is in
`C:/Temp/rpf-folder-shutdown-oracle-coverage`. Both projects built on Windows
with SDK 11.0.100, runtime 11.0.0 and zero warnings or errors.

This does not verify accepted selections, owned dialogs, a shutdown initiated
while a chooser is already open, Linux GTK, macOS, or visual parity. In
particular, the WPF result is a baseline for further Linux investigation, not
evidence that the GTK implementation already matches it.
