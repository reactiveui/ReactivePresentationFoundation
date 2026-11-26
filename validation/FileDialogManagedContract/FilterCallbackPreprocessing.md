# File callback preprocessing after a filter change

The [WPF 11 callback oracle](../OpenFolderManagedContract/Wpf/FileFilterChange.observations.md)
simulates a Shell-reported filter index 2 after the managed two-pair filter has
been shortened to one pair. With validation enabled, WPF returns callback
success, invokes no `FileOk` handler, restores the prior names and index, and
retains the changed filter. Validation-disabled, success, veto and throwing
handler controls establish separate outcomes. All ten new WPF cases and the
full 89-case callback fixture passed on Windows.

Before the RPF fix, the corresponding Fedora managed test failed for both
open and save dialogs because the preprocessing exception escaped. Eight
controls passed. The failed baseline and matching source/PDB evidence are in
`/home/rpf/gtk-preprocessing-baseline-20261126`.

RPF now treats managed preprocessing failures at the native callback boundary
like handler failures: it restores the tentative selection and returns the
observed WPF callback result. The direct managed transaction still propagates
its exception. Failures from GTK confirmation or message exchanges are retained
and rethrown after rollback, preserving their exception and cancellation-token
identity for session handling.

Windows .NET 11 source builds passed without warnings or errors. Focused tests
passed for preprocessing (10), worker and cancellation behavior (9), existing
native rollback (2), direct rollback (1), and bridge aggregation (3), all
without skips. Source/PDB checks and producer/runtime framework hashes matched.
Evidence is under `C:/Temp/rpf-preprocessing-win`.

On Fedora 45 WSL2, the fresh source build passed with zero warnings or errors.
The ten focused managed preprocessing cases and nine worker/cancellation
cases passed without skips. Eight native cases passed on each of GTK X11 and
headless Wayland: open and save, with and without a managed test owner, and
with validation enabled or disabled. Each changed the managed filter while
the real chooser was visible, retained the native second filter, and sent one
Accept response. Assertions cover the result, callback count and affinity,
and selection/index state. The owner is a lifecycle-only test host; native
window parentage was not established. This is a native state-divergence test,
not an interception of GTK's filter getter.

The first native attempts failed before the scenario: an X11 display could not
start through the WSLg socket path, and a subsequent application-owning test
host shut down the dispatcher before the asynchronous fixture finished. Those
logs and the later isolated-display/test-host runs are retained under
`/home/rpf/gtk-preprocessing-current-20261126`. This does not establish full
showcase UI interaction, physical input, macOS behavior or visual parity.
