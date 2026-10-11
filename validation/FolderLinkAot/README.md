# Folder-link Native AOT validation

On Fedora 45 at `a284adfe`, a fresh strict Native AOT publish of this source-linked fixture passed 462 tests with
16 platform-specific or opt-in skips. A separate isolated X11 run with `RPF_GTK_RECENT_LAUNCH_TESTS=1` passed all
15 GTK recent-launch cases. These runs do not verify the complete folder dialog, Windows, native macOS, or visual parity.
At `dc214a3a`, the three descriptor-zero tests also passed in separate Native AOT processes, as did the GTK
recent-history changed-signal test on an isolated X11 display.

The linked Cocoa selection checks accept existing unreadable typed or native selections, including symbolic links and multi-selection, and a target that becomes unreadable during link resolution. The GTK acceptance, Cocoa permission, acceptance-race and acceptance-probe suites passed 83 cases as an unprivileged user in a strict Fedora 45 Native AOT publish. This verifies source-linked managed logic on Linux, not native AppKit execution or full folder-dialog AOT support.

The shared existence check has blocked-operation cancellation tests for both found and missing results. A filesystem call already in progress cannot be interrupted.

The GTK typed-name resolver also discards results when cancellation occurs during a path lookup. Six cases cover found and missing results for one or multiple names; the complete 43-case GTK acceptance-probe suite passes in managed and strict Native AOT runs on Fedora 45. These source-linked tests do not reproduce a blocked lookup in a native chooser, and Windows execution remains unverified.

The directory-hint tests also block an existence lookup, cancel it, and check that both found and missing results are discarded. The 16 root-probe cases and 90 GTK hint and Cocoa preflight cases passed as an unprivileged user in a strict Fedora 45 Native AOT publish. An initial run exhausted disk space while native build intermediates were present; after those intermediates were removed, the same native executable passed. Windows and native AppKit execution remain unverified.

The linked separator tests cover equivalent folder notifications, child and multiselection recognition, name formatting,
filesystem roots and Unix symbolic-link selection with repeated trailing separators. They do not exercise native AppKit.

The linked folder-history tests cover cached external observations, storage outages, failed writes, cancelled reads,
and both completion orders for overlapping reads and local writes. Overlapping reads leave the existing fallback
unchanged because their storage sample order is unknown. A read crossing an accepted local write returns the local
directory; an uncontended later read can observe an external update. Native macOS dialog persistence remains unverified.

The linked history-stream tests also check that cancellation during a partial read prevents another read, and that
uncancelled short reads retain a complete UTF-8 path. Both passed in a strict Linux x64 Native AOT publish; the focused
history-store suite passed on Windows and Linux managed runtimes. An operating-system read or open already in progress
cannot be interrupted. Native macOS execution was not verified.

Linux FIFO tests cover a state FIFO both without a writer and with an idle writer. An additional descriptor-zero test
must run alone in a fresh Linux process with `RPF_HISTORY_CLOSED_STDIN_TESTS=1`; it temporarily closes and restores
standard input. It verifies that opening a normal state file when descriptor zero is available still reads and closes it.
These cases passed in the Linux x64 Native AOT fixture. The native macOS open flags have not been exercised on a Mac.

This focused TUnit fixture links the production Unix path, folder-selection, GTK acceptance worker, GTK hidden-file reader, Finder metadata parser and consistency checks, root-probe, initial-directory resolution, custom-place preparation, Cocoa startup preflight, watcher-monitor, watch-preparation and bounded cleanup-worker code. It checks symbolic-link resolution and typed parent traversal, acceptance validation and cancellation, literal GTK hidden-file policy and metadata fallbacks, Finder metadata parsing and simulated read races, discovers an existing folder root and resolves a relative root against its captured startup directory, resolves an initial-directory fallback, prepares GTK custom places in order through a symbolic-link parent while skipping a missing intermediate, and resolves relative places against the earlier captured startup directory, and stops GTK collection callbacks when the owner closes, resolves a remembered folder and a matching custom place through the Cocoa preflight, and checks staged hint, root, name and place ordering, owner-thread per-place iteration, abandonment of blocked shortcut resolution and cooperative root cancellation, verifies that watcher cleanup can run on a worker, and prepares a filesystem watch with identity samples while dynamic code is unavailable.

The file-dialog hint worker and its 28 focused cases also run in this fixture. Windows and Linux managed runs and a strict Linux Native AOT run passed. These tests cover the worker rather than the complete native dialog; macOS execution remains unverified.

The file shortcut worker's 10 focused cases passed on Windows and Linux managed runtimes and under Linux Native AOT. They cover file-specific path validation, captured working directories, deferred failures and cancellation; they do not establish Native AOT support for the complete chooser.

After adding device/inode checks for the GTK hidden-policy pathname fallback, the Linux Native AOT executable passed 67 tests with four platform-specific skips. The fallback can still open a replacement special device before comparing identities.

The focused fixture also exercises ordered Cocoa history commits, queued cancellation and worker failure delivery. Portable dispatcher tests cover owner closure during a blocked write. Two blocked history workers can delay later commits, same-client writes retain enqueue order, pending work is not capacity-bounded, and an in-flight write can still persist after closure; native Cocoa execution remains unverified.

The linked shared history cancellation tests passed all three cases in a strict Linux x64 Native AOT publish. They cover a read cancelled before storage and abandoned disk samples before and after a failed-write recovery baseline is established. The GTK probe and native dialog are not exercised by those three cases.

The fixture also checks detached Cocoa name-state snapshots, stale input matching, bounded acceptance-worker cancellation, invalid selection reconciliation and worker error delivery under Linux Native AOT; the latest focused executable passed 80 tests with four platform-specific skips. Managed dispatcher tests cover stale and blocked validation, owner closure and error propagation. Native Cocoa panel behavior remains unverified.

Focused detached-acceptance tests also cover an initial resolved-alias target outside the displayed folder and mixed current-folder selections before their notifications. They pass under Linux Native AOT using synthetic paths; AppKit notification ordering and alias resolution still require native macOS verification.

The fixture also tests nested, independently scoped Cocoa owner-close guards; the Linux Native AOT executable passed 81 tests with four skips. The AppKit delegate and native event handling require a macOS host and have not been exercised by this fixture.

The portable bounded event-pump tests exercise continuous and empty event sources; the Linux Native AOT executable passed 83 tests with four skips. Actual AppKit event delivery requires native macOS verification.

The fixture links the Cocoa modal pump and panel-work slice and tests shutdown across a nested modal, stopping accessory updates on shutdown, and deferred callback failures under strict Linux Native AOT. The full fixture previously passed 112 tests with six platform or opt-in skips; the four panel-work tests also pass in the updated fixture. These tests use simulated modal state; AppKit execution and full dialog Native AOT support remain unverified.

The GTK recent-launch test is opt-in: run the published fixture under an isolated Xvfb display with `RPF_GTK_RECENT_LAUNCH_TESTS=1` and filter for `GtkRecentLaunchTests`. It uses a private bookmark file and a test-owned executable to check native GTK and GIO argument handling, including the production command builder. The separate live-chooser test checks the persisted registration but is not part of this focused fixture.

With a plain item URI and a percent-containing fixed launch argument, the direct GTK consumer previously received a doubled percent. The source-linked Native AOT fixture now passes all 16 recent-launch cases on Fedora 45 X11, including the corrected direct and GIO paths and an unsafe-prefix fallback. Managed runs also passed the 16 cases on X11 and headless Wayland. The fixture does not establish full-framework Native AOT, desktop activation, macOS or visual parity.

The native launch characterization also checks the literal-URI alternative with a file supplied to GIO: both the stored URI and the supplied file reach the application as separate arguments. It therefore does not establish a general replacement for the bookmark placeholder.

The launch capture distinguishes zero arguments from an explicitly empty argument. A deferred URI placeholder yields no
argument when the launcher supplies no file; when it supplies the file, the tested GIO path passes its decoded local path.

The fixture also covers conservative Linux launch-prefix parsing and nonblocking preparation, including retries, a blocked reader, relative managed-entry operands and reading the running Native AOT process identity. It checks bookmark-safe argument and application-name validation, plus a quoted fallback through GTK/GIO. With the GTK launch test enabled under Xvfb, the strict Linux Native AOT executable passed 103 tests with four skips.

The GTK acceptance-probe subset passed all 12 tests in a strict Linux Native AOT publish after adding checks for cancellation between typed paths, parent lookups and link lookups. A filesystem call already in progress remains non-interruptible.

The fixture now also links the GTK hint-probe and Cocoa preflight tests. A strict Fedora Linux Native AOT run passed
258 tests with eight platform or opt-in skips, covering default-before-initial preparation, selection precedence,
failure ordering and cancellation. It does not exercise native AppKit or prove full dialog Native AOT support.

The same strict Linux Native AOT fixture passed all 12 GTK root-probe tests and the Cocoa preflight known-folder cancellation test after adding cancellation checks to startup path resolution. Native Cocoa execution remains unverified.

The shared Cocoa startup-history helper now discards successful or unsuccessful initial and remembered directory lookups when cancellation occurs during the lookup. On Fedora 45, 26 managed history cases passed, the portable platform assembly built with zero warnings or errors, and the complete source-linked strict Native AOT fixture passed 413 cases with nine platform-specific or opt-in skips. The two successful-lookup cancellation cases failed against the previous helper. The enclosing preflight already prevented delivery after cancellation, and a running filesystem call still cannot be interrupted. Native AppKit and Windows runtime behavior remain unverified.

The shared GTK and Cocoa link resolver now samples cancellation after link metadata, native target resolution and optional candidate resolution; Cocoa selection handling also samples it after directory-existence lookup. On Fedora 45, 89 focused managed acceptance and race cases passed, and the complete strict Native AOT fixture passed 418 cases with nine platform-specific or opt-in skips. Four of the new cases failed against the previous source. The showcase's native GTK cancellation and veto/retry smokes passed on headless Wayland with source-built presentation assemblies and a test-only PresentationUI dependency entry; they did not reproduce the lookup race. A running filesystem call remains non-interruptible. Native Cocoa, Windows runtime and visual comparison remain unverified.

Detached Cocoa name-state validation also checks cancellation after observing each native selection's directory existence, before recording that selection or returning an invalid result. On Fedora 45, all 16 managed acceptance-probe cases and 420 strict Native AOT fixture cases passed, with nine platform-specific or opt-in skips. These tests do not exercise AppKit; a filesystem call already in progress cannot be interrupted. Windows and native Cocoa execution remain unverified.

At `93babf3a`, the Fedora 45 platform assembly rebuilt with zero warnings or errors. The instrumented showcase's native GTK cancellation and veto/retry tests both passed under headless Weston Wayland with that assembly and previously source-built showcase and presentation binaries. The generated showcase dependency manifest included a test-only PresentationUI entry. These smokes did not reproduce the Cocoa selection lookup race or compare appearance with Windows.

The linked Cocoa alert-text helper reads the shared dialog resources using the current UI culture. English, French-Canadian fallback and Japanese passed in managed and strict Linux Native AOT runs; the full native fixture passed 423 cases with nine platform-specific or opt-in skips. The portable platform assembly built with zero warnings or errors. This does not compile or exercise the AppKit alert, verify macOS resource deployment, or compare the alert with WPF.

The shared Cocoa text helper now also resolves the folder-name label in each supported culture, including parent and neutral fallback. On Fedora 45, all 19 focused managed cases passed against both source-linked resources and freshly built platform and presentation assemblies; 439 strict Linux Native AOT fixture cases passed, with nine platform-specific or opt-in skips. The AppKit accessory and its resized label have not been compiled or run here; macOS resource deployment and visual sizing remain unverified.

The same helper resolves the Cocoa custom-places heading in the supported cultures and fallback cases. On Fedora 45, all 35 focused managed cases passed against source-linked resources and freshly built platform and presentation assemblies; 455 strict Linux Native AOT fixture cases passed, with nine platform-specific or opt-in skips. The AppKit menu and macOS resource deployment have not been compiled or run here.

```sh
dotnet publish validation/FolderLinkAot/FolderLinkAot.csproj -c Release -r linux-x64 --self-contained true
./validation/FolderLinkAot/bin/Release/net10.0/linux-x64/publish/FolderLinkAot
```

The strict Linux Native AOT executable passed 45 tests on Fedora 45 WSL, including the linked acceptance-worker, GTK hidden-file and portable Finder metadata tests; two native Darwin cases and two isolated standard-input cases were skipped. The standard-input cases also passed in separate processes with `RPF_TEST_CLOSED_STDIN=1` and input redirected from `/dev/null`. The fixture also built as managed code on Windows. The macOS target cross-compiled as part of `RPF.Platform`, but native macOS and Windows Native AOT execution were not tested. This focused fixture does not establish Native AOT support for the full folder-dialog application; see the [GTK folder-dialog smoke test](../FileDialogs/AotSmoke/README.md).
