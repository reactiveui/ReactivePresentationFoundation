# Folder file-list multi-selection

The `RPF_FOLDER_FILE_LIST_MULTISELECT_TESTS=1` scenario opens eight real GTK folder choosers with `Multiselect=true`.
Each contains three child directories, including spaces, Unicode and a literal percent character. It verifies GTK
tree focus, sends Home followed by Ctrl+Space to select the cursor row, then either Shift+Down to select the first two
rows or Ctrl+A to select all three. No GTK selection API substitutes for these keyboard transitions.

After proving the selected membership and that no `FolderOk` event has occurred, the test uses Select or Cancel.
It checks the exact returned folder membership, the event's tentative selection, veto rollback to the prior name,
event counts and independent XBEL application-registration counts. Range and select-all each cover recent history
enabled, disabled, vetoed and cancelled. Unselected children and the parent must never enter history.

The exercised implementation already passed these cases. No framework mismatch was demonstrated and no production
dialog implementation changed in this batch. This verifies a previously untested path rather than completing the
OpenFolderDialog inventory entry.

## Verification on 12 November 2026

The focused Release `net11.0` fixture compiled on Windows with zero warnings/errors. It reused the current source-built
production assemblies at `C:/Temp/rpf-folder-composition-build` from `85da41996`; production sources were unchanged.
Fedora 45 WSL ran copies of the portable fixture with only its copied runtime configuration changed to the installed
.NET 11 RC3 runtime. This is fixture-only compilation and Linux runtime testing, not a complete fresh Fedora framework
build or current-source packaged application.

| Host and input | Check | TUnit result |
|---|---|---:|
| Windows .NET 11 | Managed `OpenFolderDialogTests` | 5/5, zero skips |
| Fedora 45 WSL .NET 11 RC3 | Same managed tests | 5/5, zero skips |
| Fedora Xvfb/X11, GTK 3.24.52 | Eight native keyboard multi-selection transactions | 1/1, zero skips |
| Fedora private nested Weston, native GTK Wayland | Same eight keyboard transactions through the compositor seat | 1/1, zero skips |
| Windows genuine WPF dashboard | File-list Ctrl+A and Select returns both folders | 1/1 |
| Windows RPF-hosted Shell dashboard | Same multi-selection result | 1/1 |
| Fedora private KWin/Wayland dashboard | Programmatic GTK tree select-all and synthetic acceptance returns both folders | 1/1 |

The Windows examples use CodexComputerRun input on the actual Shell chooser. Their TUnit assertion checks the exact
two selected paths. The RPF example uses the freshly built STA compiler with local framework packages. The Fedora
example uses source-built `85da41996` framework DLLs over local packaged dependencies, and its selection/acceptance are
programmatic GTK operations. It therefore does not establish native keyboard input by itself.

The separate nested Weston test supplies a Wayland keyboard seat: XTest keys enter an owned, authenticated Xvfb
display, target the verified Weston host window, and Weston delivers Wayland input to the active GTK dialog. The
helper verifies that GTK uses a native GDK Wayland display. This tests native Wayland keyboard delivery, not XWayland,
physical hardware, mouse gestures, touch, or an ordinary KDE session. The host and seat are test infrastructure.

To repeat the nested Weston test on Linux, install Weston with its X11 backend, Xvfb, `xauth`, GTK 3, and the
XTest library. Build the runner before creating fresh XDG directories so the .NET file-app cache cannot populate
the test's recent-history directory. Set `fixture` to the built portable `FocusedTests.dll` for the installed runtime.

```bash
runner=$(mktemp -d "${TMPDIR:-/tmp}/rpf-weston-runner-XXXXXX")
dotnet build tools/RunUnderWeston.cs -p:MinVerVersionOverride=0.1.0 -o "$runner"
data=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-test-XXXXXX")
state=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-test-XXXXXX")
config=$(mktemp -d "${TMPDIR:-/tmp}/rpf-wayland-config-XXXXXX")
cache=$(mktemp -d "${TMPDIR:-/tmp}/rpf-wayland-cache-XXXXXX")
env RPF_WESTON_NESTED_X11=1 GDK_BACKEND=wayland GSETTINGS_BACKEND=memory \
  RPF_FILE_DIALOG_NATIVE_TESTS=1 RPF_FOLDER_FILE_LIST_MULTISELECT_TESTS=1 \
  DOTNET_CLI_TELEMETRY_OPTOUT=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1 \
  XDG_DATA_HOME="$data" XDG_STATE_HOME="$state" XDG_CONFIG_HOME="$config" XDG_CACHE_HOME="$cache" \
  dotnet "$runner/RunUnderWeston.dll" dotnet "$fixture" \
  --treenode-filter '/*/*/FileDialogNativeTests/NativeOpenAndSaveOperateCorrectly' --report-trx
```

The runner starts and stops its own Xvfb and Weston processes, uses a random private Xauthority cookie, and overrides
`DISPLAY` for its children. The input helper rejects a non-Wayland GTK display, inactive dialog, unexpected Xvfb
window, or missing private runner state. Check that the test ran with zero skips; a skipped isolation guard is not a pass.

Exploratory X11 runs failed before the final pass: Home alone moves the cursor without selecting a row in multiple
selection mode, and plain Space activates the directory rather than toggling it. The final test uses Ctrl+Space,
proves the current parent and selected first row before extending selection, and retains the exact result/history
assertions. No timeout was increased and no acceptance assertion was weakened.

Receipts are under `C:/Temp/rpf-multiselect-native-results`, `C:/Temp/rpf-multiselect-windows-managed`,
`C:/Temp/rpf-multiselect-fedora-managed`, `C:/Temp/rpf-nested-multi-results`,
`C:/Temp/rpf-folder-multi-wpf-final`, `C:/Temp/rpf-folder-multi-rpf-final`, and
`/home/rpf/rpf-folder-multi-synthetic-results4` in Fedora. Earlier failed native receipts were overwritten by the final
run at their result path; their diagnoses are recorded above rather than counted as passes.

Mtpunittestmcp inspected the Windows managed Cobertura report: `OpenFolderDialog` has 22/61 executable lines and
15/40 branches covered. These managed cases do not enter GTK. The native runs did not collect coverage, so no native
or patch-coverage claim is made. macOS, full framework Native AOT and complete dialog parity remain unverified.

Subsequent [mouse multi-selection verification](MouseMultiselectVerification.md) covers Ctrl-click and Shift-click
on X11 and the same private nested Weston Wayland seat, with its own pointer-delivery witnesses and limits.
