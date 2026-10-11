# Final-row folder deselection

The `RPF_FOLDER_EMPTY_SELECTION_TESTS=1` scenario clicks a native GTK folder row, proves its raw tree selection count
is one, then Ctrl-clicks the same row off. It waits beyond the ordinary double-click interval before the second
click. The raw GTK tree selection must become zero before the test submits the chooser; the chooser's filename API
is observed separately because GTK may expose the current folder as a placeholder even with no selected rows.

The visible folder-name entry retains the child's name. Explicit Select accepts that retained child, rather than
returning an empty public result or the current directory. Four chooser presentations cover recent history enabled,
disabled, event veto and cancellation. The test checks exact native and entry observations, `FolderOk` snapshots,
final results, veto/cancel rollback and independent XBEL registration counts. Unselected children and the parent
must not enter recent history. No GTK selection API substitutes for the pointer input.

The existing implementation passed these cases without a production source change. Deselecting all rows and
clearing the editable folder name are different actions. The OpenFolderDialog inventory entry remains partial.

## Verification on 12 November 2026

The focused Release `net11.0` fixture built on Windows with zero warnings/errors. It reused unchanged source-built
production assemblies from `85da41996` in `C:/Temp/rpf-folder-composition-build`; this was fixture-only compilation,
not a fresh full-framework build. Fedora 45 WSL executed copied portable output, changing only the copied runtime
configuration to its installed .NET 11 RC3 runtime.

| Host and input | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed cases | 5/5, zero skips |
| Fedora Xvfb/X11, GTK 3.24.52 | Four final-row Ctrl-click transactions | 1/1, zero skips |
| Fedora private nested Weston, native GTK Wayland | Same four pointer transactions | 1/1, zero skips |
| Windows genuine WPF and RPF-hosted Shell dashboard examples | Click First, Ctrl+Space, Select retains First | 1/1 each |
| Fedora private nested Weston GTK Wayland dashboard example | Ctrl-click final row off, Select retains First | 1/1 |

The X11 test passed in 23.5 seconds; native Wayland passed in 31.0 seconds. The native tests prove the raw one-to-zero
GTK selection transition independently from the retained name and current-folder placeholder. Wayland uses the
existing authenticated nested Weston runner and translated GDK pointer witnesses; server-injected XTest host input
is delivered through the native GTK Wayland seat. This does not establish physical hardware or ordinary KDE input.

The same-row toggle has an explicit 12-tick separation (600 ms at the fixture's 50 ms interval). Its bounded dialog
wait is `MaximumTicks + EmptyToggleDelayTicks`, accounting for that delay in addition to the existing two-calibration
bound. Stage and selection diagnostics remain active. Initial build failures were analyzer-only and were corrected
without suppressions. An initial X11 TUnit run passed but its external Bash wrapper then failed on a trailing CR;
an initial Wayland wrapper rejected a CR-suffixed argument before tests ran. The wrappers were normalized to LF and
the final runs above both exited successfully. No native assertion was removed or weakened.

The Windows examples retained First in the folder-name field and returned it after Ctrl+Space. The desktop tool did
not independently prove an empty raw Shell selection, and these results do not claim Windows Ctrl-click input.
The Fedora example visibly toggled the final row off, retained First, and passed an exact First result assertion;
the focused native fixture supplies the stronger raw selected-row-count witness. Example runtime provenance is a
fresh compiler plus local framework packages on Windows, and source-built `85da41996` framework assemblies over
local package dependencies on Fedora. These are scoped mixed/package checks, not full current-source packaging.

Repeat the native fixture with the isolated XDG setup in [the guide](README.md), setting
`RPF_FOLDER_EMPTY_SELECTION_TESTS=1`. For Wayland use the private nested Weston recipe in
[keyboard multi-selection verification](MultiselectVerification.md), replacing its scenario variable with this one.

Receipts are `C:/Temp/rpf-empty-selection-build.log`, `C:/Temp/rpf-empty-selection-x11-results`,
`C:/Temp/rpf-empty-selection-wayland-results`, `C:/Temp/rpf-empty-selection-windows-managed`,
`C:/Temp/rpf-empty-selection-fedora-managed`, `C:/Temp/rpf-folder-toggle-wpf-final`,
`C:/Temp/rpf-folder-toggle-rpf-final`, and `C:/Temp/rpf-wayland-dashboard-toggle`. The managed Windows
Cobertura report was inspected with Mtpunittestmcp: `OpenFolderDialog` has 22/61 executable lines and 15/40 branches
covered. These managed cases do not enter GTK; native coverage was not collected.

Other empty-selection/edit combinations, arbitrary input routes, native macOS and full-framework Native AOT remain
unverified. This batch demonstrates no framework mismatch and makes no full-dialog parity claim.

A later [cleared-name scenario](ClearedNameVerification.md) exercises focused keyboard clearing after this raw empty
selection and verifies current-folder acceptance; it does not change the retained-name result characterized here.
