# GTK dialog and dispatcher shutdown validation

On 26 November 2026, WPF 11.0.0 native oracles established different outcomes
for a folder chooser depending on its owner and dispatcher loop. The [direct
call observations](Wpf/OpenFolderActiveShutdownOracle.observations.md),
[Application.Run observations](Wpf/OpenFolderApplicationRunShutdownOracle.observations.md),
and [window retirement observations](Wpf/WindowShutdownOrderingOracle.observations.md)
record the tested ordering and their limits. WPF acceptance after shutdown was
not verified.

The Linux implementation uses a session-local caller channel to retain dialog
callbacks and cleanup after dispatcher completion. Dispatcher-only window
retirement is separated from explicit application shutdown, and internal
cleanup continues when a notification fails. The prior Fedora baseline failed
both direct owned and ownerless native cases on each backend because the active
dialog prevented dispatcher shutdown.

Windows x64 .NET 11.0.0 builds passed without warnings or errors. Focused
presentation groups passed 173 tests with one symbolic-link privilege skip;
the GTK service validation suite passed 70 with one Linux-native-only skip.
These runs include application, host retirement, automation failure, forced
close, dialog ownership, callback migration, and exception aggregation checks.
After the final native test-driver edits, the Windows test project rebuilt
without warnings or errors and ApplicationSessionTests passed 9 of 9. The WPF
window oracle passed three cases.
Compiled framework and test copies were compared by hash and source/PDB
checksums matched. Test results use `retirement-*-windows.trx` in the test
output directories; current-source application results are under
`C:/Temp/rpf-session-prepared-windows`.

Fedora 45 WSL2 .NET 11.0.0 fresh builds passed without warnings or errors;
source/PDB checksums and framework dependency hashes matched. Twenty-six
managed lifecycle, owner-cancellation and automation tests passed; the GTK
executor suite passed 70 with one explicitly disabled native-only test. On
isolated X11 and headless Weston Wayland, ten shutdown cases and four
post-shutdown acceptance/veto cases passed on each backend with no skips. The
full X11 open/save scenario also passed. The GTK acceptance cases verify RPF
liveness, caller affinity and history; they are not a WPF acceptance comparison.

A prior broad Wayland run timed out at 180 seconds without a test result. A
later traced run failed its folder callback-count assertion. The original
driver sent Accept on every timer tick: an instrumented repeat reproduced two
submissions, two native responses and two callbacks; a single submission
produced one of each and preserved the result and rollback assertions. The
same repeated-input behavior was reproduced in the folder veto driver on both
backends; a single submission produced one response and one callback on each.
The focused veto checks retained the cancellation, result and rollback checks.
The first broad single-submit runs then timed out in folder navigation on both
backends. A focused comparison showed that setting the selected folder initiated
asynchronous navigation: immediate submission timed out after one native
response, while waiting for a subsequent GTK turn passed the original path and
navigation assertions on both backends. The complete open/save scenario passed
on X11 and Wayland with the prepared single submission and no skipped tests.
The final broad logs are `/home/rpf/gtk-resume-prepared-20261126-134827-x11.log`
and `/home/rpf/gtk-resume-prepared-20261126-134827-wayland.log`.
The original timeout and failure remain recorded in
`/home/rpf/gtk-retirement-final-wayland-broader.log` and
`/home/rpf/gtk-retirement-wayland-broad-diagnostic.log`. Focused results and
native run logs are under `/home/rpf/gtk-retirement-final-*` and
`/home/rpf/gtk-retirement-wayland-folder-failure-*`.

These checks do not establish physical input, native macOS behavior, GTK
owner-window pixel rendering, or full visual and WPF parity. The Wayland tests
used a headless compositor and emitted GTK seat criticals; no physical seat
behavior was verified. The OpenFolderDialog inventory entry remains open.
