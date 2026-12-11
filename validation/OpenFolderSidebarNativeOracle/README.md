# WPF native folder sidebar observation

This opt-in Windows fixture opens a real WPF 11 `OpenFolderDialog` with three
uniquely named directories in Zulu, Alpha, Mike and the reverse insertion order. It identifies
its own chooser by exact title and process ID, resizes that chooser, brings the
last row into view, and records the UI Automation tree and row coordinates in
`%TEMP%/rpf-sidebar-<run-id>/observation.log`. It closes only its own chooser;
the empty directories and observation log are retained for inspection. A timed
watchdog requests closure if the observation stalls.

Build with the .NET 11 SDK and run the resulting test assembly with
`RPF_FOLDER_SIDEBAR_ORACLE=1` in an interactive Windows session. Without that
environment variable the test skips. A passing test means three distinct,
visible and aligned rows were sampled, not that any particular ordering was
asserted.

The fixture also prepares forward and reverse sequences interleaving two
literal paths with the Roaming and Local application-data known-folder IDs.
It uses the resolved filesystem basenames only as candidate UI Automation
names. Those names may be localized, duplicated, or refer to existing Shell
entries, so even a complete candidate match reports `INCONCLUSIVE` until Shell
item identity and row attribution are independently established. The current
observer has no external process deadline for a stalled UI Automation provider;
its internal watchdog only requests that its own chooser close. The mixed
interactive cases have not been run. The two non-interactive tests covering
candidate-name ambiguity and the explicit identity limitation passed on Windows
on 6 December 2026; their Cobertura report did not contain the fixture class.

The observer now rejects overlapping rows and rows extending vertically beyond
the chooser. A non-interactive TUnit test covers those checks and a valid
adjacent-row case. A process-supervision experiment was removed after review:
its waits did not cover startup or the synchronous tree-termination call, and
root exit did not establish that descendants had exited. A future runner needs
verified containment and an external deadline before interactive use.
The repository review found no reusable Windows Job Object implementation. A
candidate runner would need to assign the child to a private job before it can
run, handle assignment failures, and verify termination of job members. Even
creating a suspended child before assignment leaves a supervisor-crash window;
atomic job assignment at process creation needs separate verification.

For known-folder evidence, compare a no-custom-place baseline with mixed and
literal-only controls, retaining the navigation tree and coordinates. Resolving
and comparing the Shell item after activation can establish a destination, but
does not alone prove that a row originated from `AddPlace`: an existing Shell
row may target the same item. If attribution remains ambiguous, the observation
must remain inconclusive.

On 2026-11-29, two initial runs on this Windows machine observed Zulu, Alpha,
Mike in insertion order. A subsequent two-case run observed both Zulu, Alpha,
Mike and Mike, Alpha, Zulu in their respective insertion orders, after scrolling
the last row into view. All four cases passed; the initial smaller-window observation was inconclusive because the
last row was offscreen. This is evidence for these three existing directories
and this Windows configuration only. It does not establish GTK or macOS visual
parity, nor does it cover other Shell configurations or place kinds.

The same project also contains a non-interactive safe-name oracle. On 29 November
2026, eight WPF 11 cases passed for caller-assigned Windows drive, UNC, relative,
and mixed-separator paths. This verifies lexical safe-name projection only; it
does not establish how Unix filenames containing literal backslashes should be
projected. RPF's GTK escaped-name test now checks that case during `FolderOk`
and after acceptance. On 6 December 2026 it passed against a fresh source build
on Fedora 45, once under isolated X11 and once under nested Weston Wayland.
Those runs exercise programmatic GTK selection and entry editing, not physical
input or Windows visual parity.

A subsequent shared nine-case managed fixture passed against WPF 11 on Windows
and against the same previously built RPF framework assembly on Windows and
Fedora 45. It checks Windows path forms and Unix literal-backslash components;
the Unix expectations deliberately follow the host filesystem's path rules.
For example, Windows WPF returns `leaf` for `root\leaf`, while RPF on Fedora
returns `root\leaf`. This observable difference remains a parity question:
Unix also permits the backslash as a literal filename character.
The RPF PresentationFramework SHA-256 was
`04254ec1d90df3b1e38f2cad715ded0095b9ef3ecd71adb8692454582b8d2d8c`.
The RPF dependencies were reused, rather than freshly built, and the Fedora
test did not open a native chooser. This characterizes the tested inputs; it
does not establish general cross-platform path or native-panel parity.
