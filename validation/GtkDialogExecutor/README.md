# GTK dialog executor prerequisite

This fixture compiles the executor source with RPF's dispatcher and runs TUnit tests without initializing GTK. It checks
worker ownership, concurrent callers, nested dispatcher work, cancellation, exception propagation, initialization and
shutdown. Worker modal frames must observe dispatcher shutdown; an arbitrary callback that blocks indefinitely or pushes
a frame that ignores shutdown can prevent disposal from completing.

On 23 November 2026, the fixture built with .NET SDK 11.0.100 without warnings or errors and all ten tests passed on
Windows and Fedora 45 using .NET 11.0.0. Builds used `MinVerVersionOverride=0.1.0-preview.0` and isolated outputs.
Windows coverage instrumentation included the fixture assembly; Mtpunittestmcp reported 34/37 lines and 10/12 branches
for the executor's non-async methods. The remaining native GTK, owner, callback and visual behavior is not covered here.
The RPF platform's `net11.0-macos` target also cross-built on Windows with zero warnings or errors using the isolated SDK's
preview macOS workload; no native macOS execution was performed.

The GTK owner lifetime now also accepts an external cancellation token and synchronizes its frame list. The linked
`GtkDialogOwnerLifetimeTests` and `GtkDialogLifetimeCancellationTests` passed 12/12 on Windows and Fedora 45; the
existing native scenario passed on Fedora X11 and headless Weston. This verifies the bridge primitive and existing
same-thread behavior, not use of the token by an executor-hosted dialog.

The executor is not yet used by the application. The sequential native dialog test still fails with the existing GTK
thread restriction. Integrating it requires a caller-dispatcher wait and cancellation bridge, owner export and lease
lifetime on the owner dispatcher, caller-thread acceptance callbacks, and a shared strategy for GTK dialogs, message
boxes and system colors. No complete dialog or platform parity is claimed by this fixture.
