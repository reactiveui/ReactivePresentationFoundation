# Mixed custom-place sidebar regression

On 6 December 2026, an isolated preview combining upstream commit
`3ed44bb930f388e39a84f26e6f078f5273ee9b79` with the local overlay built its
focused project on Windows and Fedora 45 with zero warnings or errors. Five
managed `OpenFolderDialogTests` passed on each system. The Windows coverage
run covered 22/64 lines and 15/40 branches of `OpenFolderDialog`; it did not
exercise a native chooser. On Fedora, isolated X11 and nested Weston Wayland
reached all four destinations and passed Home-row checks, but both failed the
custom-place ordering assertion. Receipts were
`/dev/shm/rpf-folder-multi-order-9yEj3E` and
`/dev/shm/rpf-folder-multi-order-iVNShd`. These preview results do not establish
native Windows behavior or visual parity.

An isolated Windows configuration oracle found that a relative custom-place
folder name resolves to the desktop folder even when an identically named folder
exists in the process directory. WPF 11 and the RPF Windows backend produced the
same full Shell item path. GTK and Cocoa now have a bounded change to anchor bare
names to the configured desktop; managed platform verification is described below.
The fake-COM result does not verify native sidebar display or navigation. See
the `CustomPlaceConfigurationOracle` row of the [validation catalog](../COHORTS.md).

The bounded GTK change passed 48 managed probe cases on Fedora 45 and 45 with
three Unix-only skips on Windows, from a fresh analyzer-clean Fedora Release
build. A subsequent reflection-based test against the production framework
passed on both systems: matching desktop and captured-current-directory folders
resolved to the desktop twice, preserving duplicates. Mtpunittestmcp inspected
the Fedora coverage report for that test: production `IsBareName` covered 1/1
line and 50% of branches; `ResolveDesktopName` covered 4/4 lines and 50% of
branches. The other probe assertions use a source-linked test copy. The shared platform
resolver and test project also built with zero warnings/errors; 37 managed
relative-place, preflight and place tests passed on Fedora. Mtpunittestmcp
reported 84/94 lines and 87/114 branches for the production `FolderDialogPlaces`
in that run. A simultaneous Windows run of the same output failed before
discovery with a `TypeLoadException` while Fedora coverage was instrumenting
the assemblies. Running Windows after instrumentation completed passed 32 cases
with five Unix-only skips. The failure is consistent with concurrent assembly
rewriting; runs sharing output must be serialized or isolated. macOS native panel
behavior and GTK native sidebar behavior have not been tested for this change.

For ordinary two-component relative names, the Windows WPF 11 and RPF Windows
configuration oracles resolve `parent\child` from the desktop, even with a
matching process-directory child, while `parent/child` raises
`ArgumentException` before adding a place. The slash failure was observed for
both existing and missing desktop children; dotted child names were also tested.
Both implementations passed five isolated cases. The RPF oracle reused an earlier
framework assembly, and neither oracle displayed a native dialog.

GTK and the shared platform resolver now handle these bounded two-component
forms. The Fedora Release builds passed with analyzers enabled and version
calculation disabled. GTK managed probe tests passed 53/53 on Fedora and 50 with
three Unix-only skips on Windows. Shared platform place/preflight tests passed
51/51 on Fedora and 46 with five Unix-only skips on Windows. The broader GTK
cases use a source-linked probe. A separate production-assembly test for bare
and nested desktop collisions passed 2/2 on each system; its Fedora report
covered all 3 lines and all reported branches of `IsSimpleNestedPath`, and
6/12 lines and 27.78% of branches of `ResolveDirectoryAtCapture`.
Mtpunittestmcp reported 6/6 lines and all
branches in the production shared resolver's `ResolveSimpleNestedPlace`, and
5/5 lines and 92.86% of branches in `IsSimpleNestedPlace`. These managed tests
do not establish native GTK sidebar, macOS panel, or general Shell path grammar
parity; other relative forms remain under investigation.

The isolated Windows oracle subsequently covered ordinary four-component and
embedded-parent paths. WPF 11 and the RPF Windows backend each passed all nine
cases: the ordinary backslash form selected the desktop child, the tested
backslash `..` form skipped that place and continued, and the corresponding
forward-slash forms raised `ArgumentException`. The RPF oracle reused an older
framework build; neither oracle displayed a native chooser.

GTK and the shared resolver now handle ordinary paths of greater depth and the
tested embedded-parent forms. Analyzer-enabled Fedora Release builds completed
without warnings or errors, with version calculation disabled. GTK managed
probe tests passed 56/56 on Fedora and 54 with two Unix-only skips on Windows;
the shared platform suite passed 61/61 on Fedora and 56 with five Unix-only
skips on Windows. The tests retain absolute Unix symlink traversal and relative
initial-hint coverage. Mtpunittestmcp reported 8/10 lines and 80% of branches
for the production GTK classifier, and 8/8 lines and all reported branches for
the production shared nested-place resolver. Deep GTK regression cases use a
source-linked probe; the production reflection test exercises shallower paths.
The source checksums matched the tested implementation before subsequent
comment-only clarifications.
Further isolated WPF 11 and RPF Windows fake-COM tests cover mixed and repeated
separators and embedded dot components: all 19 cases passed for each backend.
The tested malformed paths whose first separator is a backslash were skipped;
the tested paths whose first separator is a slash raised `ArgumentException`.
GTK and the shared resolver implement these observed forms. The analyzer-enabled
Fedora Release platform build completed with zero warnings or errors, with version
calculation disabled. Shared platform place/preflight tests passed 73/73 on
Fedora and 68 with five Unix-only skips on Windows. Mtpunittestmcp reported
4/4 lines and 91.67% of branches in production `IsObservedNestedPlace`, and
10/10 lines and all reported branches in `ResolveSimpleNestedPlace`. The fresh
analyzer-enabled Fedora Release presentation build also completed without
warnings or errors, with version calculation disabled. GTK probe tests passed
64/64 on Fedora and 62 with two Unix-only skips on Windows. Mtpunittestmcp
reported 8/10 lines and 80% of branches for the production GTK classifier;
the malformed-backslash skip line was not covered in that run. A subsequent
analyzer-clean Fedora Release build extended the mixed and embedded-parent cases
to invoke the production framework probe in both file and folder modes. The
focused suite passed 64/64 on Fedora and 62 with two Unix-only skips on Windows.
Mtpunittestmcp reported 9/10 lines and 90% of branches for the production GTK
classifier, including the previously missed skip line. The checks use reflection
and do not display a chooser. Other Shell
grammar, including other trailing separators and colon
forms, remains open, as do native GTK and macOS panel behavior.

An isolated eight-case WPF 11 configuration oracle and RPF Windows candidate
subsequently agreed on trailing separators: tested Desktop names and children
ending in a backslash resolved when present and were skipped when missing; a
bare name ending in a slash raised `ArgumentException`; a backslash-nested name
ending in a slash was skipped. Matching paths existed in the working directory.
The candidate reused an older framework assembly and neither run opened a native
chooser. GTK and the shared platform resolver now handle these bounded forms.
Fresh analyzer-enabled Fedora Release builds succeeded with version calculation
disabled. The shared suite passed 80/80 on Fedora and 75 with five Unix-only
skips on Windows; GTK probes passed 72/72 on Fedora and 70 with two Unix-only
skips on Windows, including production-assembly checks in file and folder modes.
Mtpunittestmcp reported 6/6 lines and 83.33% of branches for the production
shared trailing resolver and 3/3 lines and all reported branches for the GTK
trailing classifier. Other trailing forms and native panels remain unverified.

The isolated oracle was extended to three- and four-component paths, both
first separators, five separator endings and existing or missing Desktop
targets. WPF 11 and the RPF Windows backend each passed 20 tests covering 40
configurations. A first slash raised `ArgumentException`; a first backslash
with one final backslash resolved an existing Desktop target, and the other
tested endings were skipped. The candidate reused an earlier framework build;
the fake dialog did not display native UI. GTK and the shared resolver now
classify these paths by their components instead of limiting the trailing form
to two components. The analyzer-enabled Fedora Release platform build passed
with version calculation disabled; its focused suite passed 85/85 on Fedora and
80 with five Unix-only skips on Windows. Mtpunittestmcp reported 10/10 lines
and 91.67% of branches for the production shared trailing resolver. Other Shell
grammar and native panel behavior remain unverified.

The GTK worker also now keeps Desktop lookup and captured-directory failures
outside the malformed-filesystem-path catch. Focused tests inject argument,
unsupported-operation and path-length lookup failures and check that the same
exception is delivered before later places, including through the production
probe in file and folder modes. They also cover a deferred argument failure for
the captured process directory. The final analyzer-enabled Fedora Release
presentation build passed with version calculation disabled; the managed GTK
suite passed 84/84 on Fedora and 82 with two Unix-only skips on Windows.
Mtpunittestmcp reported 5/5 lines and all reported branches in the production
trailing classifier. These injected lookup failures have not been compared with
WPF and do not establish native chooser behavior.

For leading-parent custom places, isolated WPF 11 and RPF Windows fake-COM
configuration fixtures each passed 25 cases, including `..`, both separator
styles, nested and mixed paths, trailing separators, existing and missing
Desktop-parent targets, and a matching process-directory-parent target. Every
tested form raised `ArgumentException` before adding a place. The RPF fixture
reused an earlier framework build; no native dialog was shown. GTK and the
shared resolver now reject these custom-place forms before filesystem work.
Absolute Unix places and relative initial-directory hints retain physical parent
traversal; their focused tests remain in the suite. Analyzer-enabled Fedora
Release builds passed with version calculation disabled. Shared tests passed
93/93 on Fedora and 88 with five Unix-only skips on Windows; GTK tests passed
92/92 on Fedora and 89 with three Unix-only skips on Windows. Mtpunittestmcp
reported all three lines and all branches in each production leading-component
classifier. The tests do not establish native panel or visual parity.

`RPF_CUSTOM_PLACES_FOCUSED_TESTS=1`, together with the existing native-dialog isolation
guards, now includes four interleaved shortcuts: a literal `z-first` directory,
`RoamingApplicationData`, a literal `a-last-λ %` directory, and `LocalApplicationData`.
The two known folders resolve to isolated fixture directories. The scenario checks
GTK's installed shortcut list independently from the actual sidebar list-box rows.
It selects and activates every native row, verifies each navigation, clicks Select
once, and checks the accepted path and exactly one `FolderOk` callback. The displayed
row sequence must match collection order. It waits for a complete unique set of
rows, not for the desired ordering, and reports the actual sequence on failure.

This remains a failing regression, not a completed parity claim. On Fedora 45 with
GTK `3.24.52-6.fc45` and Weston `15.0.1-3.fc45`, isolated X11 and headless Wayland
sessions exhibited different display orders while the installed shortcut list
retained collection order. One earlier instrumented X11 run passed. Fresh runs
observed, among other permutations, `z-first`, `known-folder`, `b-local-data`,
`a-last-λ %` on X11 and `a-last-λ %`, `known-folder`, `b-local-data`, `z-first`
on Wayland. All four native row navigations succeeded in requested order.

The GTK source explains why API insertion order does not by itself establish
displayed order: asynchronous shortcut metadata queries create `PLACES_BUILT_IN`
rows with an order index, while the sidebar comparator uses that index for
bookmarks but not for these built-in rows. See
[GtkPlacesSidebar](https://github.com/GNOME/gtk/blob/gtk-3-24/gtk/gtkplacessidebar.c),
particularly `on_app_shortcuts_query_complete`, `list_box_sort_func` and
`gtk_places_sidebar_add_shortcut`. The activation driver must select the row before
emitting `row-activated`, because GTK's handler reads the selected row.

[WPF CommonItemDialog](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/CommonItemDialog.cs)
enumerates `CustomPlaces` and calls `AddPlace` with `FDAP.BOTTOM`. That source
baseline establishes the order of Shell API calls; it does not establish actual
visible Windows Shell ordering. This investigation did not exercise Windows Shell,
physical input, a screen reader, macOS, or visual parity. Headless Weston had no
input seat and emitted the existing GDK seat diagnostics.

A later [native WPF 11 sidebar oracle](../OpenFolderSidebarNativeOracle/README.md)
observed three existing literal folders in their insertion order for two different
sequences on this Windows machine. It samples real Shell UI Automation rows, but
does not establish behavior for known folders, physical input, accessibility tools,
or other Windows configurations. The GTK displayed-order regression remains open.

No production workaround is included. Serial shortcut installation still rebuilds
and asynchronously queries GTK's sidebar. Replacing GTK's private row comparator
or rearranging its private children would need lifecycle and native behavior
verification. An RPF-owned ordered shortcut control would change presentation and
requires an explicit design decision.

GTK documents that [`gtk_places_sidebar_add_shortcut`](https://docs.gtk.org/gtk3/method.PlacesSidebar.add_shortcut.html)
adds distinct locations to the sidebar's shortcut list in call order. The failing
observation is the rendered row order after asynchronous metadata resolution;
the installed list itself retained call order. The public
[`GtkFileChooser` shortcut API](https://docs.gtk.org/gtk3/method.FileChooser.add_shortcut_folder.html)
does not provide a displayed-row reorder operation. An extra chooser widget could
provide a separate ordered control, but would change placement and needs comparison
with the actual Windows Shell and accessibility behavior before adoption.

Separately, the GTK installation path now captures a synchronous false result and
its optional `GError`, copies its domain, code and message into an exception, and
frees the native error. A false result without an error also fails explicitly.
If releasing the error throws, the installation and release failures are both
retained. The source-linked TUnit suite passed six cases on Fedora 45, including
a genuine GLib-allocated error released by the production `g_error_free` import.
On Windows five portable cases passed and the Linux-only GLib case was skipped.
The focused analyzer build and a compile of the native declarations with the
actual delegate call both passed with zero warnings or errors. These tests inject
the add-call outcome and do not run a GTK chooser. A false result
after reentrant owner cancellation currently propagates the native failure;
that precedence and the mapping of duplicate, invalid and operational errors
against Windows Shell remain unverified. This change does not fix row ordering.

A separate fresh Fedora 45 Release `net11.0` PresentationFramework build and its
project dependencies completed with zero warnings or errors, with analyzers and
source generators enabled and outputs isolated under
`/tmp/rpf-shortcut-framework-PsOBTPjF`. Version calculation was disabled after
an earlier attempt stalled in Git status on the Windows-mounted checkout, so this
does not validate release versioning. The built assembly's linked portable PDB
contains SHA-256 document checksums matching the current `GtkFileDialog.cs`,
`GtkShortcutInstaller.cs`, and `NativeMethods.cs`. This is compilation evidence,
not a native-dialog run or a Windows production build.

The focused suite also loads that compiled framework via a build-time reference
and invokes its internal shortcut installer with a real GLib error and the
framework's `g_error_free` import. The copied framework DLL and original build
output both have SHA-256
`137afd02dd5a4f03c0b79457f0979d0f966bb45eb5b5830ded7acd4aa3ae01a2`.
On Fedora the seven tests passed with the framework's dependency manifest and
NuGet probing path supplied to `dotnet exec`; on Windows the five portable tests
passed and both Linux integration tests skipped. The actual native chooser call
is still injected. An initial coverage-instrumented run failed to load
`System.IO.Packaging` in its spawned process; a conditional package reference
resolved that dependency. A subsequent instrumented Fedora run passed all seven
tests. Mtpunittestmcp reports 19/24 lines and 8/12 branches for the production
`GtkShortcutInstaller` in that report; this is not chooser coverage.
The focused test project takes `RPFProductionFrameworkPath` at build time and
the test is enabled by `RPF_PRODUCTION_ASSEMBLY_TEST=1`. The corrected test
dependency graph also ran the instrumented suite without the earlier explicit
framework `.deps.json` and package-probing command-line options.

The caller disposes the custom-place enumerator in `finally`, so a disposal or
caller-bridge failure can replace an earlier setup exception. A Windows fake-COM
oracle now establishes that WPF propagates the caller's disposal exception after
either successful `AddPlace` or `E_FAIL`; RPF's Windows backend matches both
cases. This does not test the GTK caller bridge or GTK failure precedence.
The native GTK iteration fixture now includes a resolver failure followed by an
application enumerator-disposal failure, including owner-thread assertions. It
has not been run after this change: host C: free space remains below the existing
native-test guard. The fake-COM oracle's `AddPlace` failure and this GTK resolver
failure are different operations.
The Fedora Release `net11.0` presentation test project and its dependencies
subsequently built with analyzers and generators enabled, zero warnings/errors,
and version calculation disabled. Its linked PDB matches the updated native
iteration source. In the same assembly, 29 managed custom-place probe cases
passed on Fedora; 26 passed and three Unix-only filesystem cases skipped on
Windows. These managed probes do not execute the new native iteration case.

The folder-place probe now skips a path that cannot be represented by Unix UTF-8
and continues to later places. The WPF 11 fake-COM folder oracle separately
observed an unpaired-surrogate path being skipped before a valid directory. The
check is limited to the validation's encoding failure; exceptions from place
resolution and filesystem callbacks continue to propagate. At that stage,
file-dialog mode retained its earlier complete-path validation. Fedora 45 passed 30 folder-probe
and 10 file-probe cases from a fresh Release build; Windows passed 27 folder
cases with three Unix-only skips and all 10 file cases. The framework and test
assembly PDBs match the current probe and test source files. Version calculation
was disabled, and neither a native GTK chooser nor a macOS panel was tested.
An instrumented Fedora run passed 30 cases, but its report recorded zero hits
for the framework probe: those cases use a source-linked copy in the test
assembly. The report therefore does not establish production-probe coverage.

The shared `FolderDialogPlaces` resolver used by Cocoa preflight now applies the
same skip to unrepresentable optional places. A malformed path cannot alias an
existing replacement-character directory, and subsequent valid places and later
enumeration failures remain observable. A fresh Fedora Release `net11.0`
`RPF.Platform` and test-project build passed with analyzers and generators
enabled and version calculation disabled. Against that assembly, 40 focused
managed tests passed on Fedora; 34 passed and six Unix-only cases skipped on
Windows. The production PDB checksum matches the current `FolderDialogPlaces.cs`,
and the test output's platform DLL matches the build output by SHA-256. In an
instrumented Fedora validation run, Mtpunittestmcp reported 5/5 lines and all
reported branches covered for `IsRepresentable`. These results do not establish
native Cocoa panel behavior, a macOS build, or Native AOT execution.

Subsequent WPF 11 fake-COM tests found the same custom-place behavior in both
open and save file dialogs: an unresolved unpaired-surrogate path is skipped,
and a path containing NUL uses the existing prefix before it. The matching RPF
Windows backend produced the same calls, with all 16 oracle cases passing in each
implementation. The GTK file-place probe now applies those observed rules as
well, while retaining its separate captured-directory error handling. A native
GTK test has been extended for both dialog types but has not yet run because
host disk space remains below its guard.

After this change, the Fedora Release framework and presentation test project
built with analyzers and generators enabled, zero warnings/errors, and version
calculation disabled. Source-linked folder-probe tests passed 33/33 on Fedora
and 30 with three Unix-only skips on Windows. File-probe tests passed 12/12 on
both systems; two of these invoke the probe inside the actual built framework,
using injected filesystem checks rather than a chooser. Mtpunittestmcp inspected
the instrumented Fedora file-probe run: the production probe had 81/110 lines
and 43/90 branches covered, including 5/5 lines and all reported branches in
the encoding check. The PDBs match the current probe and native-test sources.

Upstream GTK 3.24.52's standard `GtkFileChooserWidget` implementation calls the
sidebar add operation and returns true without using the error output. Sidebar
metadata lookup happens asynchronously and its failure is not returned through
that call. See the [chooser implementation](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkfilechooserwidget.c#L5851-L5861)
and [sidebar source](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkplacessidebar.c).
Therefore requesting `GError` alone would not establish that a shortcut became
visible or reveal every filesystem error. This is a source finding, not a test of
the installed Fedora GTK build or a WPF error-equivalence result.

Release `net11.0` focused fixtures compiled with zero warnings/errors on Windows
and Fedora, reusing earlier source-built framework dependencies in separate
artifact directories. Twelve managed `FolderDialogDemoTests` passed on Windows.
The passing X11 coverage report was inspected with Mtpunittestmcp; this focused
scenario covered 84/104 lines and 62/90 branches of `GtkFolderCustomPlacesProbe`.
These results are fixture compilation and focused runtime evidence, not a fresh
full solution build or Native AOT certification.

On 6 December 2026, a fresh Fedora 45 `net11.0` focused build passed with zero
warnings or errors. A stale fixture expectation for a relative space-named
folder was corrected to use the absolute directory created by the test. Two
isolated X11 custom-place runs then produced one pass and one displayed-order
failure; a nested Weston Wayland run also failed the displayed-order assertion.
In the failing runs all four shortcut navigations reached the requested folders.
The X11 and Wayland runs used independent PID, mount and network namespaces,
isolated XDG state and an authenticated private display. Their retained receipts
are under `/dev/shm/rpf-folder-multi-order-UIjRtH`, `-0kJO0u` and `-ilajsQ`.
This confirms the ordering regression against the current source build; it does
not establish visual parity, physical input behavior or macOS behavior.

The native mixed-place scenario now also toggles the chooser's own
`show-desktop` setting and restores it, causing GTK to rebuild the sidebar.
It samples the complete shortcut rows again before activating every destination.
Against the fresh Fedora source build on 6 December 2026, isolated X11 and
nested Weston Wayland both retained successful navigation but failed the
displayed-order assertion; the X11 observation changed order again after the
rebuild. The retained runs are `/dev/shm/rpf-folder-multi-order-cXeav4` and
`/dev/shm/rpf-folder-multi-order-axVqoj`. This is a test of chooser-local
rebuilding, not a production ordering repair or a full bookmark/volume test.
The focused project also built on Windows using the .NET 11.0.100 release SDK
with zero warnings or errors. Five managed `OpenFolderDialogTests` passed there;
Mtpunittestmcp reported 22/64 production `OpenFolderDialog` lines covered by
that run. These managed cases do not execute the GTK ordering test or establish
Windows native chooser or visual parity.

The mixed-place fixture also checks that the chooser's Home row is present both
before and after the forced rebuild. On 6 December 2026, a fresh focused Fedora
build passed with zero warnings or errors. Isolated X11 and nested Weston runs
both passed the Home-row and navigation assertions, then failed the custom-place
ordering assertion. Receipts are `/dev/shm/rpf-folder-multi-order-fcmlm3` and
`/dev/shm/rpf-folder-multi-order-l4CwEj`. The fixture reads the GTK list-box row
sequence; it does not independently measure row visibility or screen coordinates.
The WPF oracle's physical-order observations cover three literal directories in
two sequences, not the GTK fixture's mixed literal and known-folder inputs.
The updated focused project also built on Windows with zero warnings or errors;
the GTK-specific assertions were not executed on Windows.

After fast-forwarding `main` to `3ed44bb930f388e39a84f26e6f078f5273ee9b79`
and restoring the local changes, fresh focused builds passed with zero warnings
or errors on Windows and Fedora 45. Five managed `OpenFolderDialogTests` passed
on each; the Windows report covered 22/64 lines and 15/40 branches of the
production `OpenFolderDialog`. In isolated native Fedora runs, X11 passed the
mixed-place test once, while nested Weston Wayland failed its initial row-order
assertion after all four destinations navigated successfully. The retained
receipts are `/dev/shm/rpf-folder-multi-order-ZJsHQe` and
`/dev/shm/rpf-folder-multi-order-9SpZ1j`. The single X11 pass does not resolve
the intermittent ordering issue seen in previous runs.

After the next upstream update to `a07cc8a6e88fbe5fa2f1cc4680dfb5e0ad01162c`,
fresh focused Windows and Fedora `net11.0` builds again passed with zero warnings
or errors, and five managed `OpenFolderDialogTests` passed on each. A nested
Weston Wayland run still failed the custom-place row-order assertion after all
four destinations navigated; its receipt is
`/dev/shm/rpf-folder-multi-order-YCsIGZ`. No native Windows visual comparison
or GTK ordering fix is established by these checks.

The isolated runner also supports `custom-places-bookmarks`, which seeds two
private GTK bookmarks before starting the test process. The mixed-place test
checks their row order before and after the chooser-local rebuild and activates
both bookmark rows before activating the four custom places. On 6 December
2026, the nested Weston run passed this scenario. The X11 run navigated both
bookmarks and all four custom places and passed the bookmark and Home checks,
but failed the initial custom-place ordering assertion. Receipts are
`/dev/shm/rpf-folder-multi-order-sNVRXY` and
`/dev/shm/rpf-folder-multi-order-Ec3GK9`; an X11 run without seeded bookmarks
also failed the ordering assertion (`/dev/shm/rpf-folder-multi-order-5Ey3En`).
The test emits GTK's row-activated signal; it does not establish physical
keyboard interaction, bookmark edits or full accessibility behavior.

Against the fresh Fedora 45 focused build of the working checkout based on
`693ce537c`, the seeded-bookmark scenario failed its initial custom-place
ordering assertion under both isolated X11 and nested Weston Wayland. Both
runs navigated the two bookmarks and all four custom places. X11 also observed
a different custom-place order after the chooser-local rebuild; Wayland's
post-rebuild order matched the requested sequence in this run. The receipts are
`/dev/shm/rpf-folder-multi-order-bhMwbc` and
`/dev/shm/rpf-folder-multi-order-29iD0l`. These observations reproduce the
ordering problem; they do not test physical input or establish a repair.

An isolated Fedora 45 native chooser scenario now tests one Unicode custom
place independently of ordering. Under `G_FILENAME_ENCODING=UTF-8`, its label,
URI, navigation, callback and accepted folder matched on X11 and nested Wayland.
Under `G_FILENAME_ENCODING=ISO-8859-1`, navigation and accepted paths still
matched, but the label `é-lambda-λ %` appeared as `Ã©-lambda-Î» %` on both
backends, so the final label assertion failed. The UTF-8 receipts are
`/dev/shm/rpf-folder-multi-order-S3xl5d` and `-dH3udL`; the Latin-1 receipts
are `/dev/shm/rpf-folder-multi-order-xPr9QH` and `-8RcQ2V`. The tests use
programmatic GTK row activation and do not establish physical input, other
filename encodings, or a fix.
An additional covered UTF-8 X11 run passed without skips; Mtpunittestmcp
reported 6/24 lines and 2/12 branches of the production
`GtkShortcutInstaller.Install` method. Its receipt is
`/dev/shm/rpf-folder-multi-order-1Wd0a8`.

A separate native GTK 3.24.52 X11 experiment tested an add-signal observer
that rewrites a matching row's private `label` property. It corrected the
isolated Unicode label while retaining its URI, but when the shortcut targeted
the home folder it also changed GTK's built-in `Home` row to the folder's
basename. The same home-folder control without the observer retained `Home`.
The experiment did not use the RPF chooser, did not verify accessibility or
sidebar rebuilds, and was not adopted as a production fix. GTK exposes no
public label argument on application shortcuts, and a matching URI alone does
not identify an application-owned row. The temporary probe source is
`C:/Temp/rpf-gtk-encoding-probe.c`.

A standalone Fedora 45 GIO control queried `standard::display-name` for the
same kind of UTF-8-named directory without loading RPF or a GTK chooser. With
`G_FILENAME_ENCODING=UTF-8` it returned `é-lambda-λ %`; with
`G_FILENAME_ENCODING=ISO-8859-1` it returned `Ã©-lambda-Î» %`. GTK 3.24's
sidebar obtains shortcut labels from that GIO attribute. This separates the
native filename-display policy from the correct raw-path navigation shown
above; it does not establish WPF visual parity or fix the displayed label.
The GLib charset documentation notes that Unix filenames may use arbitrary byte
encodings: https://docs.gtk.org/glib/func.get_filename_charsets.html. Passing
a Latin-1-transcoded path would change the filesystem bytes and cannot encode
all Unicode names. GTK's public shortcut API has no label argument:
https://docs.gtk.org/gtk3/method.FileChooser.add_shortcut_folder.html.
The temporary control source is `C:/Temp/rpf-gio-display-control.c`.

A separate GTK-only X11 control on Fedora 45 created a `GtkPlacesSidebar`,
registered three local directories through `gtk_places_sidebar_add_shortcut`,
and read both `gtk_places_sidebar_list_shortcuts` and the sidebar row order.
Across five fresh processes, the registered order was 0, 1, 2 every time; the
observed row order was 0, 2, 1 in four runs and 0, 1, 2 in one run. This control
used no RPF code, and its row inspection relied on GTK 3's private widget tree;
it does not prove physical visibility, behavior of other GTK versions or Wayland.
The temporary source is `C:/Temp/rpf-gtk-order-control.c`. GTK 3.24 queries
application shortcut metadata asynchronously and its internal sort does not
compare their supplied indices, as seen in its
[sidebar source](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkplacessidebar.c).
This identifies a native contributor to the ordering gap, not a parity fix.


On 8 December, a separate Fedora 45 GTK 3.24.52 probe under Xvfb created a
folder chooser and called `gtk_file_chooser_add_shortcut_folder` twice for the
same new temporary directory, once for a nonexistent path, and twice for the
home directory. Each call returned true without a `GError`. The scratch source
is `C:/Temp/rpf-gtk-shortcut-probe.c`. This checks synchronous return values in
one environment only; it does not establish displayed rows, asynchronous
failures, cancellation precedence, or Windows Shell parity. The proposed installer
still needs those mappings before its exception behavior is integrated.

A fresh Fedora 45 .NET 11 Release build on 8 December passed the isolated X11
custom-places, UTF-8 encoding and single-dot scenarios (one test each, no
skips). The same build passed UTF-8 encoding and single-dot under nested Weston
Wayland, but failed the mixed custom-place displayed-order assertion under
Wayland: all four shortcuts navigated to their requested targets, while displayed
order differed before and after the sidebar rebuild. Each scenario used the
existing isolated launcher and synthetic GTK actions. Focused receipts,
including the failure, source binary hashes and isolation details, are retained
under `artifacts/gtk-places-20261208`; the full volatile receipts are under
`/dev/shm/rpf-folder-multi-order-*`. This is current uncommitted candidate
behavior and does not establish visual or Windows Shell parity.

Repeating the same fresh .NET 11 custom-place fixture produced an X11 ordering
failure and a second nested-Weston Wayland ordering failure. In both runs all
four shortcuts navigated to the requested targets; the displayed order differed.
This makes the X11 result one pass and one failure, and the Wayland result two
failures, for this build. Matching receipts are under
`artifacts/gtk-places-20261208/{x11,wayland}-custom-repeat`. GTK 3.24.52
[creates shortcut rows asynchronously and rebuilds them on sidebar updates](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkplacessidebar.c);
its private comparator does not order those rows by their stored shortcut index.
A selective comparator cannot safely treat built-in rows as equal to every
shortcut while also imposing an order between shortcuts, because that relation
is not transitive. No RPF-side fix has been established by these observations.

An isolated source-build experiment used upstream GTK 3.24.52 with a new private
application-shortcut place type and a comparator that groups those rows after
other Computer-section rows and orders them by their stored indices. It did not
replace installed GTK or change RPF. The same fresh Fedora 45 .NET 11 fixture
passed three mixed-place, one seeded-bookmark, one Unicode and one single-dot
scenario on each of X11 and nested Weston Wayland (12 tests, no skips). Loader
diagnostics confirmed the experimental GTK library in the first run on each
backend; each launcher recorded the library hashes. The source patch, launcher
and receipts are under `artifacts/gtk-places-20261208/experimental`.

This is a bounded hypothesis check, not a production fix: the experimental
upstream build differs from Fedora's packaged build beyond this patch, and URI
collisions, duplicate or disappearing shortcuts, live volume and bookmark
changes, keyboard/AT-SPI behavior, licensing, packaging and visual parity have
not been verified. No safe RPF-side integration or deployment strategy has yet
been established. GTK's [sidebar implementation](https://github.com/GNOME/gtk/blob/3.24.52/gtk/gtkplacessidebar.c)
creates application rows asynchronously and rebuilds them on updates.