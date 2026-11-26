# OpenFolderDialog managed contract characterization

[Empty-result and failed-window-query observations](EmptyResults.md) cover nine
additional synthetic folder callback cases, with matching Windows/Fedora RPF tests.

[Null safe-name observations](NullSafeNames.md) compare mixed materialized
selections on WPF and RPF, including defensive copies, without exercising a
native chooser.

The [reentrant Shell enumeration failure observations](EnumerationFailure.md)
extend the callback oracle with nine count, item, parsing-name and filter failure
cases, with matching RPF regressions and Windows/Fedora .NET 11.0.0 provenance.

On 26 November 2026, the synthetic Shell oracle was extended to exercise file
result-read failures and reentrant model mutations. All 61 callback cases passed
against WPF 11 on Windows. The added open and save cases show that a failed
result read retains reentrant name and filter changes; after a successful read,
a veto or throwing handler instead restores the earlier name and the filter
snapshot taken after the read. The related RPF selection and callback fixture
passed 44 cases without skips on Windows and on Fedora 45; both used freshly
compiled presentation assemblies, with the Fedora fixture built from source on
Fedora. Integrated Windows and Fedora runs each passed 48 cases with two
Windows-interactive cases skipped. The synthetic interfaces do not establish real Shell COM lifetime or
interactive retry behavior. The new failure cases cover `GetResults` and
`GetResult`, not failures in individual item enumeration or filter-index calls.

Further synthetic Shell cases on 25 November 2026 compared null names with
configured default and filter extensions, including null elements at the first,
middle and last positions of a selection. The WPF 11 callback oracle passed
47 cases on Windows; 53 corresponding RPF callback and selection tests passed
on Windows and Fedora 45 using .NET 11. Fedora ran portable binaries compiled
on Windows, not a fresh Fedora source build. With name validation enabled, WPF
rolls back a null name before `FileOk` when extension processing is reached;
RPF now follows that behavior. The synthetic interfaces do not verify real
Shell lifetime or native chooser interaction.

On 25 November 2026, the synthetic Shell callback comparison was extended to
cover `GetDisplayName` returning success with a null pointer. WPF preserves a
null selection for folder and save dialogs; an open-file dialog with its default
existence validation restores the previous selection without raising `FileOk`.
The WPF 11 callback oracle passed 33 cases on Windows, and the corresponding
RPF callback regression suite passed 34 cases on Windows and Fedora 45. The
Fedora run used a fresh .NET 11 source build with zero warnings or errors. These
cases use one selected item and empty extension and filter settings; mixed
multi-selection and configured extensions remain unverified. Synthetic Shell
interfaces do not establish native chooser behavior or COM lifetime correctness.

On 25 November 2026, three additional event cases checked a throwing handler,
`Reset` during dispatch, and subscription changes during dispatch. All 16
managed contract cases passed without skips against genuine WPF 11 on Windows,
and against fresh RPF source builds based on `c8450e473` on Windows and Fedora 45
using .NET 11 GA. The builds completed with zero warnings and errors. The event
cases invoke the protected event raiser without showing a native chooser; they do
not establish native acceptance, history, macOS behavior, or visual parity.
Results are in `C:/Temp/rpf-event-mutations-wpf-ga-all-results`,
`C:/Temp/rpf-event-mutations-rpf-ga-results`, and
`C:/Temp/rpf-event-mutations-fedora-source-results`.

A separate Windows-only oracle invokes the genuine WPF 11 file-OK callback
through its COM callable wrapper against synthetic Shell interfaces. Sixteen
combinations of result failure, veto, a reentrant window-query mutation, and a
throwing handler passed. The corresponding RPF transaction tests passed on
Windows and Fedora 45, including the added reentrant veto and exception cases.
This checks callback results and selection rollback without showing a chooser;
the synthetic interfaces share an identity and use inert reference counting, so
the test does not establish real Shell COM ownership or lifetime behavior.

The opt-in `OpenFolderThreadOracleTests` test opens two native ownerless folder dialogs on separate Windows STA threads,
waiting for the first caller to exit before creating the second. On 23 November 2026 it passed against genuine WPF
11.0.0 and a fresh RPF Windows build, with both choosers closed as cancelled. The initial Fedora GTK sequential caller regression failed on the second
caller with a GTK thread-affinity exception; the shared dispatcher integration and current results below supersede that failure. This Windows comparison does not cover acceptance, concurrent callers,
owner windows or visual parity. Enable the interactive test with `RPF_FOLDER_THREAD_ORACLE=1` or the TUnit parameter
`--test-parameter RPF_FOLDER_THREAD_ORACLE=1`, filter to `/*/*/OpenFolderThreadOracleTests/*`, and close both titled
choosers. Results are in `C:/Temp/rpf-thread-oracle-wpf-results` and `C:/Temp/rpf-thread-oracle-rpf-results`.
Mtpunittestmcp reported 3/61 lines and 2/40 branches in `OpenFolderDialog` for the RPF Windows cancellation run;
the test exercises a narrow native path rather than the broader dialog contract.
With the interactive oracle disabled, the remaining 13 managed cases passed on fresh RPF builds on Windows and
Fedora 45 using .NET 11.0.0; the Windows-only oracle was skipped in those ordinary runs.

On 25 November 2026, fresh Release source builds of the focused file-dialog fixture
using SDK 11.0.100 completed on Windows and Fedora 45 with zero warnings and errors.
The Fedora `SequentialFolderDialogsUseDifferentCallerThreads` and
`SequentialFolderAcceptanceUsesEachCallerThread` tests each passed without skips
on isolated X11 and headless Weston Wayland, using .NET 11.0.0. The acceptance
test observes the prefilled native folder-name entry before submitting each chooser,
checks two distinct directories (including Unicode and percent characters),
and checks one `FolderOk` callback on each dialog's caller thread, the callback
selection and the final public result. Each caller exits before the next starts.
These cases use native response automation and ownerless dialogs with recent
history disabled; they do not verify changing the initial selection, physical input, concurrent callers, owner
windows, history, native Windows acceptance, macOS or visual parity. Five existing
`OpenFolderDialogTests` also passed without skips on the fresh Windows build.

Enable the respective focused test with
`RPF_FOLDER_SEQUENTIAL_THREADS_TESTS=1` or
`RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS=1`, filtering to
`/*/*/FileDialogNativeTests/SequentialFolderDialogsUseDifferentCallerThreads` or
`/*/*/FileDialogNativeTests/SequentialFolderAcceptanceUsesEachCallerThread`.
Run each in a fresh process with the isolated XDG directories documented in
[`validation/FileDialogs`](../FileDialogs/README.md). The build outputs are
`/home/rpf/rpf-sequential-acceptance-20261125` and
`C:/Temp/rpf-sequential-acceptance-win-20261125`; four native TRX reports are in
`C:/Temp/rpf-sequential-20261125-{x11,wayland}-{test-name}` and the Windows managed
report is in `C:/Temp/rpf-sequential-acceptance-win-managed-results`.

The sequential GTK acceptance regression was subsequently extended to change each
caller's native selection from an initial directory to a different existing
directory. It waits for the initial entry, requests the replacement through GTK,
and independently reads the exact native selected path and updated entry before
acceptance. It checks the accepted path in `FolderOk` and after `ShowDialog`, one
callback on each caller thread, and that the first caller exits before the second
starts. The two target names include Unicode, spaces and percent characters.
Both sequential scenarios now run in bounded child processes, while keeping both
callers in the same child; automation is scoped to a unique native window title.
The parent requires a scenario-specific success witness written only after all
native assertions, so a skipped child cannot appear as a passing native test.
The child owns its temporary folder trees, and the parent kills and reaps a timed
out child and removes its owned results directory.

A fresh isolated Fedora 45 source build with SDK 11.0.100 and .NET 11.0.0 passed
with zero warnings and errors. Acceptance and cancellation each passed without
skips under isolated X11 and headless Weston Wayland. Explicit child-failure and
one-millisecond timeout controls failed as intended, propagated their diagnostics,
left no test processes running and did not add child temporary directories.
Mtpunittestmcp reports `OpenFolderDialog` coverage of 30/64 lines and 11/40 branches
for changed-selection acceptance. These native API-driven, ownerless cases keep
recent history disabled; physical input, concurrent callers, owners, history,
native Windows acceptance, macOS and visual parity remain unverified.

The updated Fedora build is `/home/rpf/rpf-sequential-changed-20261126`. Final native
TRX and Cobertura reports are in
`C:/Temp/rpf-sequential-changed-20261126-{x11,wayland}-{test-name}`. The harness
controls use `RPF_FOLDER_SEQUENTIAL_CHILD_FAILURE_TEST=1` or
`RPF_FOLDER_SEQUENTIAL_CHILD_TIMEOUT_MILLISECONDS=1`; leave both unset for normal
verification. Their reports are in
`C:/Temp/rpf-sequential-control-{failure,timeout}-20261126-x11-{test-name}`.
The final focused fixture also compiled on Windows with SDK 11.0.100, zero
warnings/errors, `--no-restore` and `BuildProjectReferences=false`, reusing the
earlier isolated Windows source-build dependencies rather than rebuilding that
full graph. All five managed `OpenFolderDialogTests` passed without skips on
Windows .NET 11.0.0; reports are in
`C:/Temp/rpf-sequential-changed-windows-managed-results`. This does not verify
native Windows acceptance.

On 23 November 2026, all 13 cases passed without skips against genuine WPF 11.0.0 and a fresh Windows source build of RPF
on Windows, and against a copy of that RPF build on Fedora 45, all using the full .NET 11.0.0 runtime. The RPF copies'
runtime configuration was changed from the build SDK's RC2 runtime to 11.0.0; WPF retained its exact pinned runtime.
The Windows source build had eight NU1903 warnings for the RC2 IL compiler. Coverage of `OpenFolderDialog` was 9/61
lines and 12/40 branches in the Windows RPF run. These are managed-only cases and do not exercise a native chooser,
establish visual parity, or constitute a fresh Fedora source build. Results are under `C:/Temp/rpf-goal-wpf-ga-results`,
`C:/Temp/rpf-goal-rpf-ga-results`, and `/tmp/rpf-goal-fedora-ga-results`.

Later that day, a fresh Fedora 45 source build at `62857ad4c` using SDK 11.0.100 succeeded with zero warnings and
errors, and all 13 cases passed without skips on .NET 11.0.0. The build used an explicit `MinVerVersionOverride` of
`0.1.0-preview.0` to avoid repeated Git scans on the Windows-mounted checkout; it does not verify release versioning.
The Fedora coverage report likewise records 9/61 lines and 12/40 branches for `OpenFolderDialog`. Results are under
`/tmp/rpf-goal-fedora-source-ga-v2-results`. Native chooser, visual and macOS behavior remain outside this fixture.

The two executables compile the same TUnit test source against genuine WPF and the source RPF project. The WPF executable pins both runtime frameworks to **11.0.0**, disables patch selection and disables roll-forward. The RPF executable targets portable .NET 11.

Eleven tests exercise caller-supplied names (empty, ordinary, whitespace, Unicode/percent and embedded NUL), preservation across option changes, defensive snapshots, lexical safe-name handling of parent components and trailing separators, replacement of custom-place collections on repeated reset, retained application tags and clearing names without changing prior snapshots. The event cases also check retained subscribers after reset, registration order, shared cancellation arguments with a later handler clearing cancellation, removal of the last duplicate subscription, and forwarding null arguments. These three cases invoke the protected `OnItemOk` method through reflection; they do not simulate native acceptance or test transaction rollback. Every assertion uses TUnit.

Two additional cases check all common option values after reset, null text assignments and a null custom-place collection. On 2026-11-19, the expanded fixture cross-built against WPF references with zero warnings or errors; all 13 cases passed against a fresh RPF source build on Fedora 45 with .NET 11 release candidate. The new cases have not yet run against WPF or RPF on Windows. The showcase folder lab demonstrates the reset behavior.

On 2026-11-21, all 13 cases passed on Fedora 45 against fresh Release source builds at `ba3e7add` and merge `6a78211f`, using .NET 10.0.13 and overriding the fixture's target framework to `net10.0`. The builds had zero warnings and errors. These runs did not execute WPF or RPF on Windows or open a native chooser.

These are managed API observations. The embedded-NUL test does not submit the name to a native chooser. No chooser, callback transaction, Windows Shell, GTK, macOS backend, Native AOT, package boundary or complete API parity is established by this fixture.

On 2026-11-20, the fixture was corrected to select its target framework before NuGet imports, so the test-platform adapter is registered for .NET 11. The WPF project cross-built with zero warnings and errors against the exact 11.0.0 core and Windows Desktop reference packs using the Fedora .NET 11 release-candidate SDK and `UseAppHost=false`; its generated entry point registers TUnit and its runtime configuration pins both frameworks to 11.0.0. The RPF fixture built with `--no-dependencies` and all 13 cases passed on Fedora 45 .NET 11.0.0-rc.3.26522.148 against source dependencies built at `81188b13`. This run did not execute WPF or RPF on Windows or exercise a native chooser.

Build each project with its own `--artifacts-path`, `-m:1`, `-p:BuildInParallel=false` and `-p:UseSharedCompilation=false`. For the RPF build, also set separate `RPFWpfGeneratorRoot` and `RPFShadowGeneratorRoot` directories. Run the resulting DLL with `--results-directory <directory> --report-trx`. The RPF fixture additionally supports `--coverage --coverage-output-format cobertura`.

On 2026-11-11 the repository's central System.Windows.Extensions version was 11.0.0 while its official-input target still required the reviewed 10.0.13 archive and hash. RPF source verification used `-p:PkgSystem_Windows_Extensions=C:/Users/chris/.nuget/packages/system.windows.extensions/10.0.13`, retaining the target's archive/DLL hash checks. This is a local reviewed-input override; it does not verify that the central package configuration builds without an override.

The Windows WPF oracle built with zero warnings/errors and passed 8/8 tests, with zero skips. Its exact-runtime receipt is the generated `Wpf.runtimeconfig.json` and its TRX records the cases. Local evidence is under `C:/Temp/rpf-folder-contract-3bc-wpf`.

The final RPF source build passed with zero warnings/errors. The same eight tests passed on Windows (.NET 11.0.0) and Fedora 45 WSL (.NET 11.0.0-rc.3.26522.148), with zero skips. Fedora executed copies of the Windows-built portable DLLs; only its copied `Rpf.runtimeconfig.json` framework version was changed to the installed RC runtime. An initial `--fx-version` launch failed because the test controller's child process still read the stable-runtime configuration; that failed launch is not counted as a test run. This is runtime execution on Fedora, not a fresh Fedora source compilation or stable .NET 11 Fedora verification.

RPF evidence is under `C:/Temp/rpf-folder-contract-3bc-rpf` (`windows-results`, `fedora-results`, and `fedora-bin`). The final source build log is `C:/Temp/rpf-folder-contract-3bc-rpf-final-build.log`. Mtpunittestmcp inspected the Windows Cobertura report: `OpenFolderDialog` has 9/62 executable lines and 11/40 branch paths covered by this deliberately public-only fixture. Getters, the name setter and reset were exercised; callback/native paths were not. The WPF coverage report contains no instrumented packages, so it supplies no official-framework coverage measurement.

The subsequent event-contract expansion passed all **11/11** cases with zero skips on genuine Windows WPF **11.0.0**, RPF on Windows **11.0.0**, and RPF on Fedora 45 WSL **11.0.0-rc.3.26522.148**. WPF's analyzer-enabled build passed with zero warnings/errors; evidence is `C:/Temp/rpf-folder-739-wpf`. No behavior mismatch was demonstrated and no production implementation was changed.

The expanded RPF tests were compiled in `C:/Temp/rpf-folder-739-reuse/Reuse.csproj` against the earlier source-built assemblies in `C:/Temp/rpf-folder-contract-3bc-rpf/bin/Rpf/release`, with zero warnings/errors. A fresh isolated source build under `C:/Temp/rpf-folder-739-rpf` was cancelled during heavy host memory pressure after PresentationCore and ReachFramework completed; it is not a successful current-source build. The reused framework output predates unrelated package and AOT edits. Windows results and Cobertura are in `C:/Temp/rpf-folder-739-reuse/windows-results`; Fedora results are in its `fedora-results` directory. Fedora again ran copied portable binaries with only the copied runtime configuration changed to the installed RC version. This verifies the expanded managed contract against the earlier source-built output, not a fresh full source build or stable .NET 11 on Linux. Mtpunittestmcp reports 9/61 executable lines and 12/40 branches covered for `OpenFolderDialog`, including `OnItemOk`; native and transaction paths remain unexercised. macOS and Native AOT were not verified.

Later on 2026-11-11, a fresh isolated Release build of the RPF fixture and its source dependencies at commit `2d709b9b5` succeeded with zero warnings and errors, using the same reviewed 10.0.13 package override described above. All 11 cases passed without skips on Windows .NET 11.0.0 and on Fedora 45 WSL .NET 11.0.0-rc.3.26522.148. Fedora ran a copy of the Windows-built portable binaries with the copied runtime configuration changed to its installed RC version; this was not a fresh Fedora source build. Evidence is in `C:/Temp/rpf-folder-current-1111` on Windows and `/tmp/rpf-folder-current-results` in Fedora. Mtpunittestmcp reports 9/61 lines and 12/40 branches covered for `OpenFolderDialog` in the Windows run. This closes the stale-binary limitation for these managed cases only; native chooser, callback transaction, macOS, stable Linux .NET 11 and Native AOT behavior remain unverified by this run.
