# Clearing the retained folder name after deselection

The `RPF_FOLDER_CLEARED_NAME_TESTS=1` scenario selects a GTK folder row and Ctrl-clicks it off after a deliberate
same-row double-click separation. It independently proves the raw tree selected-row count changes from one to zero
and observes the retained child name. It then focuses the editable folder-name entry, sends Ctrl+A and Backspace
through the native input helper, and waits for both empty text and zero raw selected rows before submission.
No GTK selection or text-setting API substitutes for the pointer and keyboard transitions.

Explicit Select after that real edit accepts the current browse directory. The former child and other unselected
children are absent from the result and recent history. Four chooser presentations check history enabled, history
disabled, `FolderOk` veto and cancellation, including tentative event snapshots and rollback to the prior public name.
This differs from leaving the retained name untouched, where Select accepts the former child.

The existing framework passed these cases. No production behavior mismatch was demonstrated and no framework source
changed. The OpenFolderDialog inventory entry remains partial.

## Verification on 12 November 2026

The focused Release `net11.0` fixture built on Windows with zero warnings/errors. It reused unchanged source-built
production dependencies from `85da41996` under `C:/Temp/rpf-folder-composition-build`. This was fixture-only compilation,
not a new full-framework source build. Fedora 45 WSL executed copied portable test binaries with only the copied
runtime configuration changed to its installed .NET 11 RC3 runtime.

| Host and input | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed cases | 5/5, zero skips |
| Fedora Xvfb/X11, GTK 3.24.52 | Four clear-name transactions after raw empty selection | 1/1, zero skips |
| Fedora private nested Weston, native GTK Wayland | Same four pointer and keyboard transactions | 1/1, zero skips |
| Fedora Xvfb/X11 | Previous retained-name native scenario after shared driver extension | 1/1, zero skips |
| Windows genuine WPF and RPF-hosted Shell dashboard examples | Toggle First with Ctrl+Space, clear Folder field, Select returns current parent | 1/1 each |
| Fedora private nested Weston GTK Wayland dashboard example | Ctrl-click First off, clear Folder field, Select returns current parent | 1/1 |

The new X11 scenario passed in 25.1 seconds; native Wayland passed in 32.5 seconds. The earlier retained-name X11
scenario passed in 24.7 seconds. The two pointer calibrations use the existing bounded wait plus the explicit
12-tick same-row separation; subsequent native entry editing and its observed empty state remain within that bound.
The shared pointer helper is unchanged. Test-only analyzer findings were fixed in code without new suppressions;
the native scenarios passed on their first execution.

The Wayland fixture checks the native GDK Wayland backend and uses the owned, authenticated nested Weston seat.
XTest host events are translated to Wayland pointer and keyboard input. This is synthetic input, not physical
hardware or ordinary KDE-seat verification. Repeat using the isolated XDG setup in [the guide](README.md), or the
private nested Weston recipe in [keyboard multi-selection verification](MultiselectVerification.md), replacing its
scenario variable with `RPF_FOLDER_CLEARED_NAME_TESTS=1`.

The Windows example observes an empty field and no highlighted row, but the desktop tool could not independently
read the raw Shell selection. Its tested toggle is Ctrl+Space, so it does not prove Windows Ctrl-click behavior.
The Fedora example uses synthetic Ctrl-click and keyboard clearing in the native Wayland chooser. A separate direct
application repeat captured pointer, Ctrl+A and Backspace protocol events; the passing TUnit run retained no direct
protocol trace. Windows uses a fresh compiler with local framework packages, while Fedora overlays source-built
`85da41996` framework assemblies on local package dependencies. These are mixed/package example checks, not full
current-source package validation.

Receipts: `C:/Temp/rpf-cleared-name-build.log`, `C:/Temp/rpf-cleared-name-x11-results`,
`C:/Temp/rpf-cleared-name-wayland-results`, `C:/Temp/rpf-cleared-name-windows-managed`,
`C:/Temp/rpf-cleared-name-fedora-managed`, `C:/Temp/rpf-empty-selection-x11-results`,
`C:/Temp/rpf-folder-cleared-wpf-final`, `C:/Temp/rpf-folder-cleared-rpf-final`, and
`C:/Temp/rpf-wayland-dashboard-cleared-tunit`. The supplemental direct-app trace is
`C:/Temp/rpf-wayland-dashboard-batch/wayland-protocol.log`.

Mtpunittestmcp inspected the Windows managed report: `OpenFolderDialog` has 22/61 executable lines and 15/40 branches
covered. The managed cases do not enter GTK and no native coverage was collected. Other edit/selection timing,
ordinary compositor input, physical hardware, native macOS and full-framework Native AOT remain unverified.
