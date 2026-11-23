# GTK dialog executor prerequisite

This fixture compiles the executor source with RPF's dispatcher. Its managed TUnit tests run without initializing GTK and check
worker ownership, concurrent callers, nested dispatcher work, cancellation, exception propagation, initialization and
shutdown. Worker modal frames must observe dispatcher shutdown; an arbitrary callback that blocks indefinitely or pushes
a frame that ignores shutdown can prevent disposal from completing.

On 23 November 2026, the fixture built with .NET SDK 11.0.100 without warnings or errors and all ten tests passed on
Windows and Fedora 45 using .NET 11.0.0. Builds used `MinVerVersionOverride=0.1.0-preview.0` and isolated outputs.
Windows coverage instrumentation included the fixture assembly; Mtpunittestmcp reported 34/37 lines and 10/12 branches
for the executor's non-async methods. Those managed tests do not cover native GTK, owner, callback or visual behavior.
The RPF platform's `net11.0-macos` target also cross-built on Windows with zero warnings or errors using the isolated SDK's
preview macOS workload; no native macOS execution was performed.

The GTK owner lifetime now also accepts an external cancellation token and synchronizes its frame list. The linked
`GtkDialogOwnerLifetimeTests` and `GtkDialogLifetimeCancellationTests` passed 12/12 on Windows and Fedora 45; the
existing native scenario passed on Fedora X11 and headless Weston. This verifies the bridge primitive and existing
same-thread behavior, not use of the token by an executor-hosted dialog.

The opt-in `NestedNativeChoosersShareExecutorThread` test creates two real GTK folder backends on the executor. It keeps
the outer chooser open while a nested chooser is shown and cancelled, then cancels the outer chooser and checks that
both used the same thread. It passed without skips on Fedora 45 under isolated X11 and headless Weston Wayland using
.NET 11.0.0. The test invokes the backend directly; it does not cover public dialog routing, owners, acceptance callbacks,
physical input or visual parity. Results are in `C:/Temp/rpf-gtk-executor-native-x11` and
`C:/Temp/rpf-gtk-executor-native-wayland`.

An X11 run with coverage instrumentation reported the test as passed but then terminated with an
`InvalidProgramException` in an async state machine. Its process exit was unsuccessful, so it is not a clean
coverage verification; the X11 result above is from a separate uninstrumented run.

Run this test with `RPF_GTK_EXECUTOR_NATIVE_TESTS=1`, disable .NET and test-platform telemetry, and use
`GDK_BACKEND=x11` with `xvfb-run`, or `GDK_BACKEND=wayland` with the private `tools/RunUnderWeston.cs` runner. Filter
to `/*/*/GtkDialogExecutorNativeTests/*` and check that the test was not skipped. The parent creates a private temporary
state directory and starts a separate test process with a deadline; on failure it retains the directory for diagnosis.

GTK dialogs, message boxes and system colors now use the shared executor and caller-dispatcher bridge. Sequential public
folder-dialog cancellation on separate caller threads passes on Fedora 45 X11 and headless Wayland. Managed validation
also covers dispatcher publication, timer startup, cancellation and shutdown failures on Windows and Fedora 45. These
checks do not establish complete dialog behavior, native Cocoa behavior or visual parity.

`GtkDialogCallerWait` provides a caller-dispatcher wait for that integration. Its tests cover queued and reentrant
callbacks, cancellation, shutdown, shutdown-handler reentrancy and `ExitAllFrames`. A false return means only that the
wait stopped: the operation can still be running and its owner must cancel and join it before releasing any resources.
The primitive does not pump GTK events itself; public dialog operations use it through the caller exchange and drain path.
On 23 November 2026, all nine caller-wait tests passed on Windows and Fedora 45 with .NET 11.0.0; the existing ten
managed executor tests also passed on each. Mtpunittestmcp reported 19/19 lines and 10/10 branches for the wait method
in the Windows coverage run. This does not verify GTK behavior or visual parity.

The caller exchange posts managed work to its caller and keeps the worker dispatcher responsive for reentrant work.
When cancellation or shutdown interrupts the wait, it aborts a queued callback or drains one that has already started.
The drain continues after dispatcher-frame errors and reports failures after callback completion. Eleven managed exchange
tests passed on Windows and Fedora 45; the isolated Fedora X11 and headless Wayland native test also observed a GLib
callback after cancellation while an admitted caller callback remained active. A worker marker queued after lifetime
cancellation precedes the GLib callback. The native check uses the production GTK
loop factory but does not route an application dialog through the exchange. Later public-dialog, message-box and
system-color tests cover the scenarios described above; accepted selections across separate callers and visual parity
remain unverified.
Mtpunittestmcp reported 58/66 lines and 29/36 branches for the caller exchange and 27/28 lines and 8/8 branches for the
drain loop in the Windows managed run; those counts do not establish native or public dialog parity.
