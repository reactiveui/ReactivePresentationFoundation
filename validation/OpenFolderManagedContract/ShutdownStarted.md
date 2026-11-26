# Folder dialog during dispatcher shutdown

[Active chooser shutdown observations](Wpf/OpenFolderActiveShutdownOracle.observations.md)
compare owned and ownerless WPF 11 choosers when shutdown is requested after
they are already visible. The ownerless acceptance path remains unverified.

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

## GTK admission

Before the fix, Fedora 45 public-dialog tests failed all three cancellation,
acceptance and veto cases on both isolated X11 and headless Weston Wayland:
the dispatcher lifetime guard threw before opening the chooser. A fresh Fedora
source build with the revised lifetime and GTK service admission guards passed
all three cases on each backend, with no skips. The tests check the caller and
worker threads, callback selection and rollback, and completed shutdown. A
separate test confirmed that a fully stopped dispatcher still rejects the
dialog. Build and test logs are under `/home/rpf/folder-shutdown-fixed-*` and
`/home/rpf/folder-shutdown-finished.log`; the pre-fix failures remain in the
corresponding non-`fixed` logs. Portable PDB checksums matched the compiled
dialog guard and test source. The Fedora build used .NET 11.0.0 and had zero
warnings or errors.

The shared GTK service tests passed eight cases each on Windows and Fedora 45;
Fedora used the Windows-built portable test binaries. These include the new
shutdown-handler admission check and the existing cleanup check for an
operation already in progress. The Windows .NET 11 framework source build also
passed without warnings or errors.

## Caller window pumping

The WPF-only `OpenFolderOwnedShutdownOracleTests` test uses an owned native
chooser inside `ShutdownStarted`. On Windows with WPF 11.0.0, the disabled
owner processed a posted native message and a subsequent `WM_PAINT` while the
chooser remained open; the TUnit test passed without skips. Its opt-in switch
is `RPF_FOLDER_OWNED_SHUTDOWN_ORACLE=1`; the result is in
`C:/Temp/rpf-wpf-owned-shutdown-oracle`.

RPF previously skipped the caller-window pump throughout the shutdown handler.
The managed regression observed zero host pumps inside that handler. A second
test found nine stale pump attempts from an earlier cancelled operation while a
later handler ran a nested dispatcher frame. With the revised pump admission,
the direct host test and all nine dispatcher-service tests passed on Windows.
The direct test's coverage report shows both branches of `PumpCallerWindows`
executed; the host is an instrumented test host, not a rendered native window.

On Fedora 45 under WSL2, the fresh source build passed with no warnings or
errors. All nine service tests, the direct host-pump test, and the stopped
dispatcher test passed. The public GTK chooser tests passed cancellation,
acceptance, and veto cases with caller host pumping on both isolated X11 and
headless Weston Wayland. Compiler PDB checksums matched the changed source.
Two earlier Wayland runs exposed repeated acceptance submissions in the test
driver; another exposed cancellation racing a successful acceptance. Their
failure logs were retained. The driver now submits acceptance exactly once and
only cancels after the callback for a veto; the assertions remain unchanged.
Results are in `/home/rpf/folder-pump-no-cancel-results-x11` and
`/home/rpf/folder-pump-no-cancel-results-wayland`; the headless Wayland run
still emitted GTK seat criticals.

These checks do not establish accepted-selection behavior in WPF during
shutdown, actual GTK owner-window pixel rendering, shutdown initiated while a
native chooser is already open, physical input, macOS, or visual parity.
Fedora ran under WSL2; the Weston test used a headless compositor. The inventory
entry remains open.
