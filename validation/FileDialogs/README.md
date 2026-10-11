# Linux file-dialog compatibility validation

On 6 December 2026, the folder-lab probe's initial state checks were extracted
from its startup method to address CA1505, and its constant environment-name
array was cached to address CA1861, without suppressing either analyzer. An
isolated showcase snapshot containing uncommitted changes built with analyzers
enabled against the cached `0.1.0-preview.0.2202` framework cohort. Its two
owned and implicit-owner cancellation cases passed on Fedora 45 X11 and
headless Weston Wayland. A coverage-instrumented X11 repeat also passed; the
extracted helper covered 19 of 27 lines. Windows runtime behavior, current
portable package closure, physical input and visual parity remain unverified.

The focused initial-directory scenario sends Escape while its resolver is blocked. It passed on Fedora 45 using the
private nested Weston runner: XTest input entered Weston's X11 host and reached the native GTK Wayland chooser, which
returned before the resolver was released. Set `RPF_INITIAL_HINT_FOCUSED_TESTS=1` in the nested runner recipe in
[keyboard multi-selection verification](MultiselectVerification.md) to repeat it. This synthetic input does not
verify physical keyboards, Windows Shell behavior or visual parity.

With `RPF_ROOT_TREE_FOCUSED_TESTS=1` and `RPF_DIALOG_BUTTON_FOCUSED_TESTS=1`, the native scenario reads the Cancel and Select/Open/Save labels from actual GTK folder, open and save chooser buttons, then cancels each dialog. It also checks Yes/No and OK labels on GTK prompts, verifies affirmative and negative responses, and checks the invalid-folder warning and return to the chooser. The folder check also inspects the localized name label and its mnemonic key and target, then activates the mnemonic programmatically and checks focus. `RPF_ROOT_ACCESSIBLE_CULTURE` selects the test culture. English, French-Canadian fallback and Japanese passed these checks on Fedora 45 under isolated X11 and headless Wayland. Set `RPF_DIALOG_MNEMONIC_XTEST=1` on isolated X11 or the private nested Weston runner to move focus to Cancel and send the Alt mnemonic chord; all three cultures passed on both. The nested runner injects XTest input through Weston's X11 host to its Wayland seat; this is synthetic input, and the translations have not been reviewed against Windows Shell wording.

The same folder-label scenario checks the entry's accessible name before and after editing. To also inspect it from a separate process, build `AtSpiTreeProbe`, set `RPF_FOLDER_ENTRY_ACCESSIBLE_CLIENT` to its absolute DLL path, and run in a private D-Bus session with the GTK AT-SPI bridge enabled. The client requires both the localized name and the text-entry role. Set `RPF_FOLDER_ENTRY_ACCESSIBLE_MISSING=1` to confirm the real entry exists before rejecting a unique absent name. English, French-Canadian fallback and Japanese passed on Fedora 45 X11 and headless Wayland; the missing-name control passed on X11. An English check failed against the previous source build because the entry's accessible name was absent. These checks do not exercise a screen reader or establish Windows parity.

With `RPF_FOLDER_ACCESSIBLE_EDIT_TESTS=1` and the same client path, a separate AT-SPI process replaces a prefilled folder name with a Unicode and percent-containing directory name through the editable-text interface. Leave `RPF_ROOT_TREE_FOCUSED_TESTS` unset: it selects a different scenario before the accessible-edit switch is examined. The test checks the entry's name, the accepted path and the `FolderOk` callback. Set `RPF_FOLDER_ACCESSIBLE_ACTIVATE_TESTS=1` as well to invoke the entry's AT-SPI `activate` action from the same client instead of sending Select through GTK. Both modes passed in English, French-Canadian fallback and Japanese on Fedora 45 X11 and headless Wayland. An initial attempt that used a second client to find the entry encountered an AT-SPI query error while traversing the changing hierarchy; the single-client test retains the same entry through edit and activation. An actual screen reader, physical input and Windows behavior remain unverified.

Set `RPF_FOLDER_ACCESSIBLE_VETO_TESTS=1` together with the edit and activation switches to reject the first `FolderOk` callback and retry through the same AT-SPI entry. The fixture checks the tentative path, restoration of the previous `FolderName`, the same native chooser and the accepted second callback. A temporary signal coordinates the retry after the veto. This scenario passed in English, French-Canadian fallback and Japanese on Fedora 45 X11 and headless Wayland. It does not establish actual screen-reader, physical-input or Windows behavior.

To check the showcase's RPF bridge alongside GTK's bridge, build the dashboard with `FolderDialogApplicationProbe`, build `AtSpiTreeProbe`, and set `RPF_FOLDER_LAB_APP` and `RPF_FOLDER_LAB_ATSPI_CLIENT` to their absolute DLL paths. Run `FolderLabReportsNativeCancellation` in a private `dbus-run-session` with a real AT-SPI registry and `GTK_MODULES=atk-bridge`. The showcase starts the RPF bridge, opens the GTK folder chooser, and a separate client finds the lab's `Dialog title` entry and the chooser's localized folder-name entry before the test cancels it. Fedora 45 headless Wayland passed twice in English and once in French with source-built framework assemblies and a test-only dependency adjustment. This checks one entry from each bridge, not an actual screen reader, physical input, Windows or the whole accessibility tree.

The private-registry showcase bridge test also checks the accessible name and entry role of the multiline additional-custom-places field. All four showcase bridge cases passed on Fedora 45 headless Wayland with source-built .NET 10 and .NET 11 test assemblies and an instrumented .NET 11 dashboard built from unchanged showcase source against the earlier `946c4569` package feed. A separate test verified that a signal-terminated child fails the exit check on both runtimes. Weston reported unavailable drag-and-drop cursors. Seven folder-demo managed tests passed on Windows. These checks do not verify an actual screen reader, current-source package closure, Windows accessibility, or visual parity.

With the same setup, `FolderLabAcceptsAccessibleEntryWithBothBridges` edits a Unicode folder name and activates the entry through AT-SPI while the GTK Cancel button has focus. It verifies that the Select response, `FolderOk` callback and selected path are reported in the showcase. Both English and French passed on Fedora 45 headless Wayland with source-built framework assemblies and the test-only dependency adjustment. Before the fix, GTK activated the focused Cancel button instead. One earlier run failed during a separate AT-SPI tree query before activation; a subsequent run passed both cases. The existing focused activation and veto-retry scenarios also passed on Fedora 45 X11. These checks use synthetic accessibility actions and do not establish Windows behavior or visual parity.

The same showcase test also rejects the first `FolderOk` attempt, checks the rejected path displayed in the lab and retries through the same AT-SPI entry while both bridges and the same GTK chooser remain active. English and French passed on Fedora 45 headless Wayland using the same source-built assemblies and dependency adjustment. This uses a test signal to coordinate the retry; it does not exercise a screen reader, physical input or Windows behavior.

At commit `e0fe5fce`, the four English and French acceptance and veto/retry cases passed again on Fedora 45 headless Wayland with source-built WindowsBase and presentation assemblies and the same test-only dependency adjustment. The test uses synthetic accessibility actions and does not verify physical input, an actual screen reader, Windows runtime or visual parity.

Read-only GTK and RPF entry discovery retries the known retired-object AT-SPI query error after clearing the cached hierarchy. Persistent retired-object errors and unrelated failures still propagate; edit and activation requests are not retried after an error. Six focused Fedora tests cover the retry policy, and the four showcase acceptance and veto cases passed on headless Wayland with the updated client. The focused tests simulate the error; they do not establish the cause of every intermittent AT-SPI failure.

After that fix, the focused native response suite passed on Fedora 45 X11 and nested Weston Wayland. It checks Select, synthetic Return in the folder-name and native location entries, stock and file-activated responses, and cancellation with recent-history and veto settings. The nested Wayland keyboard input is injected through the private X11 host; physical input and Windows remain unverified.

The root-tree missing-name control previously failed when an AT-SPI object disappeared during hierarchy traversal. The client now retries the read-only missing-name search after the observed retired-object error, clearing cached hierarchy data before each retry. A completed traversal is still required to report absence; repeated retirement or another query error remains a failure. Deterministic tests cover successful retries, exhausted retries and unrelated errors. The tree control passed three consecutive runs each on Fedora 45 X11 and headless Wayland; the entry missing-name control passed once on each. Other query stages are not retried by this mechanism.

Set `RPF_FOLDER_ESCAPED_NAMES_FOCUSED_TESTS=1` with `RPF_FILE_DIALOG_NATIVE_TESTS=1` to run the escaped multi-name scenario separately. It selects two real directories whose names include a quotation mark, a backslash, surrounding spaces and Unicode, checks the formatted entry, and submits the equivalent typed list. Both routes check the accepted paths and the `FolderOk` callback. The scenario and the broader folder-name flow containing it passed on Fedora 45 with isolated X11 and a headless Weston Wayland compositor. Selection and entry edits are programmatic GTK operations, not physical input; Windows Shell behavior and visual parity were not tested. Quotation marks and backslashes in Unix filenames use RPF's documented entry escaping extension.

The guarded [isolated launcher](../OpenFolderManagedContract/run-folder-multi-order-isolated.sh)
also accepts `escaped-names`, `custom-places` and `custom-places-bookmarks` as its third argument. Set
`RPF_QUERY_TEST_BINARY` to the absolute focused-test assembly path, then invoke
the launcher with `x11 '' escaped-names`, `x11 '' custom-places` or
`x11 '' custom-places-bookmarks`. The last scenario seeds two private GTK
bookmarks and checks their ordering and navigation through a sidebar rebuild. For Wayland,
use `wayland` instead of `x11` and set `RPF_WESTON_RUNNER` to an absolute built
`RunUnderWeston.dll` path. The launcher checks host disk space, isolates PID,
mount, network and XDG state, authenticates its private X display, retains input
hashes and results, and fails on skipped tests. The custom-place ordering check
is currently a known failure rather than a parity claim.

`RPF_FOLDER_ESCAPED_MOUSE_FOCUSED_TESTS=1` instead selects the same kinds of names by clicking the first row and Ctrl-clicking the second with XTest. It verifies the displayed escaped names, both selected paths and the `FolderOk` callback. This passed on Fedora 45 under isolated X11 and through a private nested Weston Wayland seat; the Wayland input is injected into Weston's X11 host. Acceptance remains programmatic, and physical hardware input, Windows Shell behavior and visual parity remain unverified.

The shared-history child process writes test reports to a temporary directory instead of beside the test assembly.
On Fedora 45, the default native scenario passed under X11 and nested Weston Wayland with the assembly directory
unwritable by the test user. Windows runtime and visual comparison remain unverified.

This fixture covers the canonical WPF `CommonDialog`, `CommonItemDialog`, `FileDialog`, `OpenFileDialog` and `SaveFileDialog` contracts and native GTK 3 operation. Implementation and validation code use C# only. See [behavior and limitations](../../docs/file-dialogs.md).

`FocusedTests` links the file-dialog tests from `RPF.Presentation.Tests` and references the source framework. Native tests require `RPF_FILE_DIALOG_NATIVE_TESTS=1`; otherwise the native test is explicitly skipped. Build for net10.0 or net11.0 with the repository SDK, matching the framework's current targets. Run each executable with its corresponding runtime. The net10.0 fixture additionally runs the genuine reference caller.

The local `NuGet.Config` also names the ignored `artifacts/file-dialog-validation/feed`
directory. If cleanup has removed it, recreate the empty directory before restore:
`New-Item -ItemType Directory -Force artifacts/file-dialog-validation/feed` in
PowerShell, or `mkdir -p artifacts/file-dialog-validation/feed` in a Unix shell.
An empty directory is enough for source-based focused tests that use packages from
nuget.org; package-consumer tests still require the coherent local feed described
below. NuGet reports NU1301 when the configured local source does not exist.

The focused fixture also includes the interactive Windows folder-picker tests.
They remain skipped unless the Windows native-test opt-in is set. For a test
runner that supplies arguments rather than environment variables, pass
`--test-parameter RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS=1`; select the desired
case and arrange to operate its titled native chooser windows. The opt-in does
not make the tests applicable on non-Windows hosts.

With `RPF_ROOT_TREE_FOCUSED_TESTS=1` and `RPF_ROOT_ACCESSIBILITY_FOCUSED_TESTS=1`, the native scenario checks the supplemental root tree's GTK accessibility name and cancels the chooser. Set `RPF_ROOT_ACCESSIBLE_CULTURE` and `RPF_ROOT_ACCESSIBLE_NAME` to check a translated name; they default to English. English, French, French-Canadian fallback and Japanese passed on Fedora 45 under isolated X11 and headless Wayland. To also query through a separate AT-SPI process, build `AtSpiTreeProbe`, set `RPF_ROOT_ACCESSIBLE_CLIENT` to its absolute DLL path, and run the scenario in a private D-Bus session with the GTK AT-SPI bridge enabled. The client finds the root row, invokes its expand action and selects the resulting child; the test verifies chooser navigation, then sends a GTK accept response and checks the callback and returned folder. Set `RPF_ROOT_ACCESSIBLE_CLIENT_MISSING=1` to verify that a unique absent name is rejected after the real tree is found. Selection and acceptance passed on X11 in English and headless Wayland in French. Real screen-reader use remains unverified.

An experimental external search for the accept button on Fedora 45 X11 did not establish whether its AT-SPI action works: traversals of the changing chooser hierarchy timed out or encountered AT-SPI query errors. The GTK accessibility object exposed the button name `Select` in that run, but the test did not verify a successful external activation. The passing scenario above still sends the accept response directly through GTK.

For the Windows Shell open/save path, run `WindowsFileDialogInteractiveTests` on an interactive Windows desktop with `RPF_WINDOWS_FILE_DIALOG_TESTS=1`. For each chooser, accept the prefilled `chosen.txt` twice: the first `FileOk` callback deliberately vetoes the selection, and the second accepts it. The fixture checks the callback count and selected path. Without the environment variable or on other operating systems these tests skip. The fixture has not yet been run on Windows; the Fedora fake-Shell tests do not verify the real Windows UI or visual parity.

On 19 November 2026, the source-built Presentation `net10.0` test assembly from `5e0e9e76` ran as an unprivileged user on Fedora 45 with GTK 3. The default native open/save/folder scenario passed on both private Xvfb/X11 and native GTK Wayland under nested Weston. The keyboard and mouse multi-selection, Ctrl-deselection, empty-selection and cleared-name scenarios also passed on both backends, one test per scenario and backend with no skips. Each process used fresh isolated XDG data and state directories. The nested Wayland input was injected through the private Xvfb/Weston host, not physical hardware. An initial X11 attempt incorrectly retained nested-Weston input mode and failed its Wayland-display guard; the corrected X11 run used a direct private Xvfb display. Glycin reported that its bubblewrap sandbox was unavailable in the container. Windows runtime, visual comparison, ordinary desktop input and complete dialog parity remain unverified by these runs.

The same assembly's GTK recent-item command and activation tests subsequently passed on private Xvfb/X11 and headless Weston/Wayland, six tests per backend with no skips, as an unprivileged user with isolated XDG directories. These checks exercise launcher arguments and URI handling; they do not establish physical-input or Windows behavior.

The separate [Native AOT smoke fixture](AotSmoke/README.md) drives a real GTK folder chooser and verifies a veto followed by acceptance. It is scoped to the exercised path and host.

The `RPF_FOLDER_RECENT_RACE_TESTS=1` focused native scenario controls process-identity discovery after folder
acceptance. It verifies both completion during the bounded modal wait and the fallback when discovery remains blocked,
including that a late completion does not rewrite the entry. Run it in a fresh test process with the isolated XDG
directories and X11 setup below; the test changes a private reader for that process and must not be combined with the
other native scenarios.

The `RPF_FOLDER_RECENT_CAPACITY_TESTS=1` scenario injects a controlled full pending queue and stalled identity reader,
then accepts outer and nested real GTK choosers during the capacity flush. It exercises the production recent-item
registration and checks callback order and persisted bookmarks. Run it in a separate process with the same isolated
XDG and display setup. It does not exercise cancellation of the flush boundary through native input.

`RPF_FOLDER_RECENT_CANCELLED_CAPACITY_TESTS=1` runs the corresponding case with three seeded batches; the first
registration flips a controlled cancellation predicate for the final batch while real outer and nested choosers run.
It checks that older live registrations precede the overflow, and that cancelled paths are absent from the XBEL file.
It does not simulate native owner closure. `RPF_FOLDER_RECENT_RESPONSE_TESTS=1` checks the Select button and XTest
Return in RPF's folder-name entry and GTK's location entry, synthetic stock acceptance and file activation, and
cancellation with recent history enabled, disabled and vetoed. The location case first selects a different child.
Run each case in a separate X11 process with fresh isolated XDG directories. The composition change and its limits are described in
[dialog limitations](../../docs/file-dialogs.md).

The earlier stock-response diagnostic characterized a history leak before composition. The checked-in response fixture
now asserts that a synthetic stock response honors recent-history policy and `FolderOk`; it does not preserve the leak
as an expected contract. See [composition verification](CompositionVerification.md) for the build, regression and input scope.

`RPF_FOLDER_FILE_LIST_INPUT_TESTS=1` checks native file-list navigation through XTest Return and contiguous XTest
double-click events on the focused GTK list. It checks the selected child before input, navigation without early
`FolderOk`, then explicit acceptance or veto and recent-history counts. Run it in a separate X11 process with the
same isolated XDG setup below. See [file-list input verification](FileListInputVerification.md) for the exact input,
Windows WPF comparison, example-application checks and limitations; XTest input is not physical hardware input.

`RPF_FOLDER_FILE_LIST_MULTISELECT_TESTS=1` checks XTest keyboard range and select-all selection of native list rows,
then explicit acceptance, veto or cancellation with exact result and recent-history membership. It runs on isolated
X11 or with the owned nested Weston input setup. See [multi-selection verification](MultiselectVerification.md) for
the eight-presentation scenario, Wayland-seat scope, example checks and limitations.

`RPF_FOLDER_MOUSE_MULTISELECT_TESTS=1` checks pointer Ctrl-click and Shift-click selection of native list rows before
explicit acceptance, veto or cancellation. It checks exact result and recent-history membership; see
[mouse multi-selection verification](MouseMultiselectVerification.md) for the tested input and remaining limits.

`RPF_FOLDER_CTRL_DESELECT_TESTS=1` proves a native two-row selection and Ctrl-clicks either endpoint off before
accepting, vetoing or cancelling. It verifies exact retained-path snapshots and absence of removed paths in history.
Run it in a separate isolated X11 or nested Weston process; see [deselection verification](DeselectionVerification.md).

`RPF_FOLDER_EMPTY_SELECTION_TESTS=1` Ctrl-clicks the last selected row off and independently proves zero raw GTK
selected rows, then checks the retained name, explicit acceptance, veto, cancellation and recent history. Run it
in a separate isolated X11 or nested Weston process; see [empty-selection verification](EmptySelectionVerification.md).

`RPF_FOLDER_CLEARED_NAME_TESTS=1` additionally clears that retained name through focused Ctrl+A/Backspace input and
checks that explicit acceptance resolves the current browse directory, including veto, cancellation and history.
See [cleared-name verification](ClearedNameVerification.md) for native witnesses, example comparisons and limits.

`GtkFolderSnapshotSchedulerTests` includes a cross-dialog saturation test: two blocked reads retain the shared worker slots after their dialogs close, queued reads from closed dialogs are removed, and live work resumes when a slot becomes available. The rooted-tree native scenario also exercises GTK responsiveness while a snapshot is blocked. If both reads in a lane remain blocked indefinitely, later reads in that lane wait; the other lane can continue for different paths.

The focused folder-failure scenario injects both a handled dispatcher timer exception and a captured GTK callback failure. Timer-owned operations observe their private faulted tasks while retaining dispatcher exception routing; a separate WindowsBase regression checks task finalization. The focused GTK scenario passes with unobserved task exceptions treated as failures.

The scheduler tests also cover a delivery callback throwing with work still queued, invalidation before a queued read starts, and a forgotten path recreated after its old work was dequeued. A fresh read may incorporate earlier invalidations, but work belonging to a forgotten subtree must remain stale.

On Windows, `CommonDialogNonInteractiveTests.ShowDialogRejectsNonInteractiveProcess` can be enabled with `RPF_TEST_NONINTERACTIVE_WINDOW_STATION=1`. It creates a separate window station in a time-limited child process and verifies that .NET reports the child as noninteractive before checking the dialog overloads. The host must permit window-station creation; access denied is reported as a test failure rather than counted as a noninteractive result. The local validation host denied creation with Win32 error 5, so this native case remains unverified there.

`WindowsFolderDialogConfigureTests` uses a fake COM dialog and real Windows Shell items without showing a window. It verifies that the initial item is reused for both folder setters, including when its temporary directory is removed between calls, and checks setter failures and missing hints. Platform-neutral fake-COM cases also run on Linux; tests that resolve real Windows Shell items skip there.

Example after a Release build:

```bash
recent_data=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-test-XXXXXX")
recent_config=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-config-XXXXXX")
recent_cache=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-cache-XXXXXX")
recent_state=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dialog-test-XXXXXX")
env -u WAYLAND_DISPLAY GDK_BACKEND=x11 GSETTINGS_BACKEND=memory RPF_FILE_DIALOG_NATIVE_TESTS=1 \
  TESTINGPLATFORM_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  XDG_DATA_HOME="$recent_data" \
  XDG_CONFIG_HOME="$recent_config" \
  XDG_CACHE_HOME="$recent_cache" \
  XDG_STATE_HOME="$recent_state" \
  xvfb-run -a dotnet validation/FileDialogs/FocusedTests/bin/Release/net10.0/FocusedTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-settings "$PWD/validation/FileDialogs/production-coverage.runsettings"
```

On a real Wayland desktop, use `GDK_BACKEND=wayland` and preserve `WAYLAND_DISPLAY` and `XDG_RUNTIME_DIR`. Each native run requires separate fresh, empty `rpf-dialog-test-*` directories directly under the process temporary directory as `XDG_DATA_HOME` and `XDG_STATE_HOME`; the test skips before GTK initialization if those conditions are not met or GLib already cached a different data directory. Disable test-platform and .NET CLI telemetry as shown so their startup files do not make the directories nonempty before the guard runs. Use an isolated GTK configuration with recent history enabled. Isolate XDG config/cache directories as well. Native automation selects real chooser entries through C# GTK imports; it does not substitute returned filenames. Tests cover accept, cancel, multiselect, Unicode/space/percent paths, filters, validation, veto, exceptions, create/overwrite prompts, owner dispatching and cleanup.

Set `RPF_FILE_HINT_TRAVERSAL_TESTS=1` to run the isolated open/save startup-hint cases for symbolic links, parent components, fallback directories and a new save filename.

Set `RPF_FOLDER_EDITED_EXISTING_TESTS=1` with `RPF_FILE_DIALOG_NATIVE_TESTS=1` and select `NativeFolderEditedExistingFileIsRejected` to submit edited existing-file and existing-directory paths with both `ValidateNames` settings. The uncommitted Fedora 45 .NET 10 and .NET 11 candidate passed both cases on isolated X11 and nested Weston Wayland on 10 December; the .NET 10 assembly was built on Windows. Genuine WPF 11 and the RPF Windows Shell integration each passed the corresponding four supervised .NET 11 cases on Windows. Windows used injected input and GTK used programmatic input; native macOS behavior and visual parity remain unverified. Receipts are under `artifacts/folder-edited-existing-20261210`, `artifacts/wpf-edited-existing-20261210` and `artifacts/rpf-windows-edited-existing-20261210`.

Set `RPF_FILE_ROOT_PARITY_TESTS=1` to run the isolated GTK open/save root-tree, outside-navigation and outside-selection cases. The Windows WPF comparison is described in `validation/FileDialogRootOracle`.

Set `RPF_TREE_REENTRANT_FOCUSED_TESTS=1` to exercise nested GTK root-tree synchronization and verify that programmatic selection signals do not request navigation. The complete native suite also includes this scenario.

Set `RPF_FILE_ROOT_PENDING_TESTS=1` to exercise open/save cancellation during a held root probe and normal acceptance after the probe completes, using actual GTK widgets. On X11 it also injects Return and Escape, including Return on a focused Cancel button.

Set `RPF_FOLDER_ACCEPTANCE_PENDING_FOCUSED_TESTS=1` to exercise folder acceptance while validation is held, including queued cancellation and competing GLib sources. The keyboard case sends Escape with XTest on isolated X11 or through the private nested Weston runner described in [keyboard multi-selection verification](MultiselectVerification.md). On Wayland, the test peeks at the chooser's connection and verifies the Escape press for its keyboard object is queued before releasing validation, without dispatching the event. Fedora 45 passed once on X11 and three times under nested Weston, with no skips. The input is synthetic; physical keyboard behavior, Windows Shell behavior and visual parity remain unverified.

Set `RPF_FOLDER_STARTUP_NAME_TESTS=1` to hold initial-directory resolution while two native folder changes arrive. The focused scenario checks the displayed and accepted name for an unchanged preview, edits before and after the second notification, and a later child selection. X11 and headless Weston Wayland pass. The headless Wayland run has no physical input seat.

Set `RPF_FOLDER_DELAYED_STARTUP_SIGNAL_TESTS=1` to exercise natural and replayed startup notifications, edits, later navigation and acceptance before notification. On 10 December, this case passed against the uncommitted Fedora 45 .NET 11 build on X11 and nested Weston Wayland, with one test and no skips on each backend. Set `RPF_FOLDER_STARTUP_FUSE_TESTS=1` with the FUSE prerequisites below to edit while GTK's startup folder request is held. That case previously passed on Fedora X11 and passed once on nested Weston Wayland with the same 10 December build, without skips. Input is programmatic; physical input and visual parity were not checked. Receipts are under `artifacts/startup-signal-20261210`. Distinguishing the startup request uses GTK 3's preservation of the requested `GFile` object identity, an implementation behavior rather than a documented GTK guarantee. macOS remains unverified.

Set `RPF_FOLDER_STARTUP_FUSE_FAILURE_TESTS=1` on Linux with `fuse-overlayfs`, `fusermount3`, and access to `/dev/fuse` to exercise an invalid startup file followed by a later visit to the same path as a directory. The fixture owns an isolated temporary mount and resumes its server on cleanup. It uses GTK 3's busy-cursor transition and the mount-wide FUSE waiting count as implementation-specific witnesses; neither identifies an individual request. The scenario passes on X11 and headless Weston Wayland; the latter has no physical input seat and emits GDK seat warnings. macOS is unverified.

The focused folder-name suite also checks that a native folder request after an entry edit updates the entry and accepted folder to the destination. The Windows WPF local-folder observation is reproducible with `validation/FolderEditNavigationOracle`.

Set `RPF_FILE_ROOT_HELD_KEY_TESTS=1` on X11 to exercise Return held across root-probe completion, including auto-repeat and focus changes. The isolated display must provide the XTest and XKB extensions.

`GenuineCaller` compiles only against official Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, by default in `artifacts/verification-packages`. If that ignored directory is absent but the exact package is already in the NuGet cache, pass `-p:OfficialReferenceRoot=<package-cache>/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0` when building the .NET 10 focused project. Its resolved-reference receipt is written under the intermediate output directory. It calls the canonical APIs and executes unchanged against RPF; it has no source-framework project reference.

`SdkSwitch.csproj.before` records the Microsoft.NET.Sdk project. `SdkSwitch.csproj` changes the SDK and adds the RPF backend setting; application C# and XAML remain identical. `PackageTests` references this SDK consumer and the genuine caller, without a source-framework reference. Its native cases exercise both consumer open and save operations, including cancellation.

The local package test uses `NuGet.Config`, an isolated feed/cache and ignored `global.json`. The controlled feed starts with the previously verified SDK/dependency packages at `0.1.0-preview.0.914`; only PresentationFramework is replaced with this change's freshly built four-framework package. This is a local verification feed, not a published release or a claim that every dependency was repacked. Keep the pre-change feed/cache separate: the identical application fails there with missing `OpenFileDialog` and `SaveFileDialog` types.

For isolated GTK shutdown coverage, run the focused native fixture with `RPF_GTK_PLACE_SHUTDOWN_TESTS=1` and set `RPF_GTK_PLACE_SHUTDOWN_STAGE` to `count`, `enumerator`, `move`, `current`, `starting`, `starting-hint`, or `wait-starting`. The `starting` cases open the chooser from a `ShutdownStarted` handler; `starting-hint` holds initial-directory resolution on a worker. `wait-starting` enters the GTK wait loop from that handler and checks that its completion callback is not invoked. Each case shuts down its dedicated dispatcher, so run each stage in a separate test process and fresh XDG directories.

Evidence is retained locally under ignored `artifacts/file-dialog-validation`. The accepted net10.0 X11 focused run passed 11 tests with zero skips; the desktop Wayland run also passed all 11. Coverage measures complete new executable production files, including error paths, rather than selected methods: nine files have 100% executable-line and branch coverage. `NativeMethods.cs` contains only interop declarations, so original-source executable coverage is not applicable; actual native calls are exercised by the dialog tests. Coverage does not imply equivalent Windows shell behavior. Initial failed automation attempts remain in the evidence folder alongside the accepted runs.

For package reproduction, create the ignored `validation/FileDialogs/global.json` with the repository's pinned .NET SDK and an `msbuild-sdks` entry for `ReactiveUI.RPF.Sdk` matching the isolated feed (the accepted run used `0.1.0-preview.0.914`). Populate that feed with a coherent SDK/dependency closure before packing the updated owner:

```bash
dotnet pack src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release \
  --no-build --no-restore -p:MinVerVersionOverride=0.1.0-preview.0.914 \
  -o artifacts/file-dialog-validation/feed
dotnet build validation/FileDialogs/PackageTests/PackageTests.csproj -c Release
```

Use an empty dedicated package cache when replacing a package with the same verification version. Execute `PackageTests/bin/Release/net10.0/PackageTests.dll` with the same native environment shown above. Check the resolved-reference receipt, package assets and SHA-256 equality of the packaged/deployed owner; a successful build alone does not prove the package boundary.

The accepted package run covered all nine new executable production files (392/392 lines, 226/226 branch paths), `GenuineCaller/Caller.cs` (15/15 lines, 6/6 branch paths), and `SdkSwitch/View.xaml.cs` (13/13 lines, 4/4 branch paths). The generated XAML code is outside this new-source whole-file gate. Public/protected type and method metadata for the five dialog classes matches official WPF 10.0.13; custom attributes and Windows native implementation behavior are outside that metadata check. Native focused tests passed 11/11 with zero skips on each of .NET 8, 9, 10 and 11.

The strict Release solution build passed with zero warnings and errors. The subsequent broad regression run passed 4,794 tests across 16 modules, with zero failures and three existing Windows-only skips. App smoke and the full sample matrix were not rerun for this slice. These Fedora results are local evidence, not Windows/macOS certification.

The opt-in NativeSharingViolationPreventsFolderAcceptance Windows test opens a test directory with exclusive sharing and confirms a second open fails with error 32. For each titled chooser, submit the prefilled folder, observe and dismiss the sharing-violation alert, then cancel; the test checks that no `FolderOk` event fired and the original name remained. Both settings passed on the Windows Shell. A separate WPF 10.0.13 x86 oracle showed the same alert and result; this does not establish behavior for every access failure. The alert must be observed by the operator; the TUnit assertions alone do not detect it.
