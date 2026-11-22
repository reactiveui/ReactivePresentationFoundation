# Folder file-list mouse multi-selection

The `RPF_FOLDER_MOUSE_MULTISELECT_TESTS=1` scenario opens eight real GTK folder choosers with `Multiselect=true`.
Each contains three child folders with spaces, Unicode and a literal percent character. The test sends a pointer
click to the first row, verifies GTK focus and the native selection, then holds Ctrl while clicking the third row
for a discontiguous selection or Shift while clicking it for a three-row range. It derives row coordinates from
GTK's name column and sends XTest pointer and button events; no GTK selection API replaces the clicks.

The test proves exact selected membership and that no `FolderOk` event or navigation occurred before explicit
Select or Cancel. Both selection modes cover recent history enabled, disabled, event veto and cancellation. The
assertions check tentative event values, final folder membership, rollback to the previous name, event count and
independent XBEL registration counts, including absence of unselected folders and the parent.

The exercised implementation passed these cases without a production source change. This is verification of a
previously untested path, not completion of the OpenFolderDialog inventory entry.

## Verification on 12 November 2026

The focused Release `net11.0` fixture compiled on Windows with zero warnings/errors. It reused source-built production
assemblies at `C:/Temp/rpf-folder-composition-build` from `85da41996`, whose production sources were unchanged. Fedora
45 WSL ran copied portable test binaries with only the copied runtime configuration changed to the installed .NET
11 RC3 runtime. This is fixture-only compilation and Linux runtime execution, not a fresh full Fedora source build.

| Host and input | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed tests | 5/5, zero skips |
| Fedora Xvfb/X11, GTK 3.24.52 | Eight native Ctrl-click/Shift-click transactions | 1/1, zero skips |
| Fedora private nested Weston, native GTK Wayland | Same eight pointer transactions through the compositor seat | 1/1, zero skips |
| Windows genuine WPF dashboard | Click first row, Ctrl+A, Select returns both folders | 1/1 |
| Windows RPF-hosted Shell dashboard | Same exact two-folder result | 1/1 |
| Fedora private nested Weston, native GTK Wayland dashboard | Ctrl-click selection and exact two-folder result | 1/1 |

The X11 test passed in 43.9 seconds. Test-only analyzer findings in the new mouse helpers and shared Wayland pointer
helper were fixed in code without suppressions before that run. No X11 native runtime assertion was removed or
weakened to obtain the pass.

The native Wayland run passed in 58.3 seconds. It uses the owned, authenticated nested Weston setup documented in
[keyboard multi-selection verification](MultiselectVerification.md), replacing that scenario's opt-in variable with
`RPF_FOLDER_MOUSE_MULTISELECT_TESTS=1`. The helper moves the pointer in the private Xvfb host; Weston delivers native
Wayland pointer events. Because Wayland does not expose a global client position, the helper calibrates against the
pointer coordinates observed by GTK. It translates the pointer's window-relative coordinates through the effective
GDK parents to the chooser's top-level window, verifies that ancestry, and clicks only after the translated
coordinate matches the row target. Ctrl and Shift are delivered through the same seat.
The fixture's exact native selected membership and final transaction assertions witness successful delivery.

For the focused native test use the isolated XDG recipe in the [fixture guide](README.md), enabling
`RPF_FILE_DIALOG_NATIVE_TESTS=1` and `RPF_FOLDER_MOUSE_MULTISELECT_TESTS=1` in a separate process. The pointer coordinates
come from GTK template and geometry APIs, making this fixture specific to the tested GTK implementation.

The Windows example checks use CodexComputerRun on real Shell dialogs. The attempted modifier-held mouse action
did not establish Ctrl-click selection, so these Windows results cover click followed by keyboard Ctrl+A and do
not claim the same mouse gesture as the X11 test. The Fedora dashboard used an isolated source-built `85da41996`
framework overlay with local package dependencies. Its native Wayland chooser received synthetic Ctrl-click input
through the nested compositor; a repeat recorded Wayland pointer enter/button and Ctrl-key protocol events. This is
a documented mixed-runtime application check, not complete current-source package validation or hardware input.

Receipts are `C:/Temp/rpf-mouse-multi-build.log`, `C:/Temp/rpf-mouse-multi-native-results`,
`C:/Temp/rpf-mouse-final-windows-managed`, and `C:/Temp/rpf-mouse-multi-fedora-managed`.
Example receipts are `C:/Temp/rpf-mouse-wpf-results`, `C:/Temp/rpf-mouse-rpf-results`,
`C:/Temp/rpf-wayland-mouse-sample`, and `C:/Temp/rpf-wayland-mouse-sample2/wayland-protocol.log`.
The final independently reviewed nested native fixture receipt is `C:/Temp/rpf-wayland-mouse-translated-results`.

An exploratory nested native run failed because the pointer witness incorrectly treated a null child returned by
`gdk_window_get_device_position` as invalid coordinates. GTK's independent under-pointer window and ancestry check
had already established the chooser. The final witness uses the coordinates of the actual pointer window and
explicitly translates them through its effective GDK parents to the top-level chooser. A separate protocol trace
showed Wayland pointer enter/motion delivery during diagnosis. The final translated-coordinate run passed after
independent review and retains the hierarchy, target-coordinate, selection, event and history checks. This corrected
test infrastructure, not a demonstrated product defect.

Mtpunittestmcp inspected the Windows managed Cobertura report: `OpenFolderDialog` has 22/61 executable lines and
15/40 branches covered. These cases do not enter GTK. The native run collected no coverage, so no native patch
coverage is claimed. This server-injected input is not physical hardware. Other gestures, last-row deselection,
touch, ordinary KDE input, native macOS and full-framework Native AOT remain unverified.

Subsequent [Ctrl-click deselection verification](DeselectionVerification.md) covers removal of either endpoint
from a two-row selection, including removal of the remaining row; other toggle sequences remain open.
