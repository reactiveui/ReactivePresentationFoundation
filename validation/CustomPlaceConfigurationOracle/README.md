# WPF 11 custom-place configuration

On 9 December 2026, 14 opt-in colon-path cases passed against genuine WPF 11
and the current RPF Windows backend using a fake COM dialog. The tested
drive-relative `C:` names raised `ArgumentException` even when `first` existed
in the isolated current directory; `C:` alone resolved to the drive root.
The tested `rpf:`-prefixed strings reached the fake dialog as Shell items.
These assertions describe this Windows host, whose `C:` drive and Windows
directory exist; they do not establish native chooser display, arbitrary drive
availability or URI semantics. The previous Fedora GTK managed probe resolved
an existing Unix `C:first` directory or skipped it if missing. An uncommitted
candidate now rejects that form; an absolute Unix path still selects the literal
directory. Native panel and unavailable-drive behavior remain open. Source
and results are recorded under `artifacts/colon-place-20261209`.

The detached upstream-integration preview was built on 6 December 2026 with
zero warnings or errors for this oracle and the RPF candidate on Windows. Their
general runs each passed 18 cases and skipped 79 requiring isolated execution;
separate exact-filtered runs passed 25 leading-parent cases and 20 trailing
separator cases in each implementation. These fake COM checks did not open a
native chooser. The instrumented RPF leading-parent run covered 57 of 237
lines and 25 of 114 branches in `WindowsFolderDialog`; these preview runs were
not performed against the merged main checkout.

The preview's full Fedora presentation test project built without warnings or
errors and passed 32 `GtkFolderCustomPlacesProbeTests`. The Windows project
also built cleanly and passed 29 cases, with three Unix-only cases skipped. Its
coverage report did not record hits in the compiled framework class because
the tests exercised a source-linked copy. These managed checks do not establish
native sidebar or visual behavior. A preceding selection from the smaller
focused fixture ran zero tests because it did not include the probe class.

This Windows-only TUnit oracle makes genuine WPF configure a fake `IFileDialog` without opening desktop UI. It resolves two real temporary directories to Windows Shell items, records their filesystem names and `FDAP` insertion positions, and observes custom collection callbacks. The Desktop runtime is pinned to 11.0.0 with roll-forward disabled.

The six cases preserve the earlier temporary `rpf-places-probe` diagnostic as assertions:

| Case | Expected calls after title, name, options |
| --- | --- |
| Two directories | First, then second, both with insertion position zero |
| Replace collection in SetOptions | Second only |
| Nonempty collection containing an empty path | Enumerator acquired; no place added |
| Empty collection | No enumerator acquired |
| Replace collection in original Count getter | Original first directory, after Count |
| Null collection | No place added |

The count-replacement case establishes that WPF retains the original collection while reading its count and enumerating it. The options-replacement case establishes that the collection is read after native options configuration. Path names in assertions are fixture leaf names, so results do not depend on user profile or temporary directory location.

Run separately on Windows with the .NET 11 GA SDK and Desktop runtime:

```powershell
dotnet run --project validation/CustomPlaceConfigurationOracle -c Release -- --minimum-expected-tests 6 --zero-tests-policy strict
dotnet run --project validation/CustomPlaceConfigurationCandidate -c Release -- --minimum-expected-tests 6 --zero-tests-policy strict
```

`CustomPlaceConfigurationCandidate` links the exact assertion source against RPF and invokes its internal Windows backend configuration method. Genuine WPF instead exposes configuration through the nonpublic `CommonItemDialog.PrepareDialog` method. The fixture deliberately uses reflection and a fake COM vtable as diagnostic instrumentation; it does not establish Native AOT support for this instrumentation.

The fake `QueryInterface` accepts every interface ID and uses inert reference
counting. It is limited to the exercised configuration paths and is not a
general COM implementation or evidence of interface and lifetime correctness.

An isolated WPF 11 test starts dispatcher shutdown inside the first successful
custom-place `MoveNext`. WPF still reads `Current`, calls `AddPlace`, advances the
enumerator again and disposes it. The RPF Windows configuration backend produced
the same call sequence; each passed the focused case on Windows with
analyzer-enabled fixture builds. The RPF fixture reused an earlier framework
assembly. This exercises configuration through a fake COM dialog, not a native
modal chooser or owner-window closure.

A separate managed test invokes the actual GTK preparation method without a
native chooser. Cancelling its owner lifetime inside a successful `MoveNext`
still invokes `Current`, then stops preparation and disposes the enumerator.
It passed on Fedora and Windows; the Fedora production-method coverage report
recorded 14/19 lines and 56.25% of branches for `PrepareFolderPlaces`. This
tests a simulated owner cancellation, not WPF's dispatcher shutdown or GTK's
cross-thread caller bridge. Unlike the fake-COM WPF case above, the cancelled
GTK preparation does not proceed to resolve or install that place. The direct GTK native shutdown fixture now observes `Current` at its Move
stage and then stops before resolving or installing that place; it passed on
Fedora 45 X11 and nested Weston Wayland. An ownerless public GTK session
continued enumeration on the caller thread and installed the shortcut on both
backends after shutdown inside MoveNext. Owned sessions and real Windows Shell
behavior remain unverified.

For coverage inspection through Mtpunittestmcp, append `--coverage --coverage-output-format cobertura --coverage-output custom-places.cobertura.xml` and inspect the generated report. An empty report is not coverage evidence.

Verification on 2026-11-26: genuine WPF 11.0.0 and the freshly built RPF Windows candidate each passed all six cases with no skips. Mtpunittestmcp inspected the candidate's Cobertura report: `WindowsFolderDialog.Configure` had 100% line coverage, while `ConfigureItemDialog` had 86.67% line and 64.29% branch coverage. The WPF run produced an empty coverage report because its framework assemblies were not instrumented; its six successful assertions are the oracle evidence.

On 2026-11-29, three injected first-place HRESULT cases were added. Genuine WPF
11 and RPF on Windows each passed all nine cases without skips: the two tested
argument HRESULTs allowed the second place to be attempted, while `E_FAIL`
propagated and stopped enumeration. Both isolated builds passed with the
repository analyzer packages enabled and zero warnings or errors. The RPF run
reused a PresentationFramework assembly whose linked PDB checksum matches the
current `WindowsFolderDialog.cs`; it was not a fresh full framework build. The
fixture source SHA-256 was
`6c9cdb02b5d4c176b3fa6caa5bf72ca5e6ae03dd98f040af34166d157ba70726`.
Reports are transient under `/dev/shm/rpf-folder-construction-20261129/` in
`results-places-final-wpf` and `results-places-final-rpf`. These synthetic COM
results do not establish GTK's native errors or visible Shell behavior.

Two additional cases use an application-owned custom-place enumerator whose
disposal throws after either a successful first `AddPlace` or `E_FAIL`. Genuine
WPF 11 and the RPF Windows backend both propagate the exact disposal exception,
including after `E_FAIL`; each acquired enumerator is disposed once. On Windows,
both oracle and candidate passed all 11 cases without skips, using analyzer-enabled
fixture builds with zero warnings or errors. The candidate reused a framework
assembly whose linked PDB checksum matches the current `WindowsFolderDialog.cs`;
this is not a fresh full Windows framework build. Reports are under
`/tmp/rpf-disposal-oracle-wpf-20261129` and
`/tmp/rpf-disposal-oracle-rpf-20261129` in Fedora WSL. The tests use a fake COM
dialog and do not display a native window or establish GTK behavior.

An additional folder-dialog case supplies a path containing an unpaired UTF-16
surrogate followed by a valid directory. The WPF 11 fake-COM oracle and RPF's
Windows backend both omit the invalid place and add the later valid directory;
each passed all 12 cases. The two fixture builds had analyzers enabled and zero
warnings or errors. The RPF candidate reused the previously built framework
whose PDB matches current `WindowsFolderDialog.cs`. This tests an unresolved
path, not a real Windows filename containing an unpaired surrogate.

The fake dialog also supplies `SetDefaultExtension` for the file-dialog override.
Open and save dialog cases each skip an unresolved unpaired-surrogate place and
add the next valid place; for an existing path followed by NUL and an invalid
suffix, both add the prefix and then the next place. WPF 11 and the RPF Windows
backend each passed all 16 cases with no skips and analyzer-clean fixture builds.
The test invokes configuration only; it does not open a Shell dialog.

Fedora 45 WSL with the GA .NET 11.0.0 host additionally passed all 29 `GtkFolderCustomPlacesProbeTests` and the two empty/nonempty Windows-backend collection tests, without skips. This reused the existing `/home/rpf/rpf-sequential-changed-20261126/bin/RPF.Presentation.Tests/debug_net11.0/RPF.Presentation.Tests.dll` artifact from an earlier source snapshot, rather than rebuilding the current working tree. It does not verify current native GTK changes or the new Windows-only paired fixture on Linux. macOS was not verified.

These assertions establish configuration order and collection behavior. They do not establish visible Shell sidebar ordering, place navigation, modal dialog behavior, or Linux/macOS native UI parity. RPF's `WindowsFolderDialogConfigureTests.CustomPlaces` separately covers empty/nonempty enumeration, and `GtkFolderCustomPlacesProbeTests.Count` covers count-before-enumeration, empty lists, and count failure propagation without GTK windows. Linux native sidebar ordering remains under investigation.

On 2026-11-29, isolated Windows WPF 11 and RPF Windows-backend observations
also tested relative places. A unique folder name that existed only under the
process working directory was omitted; a unique folder on the user's local
desktop was resolved and passed to `AddPlace` while the process directory was
elsewhere. A later run also created a same-named folder in the process directory;
both implementations still selected the desktop folder. The assertion checks the
complete returned filesystem path, not only its leaf name. For the tested existing process-directory folder,
both `.\name` and `./name` propagated `ArgumentException` before either place
was added. A `desktop.ini` case additionally observed a Shell item with that
leaf name; the fake `AddPlace` accepts files and does not establish that a real
dialog would display it.

The four earlier relative cases each passed in both implementations in separate
processes, and the new `./name` case passed separately in both. After adding
the complete-path assertion, the desktop-folder case passed again in both.
Two further isolated cases passed for each implementation: both dot-prefix
forms raised `ArgumentException` when the named folder was missing. A separate
case also confirmed that an application enumerator's disposal exception replaces
the dot-path resolution error in WPF and the RPF Windows backend.
The final analyzer-enabled fixture builds had zero warnings or errors; the
ordinary suite passed 16 cases and intentionally skipped the five isolated
process-directory cases in each implementation. Run an isolated case by passing
its exact `--treenode-filter` shown in the test source, in a separate process.
The desktop-folder case creates and removes a uniquely named empty directory on
an ordinary local desktop, and retains it if the worker times out. The RPF
candidate reused the earlier source-built Windows backend, not a fresh full
Windows framework build. These results do not establish general Shell parsing or native
sidebar behavior. GTK and Cocoa have bounded handling for bare names and these
dot prefixes; other relative spellings beyond the cases below remain unverified.

For ordinary two-component relative paths, five isolated WPF 11 and RPF Windows
cases each passed: a backslash resolves the desktop child even with a matching
current-directory child, while a forward slash raises `ArgumentException` for
existing and missing desktop children. The test also covers a dotted child name.
The two analyzer-enabled fixture builds used the previously built RPF Windows
framework, and no native chooser was shown. GTK and the shared platform resolver
now implement these bounded forms; their managed test results and limitations are
recorded in [the mixed-place evidence](../FileDialogs/MixedCustomPlaces.md).

The same isolated oracle was extended to four-component paths and embedded
parent components. Both WPF 11 and the RPF Windows backend passed all nine
cases: an ordinary backslash path resolved to the desktop fixture despite a
matching process-directory path; the slash form raised `ArgumentException`;
the tested embedded `..` backslash path was skipped and the following place was
added; and the slash form raised `ArgumentException`. Both fixtures built with
analyzers enabled and no warnings or errors. The RPF fixture reused an earlier
framework assembly, and no native chooser was shown.

The isolated cases were extended to mixed separators, repeated separators and
embedded dot components. WPF 11 and the RPF Windows backend each passed all 19
cases. For the tested paths beginning with a slash separator, configuration
raised `ArgumentException` before adding a place. For the tested malformed paths
beginning with a backslash separator, it skipped that place and added the next
valid place. The normalized hierarchy existed under both Desktop and the process
directory. The analyzer-enabled fixtures built without warnings or errors; the
RPF fixture reused an earlier framework assembly. This fake-COM observation does
not establish general Shell parsing or native sidebar behavior.

On 2026-11-29, eight further isolated cases covered trailing separators on
relative custom places with an otherwise matching process-directory fixture.
For existing Desktop targets, `name\` and `name\child\` resolved to the
Desktop folder and then added the second place; missing targets were skipped.
`name/` raised `ArgumentException` (`0x80070057`) before any place was added,
regardless of target existence. `name\child/` was skipped and the second place
was added, regardless of target existence. For missing nested targets the Desktop
parent existed; for missing bare targets it did not. WPF 11.0.0 and the RPF
Windows backend each passed all eight exact assertions without skips, in separate
processes; both fixture builds enabled analyzers and reported zero warnings or
errors. The RPF fixture reused an earlier built framework assembly. No native
chooser was displayed. These observations do not establish general Shell path
parsing or native sidebar behavior. Run this group in its own process with
`--treenode-filter '/*/*/CustomPlaceConfigurationTests/TrailingSeparatorObservation'`.
On 2026-11-29, deeper trailing-separator assertions tested three- and
four-component relative paths. Each first separator (`\` or `/`), each ending
(`\`, `/`, `\\`, `\/`, or `/\`), and both existing and missing Desktop
targets were exercised. Remaining internal separators were backslashes. A
matching normalized target existed in the process directory in every case;
for a missing Desktop target its parent existed. A first `/` caused
`ArgumentException` (`0x80070057`) before any place was added. With a first
`\`, exactly one trailing `\` resolved an existing Desktop target; missing
targets and the other tested endings were skipped, allowing the second place.
WPF 11.0.0 and the RPF Windows backend each passed all 20 parameterized tests
(40 configurations) without skips. The private fixture builds enabled analyzers
and reported zero warnings or errors. RPF reused an earlier framework assembly;
these fake-COM tests did not display a native chooser.

Run each fixture in a separate Windows process on an ordinary local Desktop:

```powershell
dotnet run --project validation/CustomPlaceConfigurationOracle -c Release -- --treenode-filter '/*/*/CustomPlaceConfigurationTests/DeepTrailingSeparatorObservation' --minimum-expected-tests 20 --zero-tests-policy strict
dotnet run --project validation/CustomPlaceConfigurationCandidate -c Release -- --treenode-filter '/*/*/CustomPlaceConfigurationTests/DeepTrailingSeparatorObservation' --minimum-expected-tests 20 --zero-tests-policy strict
```

On 2026-11-29, a separate leading-parent fixture tested `..`, `..\`, `../`,
and unique names after either separator, with nested children, mixed separators,
and trailing separators. For named inputs the normalized process-directory
parent target existed; the distinct Desktop-parent target was tested both
present and absent. WPF 11.0.0 and the RPF Windows backend each passed all 25
cases without skips: each raised `ArgumentException` with HRESULT `0x80070057`
before the first `AddPlace`. Both private fixture builds enabled analyzers and
reported zero warnings or errors. RPF reused an earlier framework assembly;
the current `WindowsFolderDialog.cs` hash matches its documented source snapshot.
The candidate's coverage report was empty and provides no coverage evidence.
These fake-COM observations did not display a native chooser and do not establish
general Shell parsing or visible sidebar behavior.

Run the two fixtures in separate Windows processes on an ordinary local Desktop:

```powershell
dotnet run --project validation/CustomPlaceConfigurationOracle -c Release -- --treenode-filter '/*/*/CustomPlaceConfigurationTests/LeadingParentObservation' --minimum-expected-tests 25 --zero-tests-policy strict
dotnet run --project validation/CustomPlaceConfigurationCandidate -c Release -- --treenode-filter '/*/*/CustomPlaceConfigurationTests/LeadingParentObservation' --minimum-expected-tests 25 --zero-tests-policy strict
```
