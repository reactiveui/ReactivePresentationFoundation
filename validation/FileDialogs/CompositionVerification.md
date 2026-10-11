# GTK folder dialog response ownership

Folder dialogs embed a `GtkFileChooserWidget` in an RPF-owned `GtkDialog`. File-open and save dialogs continue using
`GtkFileChooserDialog`. Chooser APIs and signals target the child; modality, parent ownership, responses and native
input remain attached to the top-level dialog. RPF validates accepted paths before publishing `FolderOk` and applies
the captured recent-history option only after acceptance.

This replaces the previously observed GTK 3.24.52 stock-response history leak. The GTK
[response handler](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkfilechooserdialog.c) previously reached the chooser's
private acceptance path before RPF could veto it. Composition uses public GTK widget/dialog APIs and avoids blocking
GTK's private handlers or changing the process-global recent-files preference.

## Verification on 12 November 2026

The focused fixture and source dependencies were built in Release for `net11.0` on Windows with zero warnings/errors.
The build used isolated artifacts at `C:/Temp/rpf-folder-composition-build`, bounded MSBuild parallelism and the reviewed
10.0.13 `System.Windows.Extensions` input override documented by the managed-contract fixture. Fixture-only rebuilds
after test-helper corrections reused those freshly compiled source dependencies.

Windows .NET 11 ran `OpenFolderDialogTests`: **5 passed, zero skips**. The same **5 tests passed without skips** on
Fedora 45 WSL using copies of the portable Windows output and the installed .NET 11 RC3 runtime, after changing only
the copied runtime configuration. This is native
Linux runtime execution, not a separate Fedora source compilation or stable .NET 11 verification.

The following isolated native scenarios passed with zero skips:

| Fedora display | Scenario | TUnit result |
|---|---|---:|
| X11/Xvfb | Recent responses: 18 chooser presentations across Select, RPF name-entry Return, GTK location-entry Return, synthetic stock accept, synthetic file activation and Cancel | 1/1 |
| X11/Xvfb | Default native suite, including open/save, folder names, navigation, row activation, stale selection, root acceptance, hidden preference, callback failures and history completion | 1/1 |
| X11/Xvfb | Custom-place preparation and cancellation | 1/1 |
| X11/Xvfb | Cancelled capacity boundary during outer and nested native choosers | 1/1 |
| Private KWin Wayland | Rooted-tree navigation, refresh, replacement, hidden entries and cancellation suite | 1/1 |
| Private KWin Wayland | Positive capacity flush with outer and nested choosers | 1/1 |

The response scenario asserts exact returned paths, event counts and independent XBEL application-registration counts
with recent history enabled, disabled and vetoed. GTK location-entry Return first replaces a proven different native
selection; the old path must not be registered. Return is delivered through XTest to the focused native entry. The
stock response and `file-activated` cases are synthetic signal tests. Existing GTK row activation checks navigation
before explicit Select; it is not a physical double-click or file-list keyboard test.

Receipts are under `C:/Temp/rpf-folder-composition-*-results`. Native scenarios use the existing
`NativeOpenAndSaveOperateCorrectly` TUnit entry point and opt-in variables in the [fixture guide](README.md). Private
Wayland sessions use `validation/RunLinuxSession.sh` with `GDK_BACKEND=wayland` and no `DISPLAY`. Each native process
requires fresh empty `rpf-dialog-test-*` data/state directories directly under its `Path.GetTempPath()`, distinct
configuration/cache directories and disabled .NET/MTP telemetry.

Exploratory runs are not counted as passes: two first launches skipped the isolation guard; a later launch failed
because WSL's temporary binary directory had disappeared. Initial regression attempts failed because test helpers
still passed the top-level dialog to chooser APIs and manually constructed tree/entry callbacks. Those helpers were
corrected to resolve the embedded chooser, then the final suites above passed. Product and test analyzer findings were
fixed in code without new suppressions.

The Windows managed coverage report, inspected with Mtpunittestmcp, covers 22/61 `OpenFolderDialog` lines and 15/40
branches. It covers zero GTK lines because the managed Windows cases do not enter GTK; no native patch-coverage claim
is made. A raw composition probe mapped at 681 by 318 under Xvfb; that minimum-size observation does not establish
visual or accessibility parity. Arbitrary keyboard/mouse paths, physical file-list Return, full framework Native AOT,
and native macOS remain unverified. The inventory entry remains partial.

The later [file-list input verification](FileListInputVerification.md) exercises XTest Return and double-click
navigation on the native file list. It narrows the input limitation above for those server-injected X11 paths;
it does not establish physical hardware, arbitrary input, multi-selection or Wayland file-list behavior.
