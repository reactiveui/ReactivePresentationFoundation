# Folder file-list Ctrl-click deselection

The `RPF_FOLDER_CTRL_DESELECT_TESTS=1` scenario opens sixteen real GTK folder choosers with three child folders.
It clicks the first or last row, Ctrl-clicks the opposite endpoint to select both, then Ctrl-clicks the original
row off. Each native selection is observed before advancing. The clicks alternate between rows so the test does
not conflate deselection with a same-row double-click. No GTK selection API substitutes for pointer input.

The test verifies focus, the exact two-row selection and exact remaining row, no navigation or early `FolderOk`,
then explicit Select or Cancel. Both removal directions cover recent history enabled, disabled, vetoed and
cancelled. The callback and final public snapshots must contain only the retained folder, or restore the original
name after veto/cancellation. Independent XBEL checks ensure removed, unselected and parent paths are never recorded.

The existing implementation passed these cases. No product mismatch was demonstrated and no framework implementation
changed. The OpenFolderDialog inventory entry remains partial.

On Fedora 45, the scenario also passed with both removal orders extended from two selected rows to none, with
recent history enabled or disabled, event veto, and cancellation. It verifies the raw empty tree selection, the
retained final name, the `FolderOk` and public results, and recent history under isolated X11 and nested Weston
Wayland. Input was synthetic; Windows runtime and visual parity were not verified.

## Verification on 12 November 2026

The focused Release `net11.0` fixture built on Windows with zero warnings/errors. Production dependencies were
reused from the unchanged source-built `85da41996` assemblies in `C:/Temp/rpf-folder-composition-build`; this was
a fixture-only rebuild, not a fresh full-framework build. Fedora 45 WSL ran copies of the portable fixture with
only the copied runtime configuration changed to the installed .NET 11 RC3 runtime.

| Host and input | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed cases | 5/5, zero skips |
| Fedora Xvfb/X11, GTK 3.24.52 | Eight native Ctrl-click deselection transactions | 1/1, zero skips |
| Fedora private nested Weston, native GTK Wayland | Same eight pointer transactions | 1/1, zero skips |
| Windows genuine WPF and RPF-hosted Shell dashboard examples | Ctrl+A then Ctrl+Space removes the third folder, returning exactly First and Second | 1/1 each |
| Fedora private nested Weston GTK Wayland dashboard example | Ctrl-click selects three folders then removes Third, returning exactly First and Second | 1/1 |

The X11 native scenario passed in 44.4 seconds; native Wayland passed in 65.9 seconds. Both use existing GTK-derived
row targets and native input witnesses. Nested Weston receives synthetic XTest host events and delivers them to
the GTK Wayland seat; the pointer helper verifies and translates GDK coordinates before clicking. This does not
establish physical hardware, ordinary KDE-seat behavior or arbitrary compositor behavior.

The deselection scenario uses three separately calibrated pointer gestures instead of the previous two. Its per-dialog
tick bound is `MaximumTicks * 3 / 2` (300 ticks at 50 ms), derived from that additional calibration; the existing shared
pointer helper and its 200-tick scenarios are unchanged. Stage, focus, current folder and selected paths are reported
before the bound expires. No runtime failure was hidden by this bound: both native runs passed on their first execution.
Initial fixture build failures were analyzer-only and were corrected in code without suppressions.

Windows example Ctrl-held mouse input was not reliably available through the desktop automation tool. The observed
WPF/RPF results therefore use keyboard Ctrl+Space deselection and do not claim the same pointer gesture as the native
GTK tests. The RPF example uses a fresh compiler with local packaged framework dependencies. The Fedora example uses
source-built `85da41996` framework assemblies over local packaged dependencies; its synthetic pointer input runs under
private Weston. This is mixed-runtime verification, not full current-source package validation. No Wayland protocol
trace was retained for this example run.

Repeat the native fixture with the isolated XDG setup in [the guide](README.md). For native Wayland use the private
nested Weston recipe in [keyboard multi-selection verification](MultiselectVerification.md), replacing the keyboard
scenario variable with `RPF_FOLDER_CTRL_DESELECT_TESTS=1`.

Receipts: `C:/Temp/rpf-deselection-build.log`, `C:/Temp/rpf-deselection-x11-results`,
`C:/Temp/rpf-deselection-wayland-results`, `C:/Temp/rpf-deselection-windows-managed`,
`C:/Temp/rpf-deselection-fedora-managed`, `C:/Temp/rpf-folder-deselect-wpf`,
`C:/Temp/rpf-folder-deselect-rpf`, and `C:/Temp/rpf-wayland-dashboard-deselect`.

Mtpunittestmcp inspected Windows managed coverage: `OpenFolderDialog` has 22/61 lines and 15/40 branches covered.
These managed cases do not enter GTK. Native coverage was not collected, so no native patch-coverage claim is made.
Final-row removal now has [separate raw empty-selection verification](EmptySelectionVerification.md). Other toggle
sequences, touch, native macOS and full-framework Native AOT remain unverified.
