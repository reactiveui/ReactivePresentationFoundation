# Nexus Operations dashboard

A shared-source infrastructure dashboard composed from twelve custom UserControls in a separate control library, a standalone ReactiveUI.Primitives telemetry service, and a WPF application. The main window opens three live views: fleet diagnostics, alert command center, and resource observatory. Every window binds to one view model and one 20 Hz producer.

The main dashboard scrolls in both directions when its content exceeds the available window size. Its application smoke test resizes the window and checks that the lower action buttons remain reachable; it uses programmatic scrolling rather than physical mouse input.

The **Drag and drop** workspace transfers a work order from a source card to a receiving tray. Drag normally to move or hold Ctrl to copy; the tray accepts nonempty Unicode text from other applications. Keyboard users can Tab to **Copy to tray**, **Move to tray**, **Clear tray** and **Reset source** and activate them with Space or Enter. The workspace scrolls to keep actions and results reachable after multiline drops. Named actions and the status text expose the result; polite live-region metadata is supplied, but announcements have not been verified.

Ten focused TUnit tests passed on Windows and Fedora 45 using the same source-linked managed RPF test artifacts. They cover effect negotiation, routed drops, keyboard actions, reset/clear, callback cancellation, actual routed out-of-bounds pointer movement/release, lost capture, window deactivation, reentrant source changes and the status automation peer's name. Pointer tests substitute only the operating-system drag loop with a callback; the deactivation test invokes the window lifecycle callback, and routed drop tests construct real RPF event arguments through a test-only nonpublic constructor. Multiline scroll layout uses a deterministic test text measurer. Evidence is in `C:/Temp/rpf-drag-showcase-tests/bin/Debug/net11.0/TestResults` and `/home/rpf/rpf-drag-showcase-tests/TestResults`. These checks did not show a native window, perform physical dragging, verify external application transfers or establish screen-reader announcements, visual parity or macOS behavior.

Two additional showcase integration tests passed on Windows and Fedora 45 using the official source-built `RPF.Platform.Tests` .NET 11 binary. They call the actual `WindowInputDispatcher.PointerCanceled` and `Deactivate` paths after the source captures the mouse, require capture to be released, reject a later unrelated press/re-entry as a stale drag, and accept a fresh source gesture. These are managed dispatcher tests, not delivery of operating-system cancellation or deactivation. The linked showcase source and platform test project compiled with zero warnings/errors and no analyzer suppressions. Evidence is in `tests/RPF.Platform.Tests/bin/Release/net11.0/TestResults`, `/home/rpf/rpf-drag-platform-official/TestResults` and `C:/Temp/rpf-drag-platform-cancellation.cobertura.xml`; coverage was inspected with Mtpunittestmcp.

The complete current showcase source also built with zero warnings/errors against Microsoft WPF 11 and against the local packed RPF SDK/framework cohort `0.1.0-preview.0.2202`, respectively in `C:/Temp/rpf-whole-showcase-integration/wpf/bin/OperationsDashboard.App/release_net11.0-windows` and `C:/Temp/rpf-whole-showcase-integration/portable/bin/OperationsDashboard.App/release_net11.0`. The portable integration build used those existing packages; it does not validate the latest framework source or the dispatcher cancellation repair.

The **SDK switch** workspace demonstrates a templated button whose click updates a bound property through `INotifyPropertyChanged`. The dashboard smoke test invokes the routed click and checks the updated label and window lifecycle.

The **Reactive frame** workspace changes a validated reactive property, renders the resulting rectangles to a PNG, previews the frame and saves it to a chosen path. Its smoke test checks the changed pixels and saved bytes.

The **Parent-change lifecycle** workspace observes loaded and unloaded events when a data-context callback throws during detach or nested reparenting. It reports exception identity, ownership and deferred lifecycle counts; its expected observations are not a claim of WPF parity.

The **Application lifecycle** workspace listens to live `Application.Current.Activated`, `Deactivated` and `SessionEnding` notifications, including the session-ending reason. Switch to another application and return to observe activation changes; moving between dashboard windows keeps the application active. Its readable log retains the latest 100 events and the owned window removes its subscriptions when closed. The exit button closes the showcase with process exit code 42, which can be inspected when launching it from a terminal. The workspace does not request operating-system logout or shutdown, and it leaves session cancellation unchanged. Platform notification availability depends on the desktop session. The smoke scenario checks ownership, readable text, independent instances and subscription cleanup without terminating a session; it does not verify real operating-system session-ending delivery.

The lifecycle smoke scenario passed on Windows WPF 11 and Fedora 45 headless Wayland. The Fedora showcase used an older cached RPF package set, not the current source-built framework. A Windows WPF desktop check observed activation and deactivation when switching applications; RPF visual comparison and native session-ending delivery remain unverified.

The **Value serialization** workspace round-trips a timestamp through direct and discovered serializers, a custom distance value, and a context-provided reference serializer. It reports each serialized form and whether the original value was preserved. Its comparison buttons show the two writing modes for a dynamic resource, a binding, a multi-binding and a priority binding; another button writes a template binding. A property-provider comparison shows serialization before and after an instance-specific provider hides the width, a null-default collection example shows its serialized collection tag, and a typed dictionary example writes integer keys. The factory example constructs a value through a XAML factory method and argument. The RPF version also compares serialization of an RPF compiled binding. These examples passed a Fedora 45 headless Wayland smoke test with source-built presentation assemblies and a test-only PresentationUI dependency entry; the Windows WPF showcase cross-built, but Windows runtime and visual comparison remain unverified.

The RPF workspace also demonstrates an explicitly registered serializer-attribute reader: it selects the distance serializer, then replaces the reader with one that supplies no serializer attribute. Applications using registered-only discovery must implement the provider behavior and preserve the metadata their readers need. The Fedora headless showcase test covers both results; this does not establish full application Native AOT support.

The RPF workspace also inspects a string-named converter on a type and a member, registers the lookup results, and reports whether reflection or registered lookup is active. A Fedora 45 headless Wayland probe invoked the action programmatically and checked its output in the default reflection mode. That check used a test-only source-built System.Xaml assembly override with cached package dependencies. The Windows WPF showcase cross-built with the new example; the probe did not exercise a physical click, the registered-only application configuration, Windows runtime or visual parity.

The workspace also serializes a string array and displays the resulting XAML. The array example passed the Fedora 45 headless Wayland smoke with source-built presentation assemblies and a test-only PresentationUI dependency entry. The Windows WPF showcase cross-built; Windows execution and visual comparison remain unverified.

The type-attribute comparison displays an object's description before and during a temporary type-provider override. It passed the Fedora 45 headless Wayland smoke with source-built presentation assemblies and a test-only PresentationUI dependency entry. The Windows WPF showcase cross-built; Windows execution and visual comparison remain unverified.

The **Migration resources** workspace combines a bound click counter with a merged dictionary containing brushes, an implicit text style and keyed styles. Its dictionary is scoped to the workspace so its implicit style does not affect other dashboard windows.

The **Reusable control compatibility** workspace hosts a separately compiled control library. It exercises public dependency properties, isolated namescopes and resources, two-way editing, bubbling routed events and live reparenting; its status reports the combined result after each action.

The smoke suite also closes the three owned live views and immediately resizes the main window. This checks that a delayed KWin activation configure cannot restore the old size over the application's request.

The **Routed commands** workspace exercises command routing, can-execute checks, preview handlers and isolation across two composed controls. Its full scenario reports the results in the window. A button uses the built-in `Slider.IncreaseLarge` command to move a slider. The button and the workspace's save command and key bindings use WPF-style plain command strings; F7 demonstrates carrying a cleared shortcut's target and parameter to a command gesture, F8 and F9 demonstrate unassigned key bindings, F10 uses `ApplicationCommands.NotACommand` to suppress a local save shortcut, F11 clears a temporary binding while matching, and F12 replaces its save shortcut with Promote during matching. The dashboard smoke tests open the workspace, run the scenario, exercise the slider command, check the key bindings and text contrast, and verify that closing it removes the owned window.

The **Desktop menus** workspace demonstrates nested File and Recent menus, checkable status and theme items, and a shared command used by a menu item and a button with different parameters. The smoke test opens the submenu and invokes control click paths programmatically to check execution, command eligibility and owned-window cleanup; it does not test physical input or popup navigation.

The **Project task board** workspace demonstrates nested observable collections, reusable task cards, two-way editing, completion conversion and hiding completed tasks. It also uses a merged theme dictionary and a named template trigger. Its smoke test exercises the board through the dashboard, including synthetic Unicode input, filtering and rendered pixels; it does not inject physical keyboard input.

The **Binding and style gallery** exercises a live two-way editor, binding inspection and `SetCurrentValue`, focus and disabled template triggers, dynamic resources and observable items. Its smoke test preserves the original gallery's synthetic Unicode editing, template, resource and raster checks.

The **Text input casing** workspace compares normal, lowercase and uppercase entry, including an uppercase field limited to 12 characters. Programmatically assigned mixed-case text remains unchanged. The dashboard smoke test uses synthetic text composition; it does not verify physical keyboard, clipboard or IME input.

The **Retained drawing** workspace demonstrates visual ownership, live brush and geometry mutation, clipping, hit testing, gradient resources and controllable animation clocks. Its full scenario reports the individual semantic checks. The workspace scrolls on smaller windows; the smoke test runs the scenario and checks the scroll extents and offsets programmatically.

The **Logical tree resources** workspace traverses a FlowDocument, changes its nearest resource scope and reparents a named Run into another document. It displays the actual logical parent chain and each operation's receipt. The dashboard smoke test checks every transition and the observed parent paths.

The **3D picking workspace** uses a shared XAML mesh with two overlapping models to demonstrate depth picking, composed transforms, mutable materials, visual ancestry and perspective and orthographic cameras. Move the near cube aside and use **Change material layer order** to compare repeated emissive layers before and after an opaque diffuse layer on the far cube. With the cubes overlapping, **Toggle additive near cube** shows emissive light combining with the far cube. Its full scenario checks the nearest hit and scene identities; the dashboard smoke test repeats the scenario, checks both material controls, resets it and checks scrolling at a smaller size. Raster lighting and physical input are not covered by that test.

The **Trigger states** workspace exercises inherited styles, property and data triggers, precedence, binding-root replacement, two-way bindings and named template targets. Its full scenario checks each transition and displays the result; the dashboard smoke test also checks ownership, readable text and closure.

Its disabled template trigger also uses a dynamic brush resource. Replace the brush while the trigger is active, then re-enable and disable the action to observe resource replacement and trigger restoration.

The **Selector composition** workspace demonstrates shared two-way selection across lists, combo boxes and tabs in two independent workspaces. Its full scenario checks selection projections, collection changes, repeated items and isolation. The smoke test awaits the scenario receipt and verifies ownership, readable text and closure; its synthetic key events do not verify physical keyboard input.

The **Advanced controls** workspace composes independent reusable controls with validated, coerced and read-only dependency properties, inherited attached state, routed events, reparenting and editable MultiBinding. Its full scenario displays a detailed receipt. See the [workspace guide](AdvancedControls/README.md) for the covered operations.

The **Template selectors** workspace exercises reusable views across a headered item host, list, selected preview and combo box. Its full scenario checks each host through moves, replacement, selector swaps and reset. The **Compiled bindings** workspace exercises typed `x:Bind`, including two-way updates, an explicit Apply action, nested sources, fallback values, a brush, a `Run`, and typed item templates. It also demonstrates an ordinary binding with an explicitly null source and a fallback. Native WPF uses an explicitly labelled ordinary `Binding` equivalent because `x:Bind` is an RPF extension; the smoke test checks the installed expression type as well as the shared behavior. The default editor's source update is invoked explicitly in the smoke test, so physical focus changes are not covered by that check.

The **Keyboard navigation** workspace brings the focus lab into the dashboard. Its full scenario exercises focus lifecycle, tab order, focus scopes, container navigation and directional movement. The automated dashboard check invokes the scenario through a routed button event; physical keyboard input is a separate interactive check.

The **Layout lab** demonstrates control measurement and arrangement alongside ten content, item and header layout modes. On the portable backend it also shows an RPF template-factory extension forwarding layout to a blue child; the native WPF view labels that extension as portable-only. The application smoke test toggles the control size, cycles all modes and checks their layout callbacks and return to the first scene.

The **Relative bindings** workspace demonstrates `Self`, `FindAncestor`, and `PreviousData`. Moving the intermediate border retains the original ancestor source. The dashboard smoke test compares the native WPF and portable behavior through row moves, insertion, replacement, removal and reset, including retained container and template identities. It invokes the window's routed actions programmatically rather than testing physical input.

The **Asset hierarchy** workspace uses a `TreeView` to explore a site, production line and sensor nodes. Selecting a node updates its details; the site summary follows the current sensor count, including changes while the site is selected. The scenario expands the hierarchy, selects a sensor and removes it. **Add pressure sensor** inserts and selects an optional sensor, expands its parents, and prevents duplicate entries. It can be removed and added again. Reset restores the original hierarchy. The dashboard smoke probe invokes these actions through the application and checks selection, the live site summary, duplicate prevention, removal, re-addition and reset.

The **System contrast** workspace reads the desktop high-contrast setting and displays window, selection, control, and active and inactive border colors using dynamic system brushes. It observes setting changes while open and provides a refresh action; it does not change operating-system settings. The smoke test verifies that each preview resolves to its corresponding system colors.

In the control catalog, **Change shift accent** replaces brush resources. Direct property references and style setters using string and type keys update together; the button restores the original accent on its next activation.

The catalog's **All assets** and **Alarm assets** options follow the same filter as **Show alarm assets**. Changing any one updates the others and the shared dashboard view model.

The **Progress feedback** workspace compares an indeterminate track with a fixed 75% track. Its buttons switch the first track between continuous feedback and the actual value while preserving the range value.

The **Initialization lifecycle** workspace records real `Initialized` callbacks for a C# content tree and a compiled XAML view. It creates two template instances, reports whether callbacks and `Loaded` observed initialized elements, and compares the observed order with this scenario's native WPF order. It also reads `Application.Current` after loading and reports its identity, main-window ownership and dispatcher relationship.

The **3D mathematics** workspace calculates centered point and vector transforms, a point-array transform, quaternion interpolation, and a projective matrix inverse and round trip for an entered rotation angle. A perspective example compares the divided `Point3D` result with the `Point4D` homogeneous coordinates. A point converter accepts invariant input and displays French formatting; a bounds example tests containment and shows a union affected by floating-point rounding. It uses managed mathematics without a native 3D renderer.

The workspace's **Run 3D edge cases** report evaluates the same public API cases as the Windows math oracle, showing each result or exception independently. It includes default values, nonfinite and tiny matrices, empty bounds, culture-specific conversion, quaternion interpolation, degenerate inputs, and serializable metadata for 2D and 3D geometry values. It also covers `Thickness` localization, text conversion and hashing; `CornerRadius` numeric and descriptor conversion; German grouped values and unit-only thicknesses; and UI Automation control-type metadata, localized descriptions, identifier comparisons, provider validation and generic event acceptance. The report is an observation of the selected backend, not a claim that all its results match WPF.

On 2026-11-19 the Fedora 45 Weston smoke test checked all 66 report rows, representative values, repeatability and restoration of the caller's culture. The WPF reference cross-build passed; Windows execution and visual comparison remain unverified.

The **Linux D-Bus** workspace opens a session, system or explicitly addressed bus on request and displays its ID, the connection's unique name, daemon ownership and the current names. Each query has a ten-second cancellation budget and disposes its connection. The portable build uses the optional Linux D-Bus transport; the Windows WPF build reports that the workspace requires the Linux portable build.

The **Accessibility bridge** workspace can start the Linux AT-SPI bridge directly or watch desktop accessibility settings and serve the showcase while assistive technology is enabled. The bus address can be left empty for the desktop service or supplied for a private bus. Closing the workspace cancels a pending start and releases a running bridge or watcher. Fedora 45 tests used an isolated daemon and stand-in services to read the showcase tree, exercise automatic on/off transitions and retry, check button states and restart, and close while attachment was pending. The full AT-SPI suite passed 64 tests without skips under headless Weston. The .NET 10 and 11 Windows WPF showcase builds passed; Windows runtime, desktop screen-reader and visual comparison remain unverified.

The **Content alignment** workspace hosts the shared alignment view. Its button changes the alignment properties on both controls. The explicit template binds its presenter to those properties; the plain control's position depends on its theme template. In Aero2 the plain presenter does not bind those alignment properties.

The **Style setter card** workspace hosts the shared style and trigger view. Its button sets and clears a local height to show the trigger changing the card's width and restoring the style value.

On 2026-11-19 the Fedora 45 Weston smoke test checked the effective values and arranged width before, during and after the trigger. The showcase cross-built against WPF references; Windows runtime and visual comparison remain unverified.

On 2026-11-19 the Fedora 45 Weston smoke test checked both content positions and alignment-property changes across two button activations. The showcase cross-built against WPF references; Windows runtime and visual comparison remain unverified.

On 2026-11-19 the D-Bus smoke test passed on Fedora 45 under headless Weston using a private daemon for all three connection modes, including a system-bus address override and invalid-address recovery. The Windows WPF reference build passed; Windows execution and visual comparison remain unverified.

The vector example also reports the effect of dividing by a subnormal value and the angle between nearly parallel vectors. On 2026-11-19 the showcase math and Weston smoke tests passed on Fedora 45 and the WPF reference build succeeded; Windows runtime and visual comparison remain unverified.

On 2026-11-18 its five focused tests and interactive TUnit smoke test, including the perspective, point-conversion and bounds examples, passed on Fedora 45 under headless Weston. The showcase cross-built against WPF .NET 10 references; Windows runtime, bounds edge-case parity and visual comparison remain unverified.

On 2026-11-18 the application-current observation passed the initialization TUnit smoke test on Fedora 45 under headless Weston. The shared showcase also cross-built against WPF .NET 10 references; Windows runtime and visual comparison remain unverified.

The **Browser laboratory** opens independent browser panes with a local HTML fixture and address controls. The local fixture can be loaded as a string or as a stream; its C# counter demonstrates script calls and pane isolation after either navigation. Scroll the local page to try alert, confirm, and prompt. In portable RPF, enter a sample reply and choose **Accept dialogs** or **Cancel dialogs** before invoking them; pages in that pane can read the selected reply until **Default dialogs** restores the default of acknowledging alerts and canceling confirmations and prompts. The toolbar scrolls when its actions do not fit. By default the page begins below the toolbar; **Overlay toolbar** demonstrates RPF content over a browser view. Native WPF uses its browser's own dialog behavior. The address follows committed navigation, including history, page scripts, and redirects. Portable RPF requires a separately deployed, compatible Servo engine; without it, opening the lab fails with a deployment diagnostic. See the [browser provider guide](../../src/RPF.Browser.Servo/README.md). The browser application tests use `RPF_BROWSER_DASHBOARD_APP` for a browser-capable build and `RPF_PORTABLE_BROWSER_DASHBOARD_APP` for portable popup and dialog tests; portable runs also need the engine configured. They check address and history behavior, invalid-address feedback, pane isolation, stream navigation, dialog responses, retained tabs, and popup tab and window lifecycles, not full browser or rendering parity.

The browser's **Graphics / audio fixture** works without a network connection. Click or drag its WebGL canvas to change its color, and use **Start tone** and **Stop tone** to check playback. The audio status reports whether the context is running, suspended, unavailable, or failed; running does not verify that sound reached the speakers. The native WPF system browser can have different capabilities from Servo. Servo's `preserveDrawingBuffer` pixel retention is still under investigation and can cause the fixture's retained-pixel check to fail on Windows and Fedora 45.

The portable browser smoke tests also visit the Water / waves and Singing particles presets when `RPF_PORTABLE_BROWSER_DASHBOARD_APP` is set. They require network access and check that the live canvases initialize; the water check invokes the page's keyboard handlers for pause and gravity. Separate opt-in genuine-engine tests send native Servo keyboard and pointer events to Water, Singing particles and Laser / sound and check their state. Audio output and physical input through the showcase window require separate observation.

The **Virtualization lab** compares a flat telemetry list, site-grouped work orders and an expandable sensor tree. Use the navigation buttons and site selector to jump between items, then watch the realized-container counts while scrolling or resizing.

## Run

On 6 December 2026, a snapshot of the current showcase working tree based on
`2d2a521e2` built against Windows WPF 11 with zero warnings and errors. The
build used the cached `0.1.0-preview.0.2202` RPF SDK and packages with an
isolated SDK version mapping; it included the test-only dashboard probe. The
snapshot includes uncommitted showcase changes and does not verify the latest
portable framework package closure. The desktop launch tool returned an error,
so this attempt did not run the application or establish visual parity.

A later Windows desktop check opened that same WPF snapshot through the Run
dialog. The main dashboard and its three live-view windows appeared. This was
followed by opening the folder workspace and its native Windows folder picker;
Escape returned to the workspace with no selected name and zero `FolderOk`
attempts. This manual check did not compare RPF visuals or verify the current
portable framework.

On 6 December 2026, an isolated checkout based on `88677ac75` included the
then-current tracked changes and untracked source files. It produced a fresh
`0.1.0-preview.0.2202` package cohort; its System.Xaml package was repacked
after the framework-selection fix. The portable showcase built with zero
warnings and errors on Windows and Fedora 45 using separate package caches.
All 39 installed RPF packages in each cache matched the local feed by
hash. The Fedora instrumented folder lab passed both cancellation cases on X11
and nested Wayland, using synthetic interaction. On Windows, a manual RPF
desktop check opened and cancelled the native folder picker and observed zero
`FolderOk` attempts. The WPF picker had the same observed cancellation result.
The nested Wayland runner reported a MinVer warning, keyboard-map warnings and
missing drag-and-drop cursors. Some explanatory text appeared clipped in the
Windows RPF folder workspace; its cause and a controlled visual comparison
remain to be investigated. These checks do not establish complete visual parity,
physical input behavior, macOS behavior or coverage of later changes.

From the repository root, after building the local RPF verification packages:

```powershell
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0 -p:RPFBackend=Portable
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0-windows -p:RPFBackend=WindowsWpf
```

NuGet treats a package version as immutable. If a local RPF package is rebuilt with the same version, a previously restored copy can be used instead of the new package. This can cause missing types such as `Storyboard` even when the current package contains them. `NUGET_PACKAGES` overrides the cache location in `samples/NuGet.Config`, so check that variable as well as the configured cache. To verify the current local feed on Linux, use a new cache and matching output directory without deleting any existing cache:

The same stale-cache problem can appear as a shutdown timeout: an older framework set continued measuring text after the dashboard's scenario had passed and the window had closed. Restoring a consistent, freshly packed framework set into an empty cache eliminated the reproduced timeout. Do not replace individual RPF assemblies in an existing output; restore the whole application from one matching package set.

```bash
rpf_cache=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dashboard-packages-XXXXXX")
rpf_output=$(mktemp -d "${TMPDIR:-/tmp}/rpf-dashboard-build-XXXXXX")
rpf_version=$(dotnet msbuild src/RPF.Core/RPF.Core.csproj -nologo -getProperty:RPFPackageVersion)
NUGET_PACKAGES="$rpf_cache" dotnet build samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj \
  -f net11.0 -p:RPFBackend=Portable "-p:MinVerVersionOverride=$rpf_version" \
  --artifacts-path "$rpf_output" -m:1 -p:BuildInParallel=false -p:UseSharedCompilation=false
```

Run this from the repository root after preparing the local verification packages; the sample project declarations must select the same packed SDK version. Use the same isolated cache for restore and build, and do not use `--no-restore` after changing the package version or cache.

An unversioned `ReactiveUI.RPF.Sdk` project declaration requires an SDK version mapping
or a versioned declaration and a matching available SDK package. The repository
`pack` command prepares these, but it also removes existing RPF package and
compiler outputs and rewrites sample project declarations. Do not run it in a
shared checkout containing work that must be retained; prepare a separate
checkout and package feed for a fresh full-dashboard verification. A previous
same-version package cache or a source-linked unit fixture does not establish
that the full application used the current framework sources.

On 6 December 2026, building the current checkout on Windows with the
`Portable` backend and .NET 11 failed before compilation: the project declared
`RPF.Sdk` without a version, no version mapping was present in `global.json`,
and the local `artifacts/packages` feed was absent. No current-source showcase
binary or visual comparison was produced by that attempt. Preparing a fresh
package cohort in an isolated checkout remains necessary for that verification.

An isolated checkout based on `8730b1189`, with the then-current local tracked
changes and required untracked showcase and GTK sources copied in, was later
used to prepare a fresh `0.1.0-preview.0.2202` package cohort. The shared build
tool first failed because validation paths had been replaced by catalog prose;
the isolated run temporarily restored the historical paths and the removed
ReactiveFrame fixture. Packaging then required excluding macOS target frameworks
on Windows because the macOS workload was not installed. Using that cohort and
fresh package caches, the portable showcase built with zero warnings and errors
on Windows and Fedora 45. This is build evidence for that snapshot, not native
window execution, a visual comparison, macOS coverage, or verification of later
changes in the shared checkout.

Both UI projects include `.csproj.before` files whose only difference is `Microsoft.NET.Sdk` instead of `ReactiveUI.RPF.Sdk`. Build those baseline projects with `RPFBackend=WindowsWpf` to select the Windows framework matrix. No backend-specific application or control implementation is used. The optional benchmark probe is injected through `RPFAdvancedProbeSource`; it is separate instrumentation for software rendering.

## Workloads and controls

**File chooser** opens a laboratory for `OpenFileDialog` and `SaveFileDialog`. Set an initial directory and file name, a description-and-pattern filter, and a default extension. The options include multiple selection, file and directory checks, extension completion, creation and overwrite confirmation, recent items, links, hidden items, preview and a `FileOk` veto. The lab counts `FileOk` attempts; cancel the chooser and clear the veto to accept a later selection. An opt-in filter experiment vetoes one selection and shortens the managed filter before a retry; it reports retained state and disables file read/write actions. Accepted paths, the first safe name, all safe names and the selected filter index are displayed; selecting a path does not read or write its file. After selection, the read buttons call `OpenFile` or `OpenFiles` and show up to 256 text characters per file. The explicit write button calls `SaveFileDialog.OpenFile` and replaces the selected file's contents with the entered text. Starting another open or save attempt clears that action's previous selection, even if the new settings are invalid. RPF's GTK backend does not apply the preview-pane option and may record recent files even when recent items are disabled or a handler vetoes the choice. Windows open/save dialogs use the Shell picker; see [file dialog limitations](../../docs/file-dialogs.md).

**Fixed report** opens a `DocumentViewer` with a two-page fixed document. Switch to a sequence of two documents, select text with the mouse or keyboard, use Find, copy the selection, or Alt-drag an area. **Inspect accessible text** displays the document's reading order and current selection through the UI Automation text provider. The report uses the bundled Lato font; its license is in `Assets/Lato-OFL.txt`. See [fixed-document text limitations](../../docs/fixed-document-text.md).

For the Linux smoke test, build the portable dashboard with `-p:RPFApplicationProbeSource=<absolute-path-to-scripts/FixedReportApplicationProbe.cs>`, set `RPF_FIXED_REPORT_APP` to the application DLL, and run `FixedReportExercisesDocumentsAndAccessibleText` from `tests/RPF.App.Smoke.Tests` on a private display. It exercises synthetic double-click selection, Select All, Find, clipboard copy, accessible reading order, and both document forms. It does not test physical input or compare the rendering with Windows.

Select **Throw from FileOk** to demonstrate a handler failure. The lab reports it and leaves the corresponding read or write actions disabled.

The file lab's language selector temporarily sets the UI culture for the chooser and its prompts, then restores it. The French selection passed a Fedora 45 headless Wayland smoke covering creation, overwrite and missing-file prompts, using source-built presentation assemblies with a test-only PresentationUI dependency entry. Native Windows execution and visual comparison remain unverified.

For the Linux file-lab smoke test, build the portable dashboard with `-p:RPFApplicationProbeSource=<absolute-path-to-scripts/FileDialogApplicationProbe.cs> -p:AllowUnsafeBlocks=true`, set `RPF_FILE_LAB_APP` to the resulting application DLL, and run `FileLabValidatesAndExercisesOpenAndSave` from `tests/RPF.App.Smoke.Tests`. With a private temporary fixture and synthetic GTK responses it checks option configuration, invalid-filter feedback and clearing stale read/write targets, cancellation and acceptance in both choosers, a veto followed by cancellation, safe-name display and extension completion. It checks that selection does not create the save target, then exercises both read methods and explicitly writes and replaces the temporary target. It inspects and rejects creation and overwrite confirmations, then removes a selected file after the GTK accept response and checks the warning and `FileOk` suppression. English and French message checks passed on Fedora 45 under headless Weston; Windows execution, physical input and visual comparison remain unverified.

**Folder chooser** opens an opt-in laboratory for `OpenFolderDialog`. Set the title, directory hints, initial name, custom place, optional client GUID and tag, then choose single or multiple selection and the recent, link, hidden-item and validation options. Select a `FileDialogCustomPlaces` preset or enter a known-folder GUID to add another custom place; for example, Desktop uses `B4BFCC3A-DB2C-424C-B029-7FE99A87C641`. The ordered custom-place editor appends entries after the existing path and GUID fields. Use Add path or Add known folder to transfer a field into the list, select another preset and repeat, then move, edit or delete lines to interleave multiple paths and known folders. Each line starts with `path:` or `known:`; text after `path:` is literal, including spaces. Invalid entries identify their line and keep the chooser closed; null places ignore the list and Reset clears it. The custom-place field preserves whitespace-only paths, which can name directories on Unix. The selection does not grant permission to access a folder; native macOS behavior remains unverified. Reset dialog options calls `Reset` and displays the restored values, including clearing the folder name and invalid GUIDs; the tag and `FolderOk` veto choices remain because reset retains application data and event subscribers. The reject-every-selection switch keeps vetoing until the chooser is canceled; the first-selection-only switch allows a retry in the same chooser. If both are selected, every selection is rejected. The lab displays the paths and veto state observed in the latest `FolderOk` callback, so a rejected selection remains visible while the chooser stays open. Accepted paths, the first path and safe folder names appear after acceptance. After cancellation, the lab labels the retained folder name, stored-name count and safe name separately from an accepted result. Each attempt resets the callback count and previous callback details, including when an invalid GUID prevents the chooser from opening. Native chooser behavior varies by platform; consult [file dialog limitations](../../docs/file-dialogs.md). The chooser is opened only when requested and is not part of the benchmark scene.

The first-selection veto is used once per dialog instance. Reopening or resetting
that same instance retains its handler and whether it has already vetoed a
selection; **Choose folder** creates a fresh instance with a fresh veto.

The opt-in `RPFIncludeFolderWindowFixture=true` build of
`tests/RPF.Presentation.Tests` links the current folder workspace and its
shutdown support against the source-built framework. Its focused tests inspect
the veto explanation, client GUID validation and ordered custom-place wiring
without showing a chooser.
On Fedora 45, the Release `net11.0` build passed with analyzers enabled and
version calculation disabled; all 16 folder-demo and workspace tests passed on
Fedora and Windows. The window is source-linked into the test assembly, which
was excluded from the coverage report. This is not a full showcase build or a
native rendering comparison.
The same three workspace assertions also passed against genuine WPF 11 on
Windows using the [shared-source oracle](../../validation/FolderWorkspaceWpf11Oracle/README.md).

The retained cancellation state passed a Fedora 45 headless Wayland showcase smoke using source-built framework assemblies and a test-only dependency adjustment. The Windows WPF showcase cross-built; Windows execution and visual comparison remain unverified.

The latest `FolderOk` display includes the tentative `FolderName`, `FolderNames`,
`SafeFolderName`, `SafeFolderNames` and `Tag`, as well as the veto status. A
Fedora X11 synthetic-input retry test checked these values during veto and
acceptance. On 26 November 2026, the retry smoke also passed with GTK on
Wayland under private headless Weston with `--fake-seat`, including reopening
the accepted dialog and retaining its handler after reset. The probe waits for
the native accept button to be visible and sensitive before submitting a
selection; the chooser can be visible while startup still disables acceptance.
The previous probe submitted during that startup phase and then timed out
waiting for a veto callback that had never run. The instrumented portable
showcase compiled on Windows and Fedora with analyzers enabled, using the
existing isolated dependency fixture. Windows native interaction, physical
input and macOS verification remain untested.

An earlier X11 run terminated with signal 11 inside `libgtk-3.so.0.2420.32`.
A debugger confirmed that the old multi-selection probe called GTK from the
RPF caller thread while GTK had a separate owner dispatcher. The probe now
queues native discovery, selection, responses and native-memory cleanup on
the exact named GTK owner, verifies its thread identity across chooser scopes,
and leaves RPF control-tree reads on the caller. No GTK widget pointers cross
those threads. The original crash has no native stack beyond its kernel
record, so its precise origin remains unproved.

On 26 November 2026, three separate processes per backend passed
`FolderLabRetriesAfterFirstVeto`, with accepted-dialog reopening and retained
handlers after reset: GTK Wayland under private headless Weston `--fake-seat`,
and GTK X11 under private Xvfb with a private Weston owner. The TUnit regression
also verifies cancellation before queued dispatch, cancellation of an entered
source from another thread before native access, and zero pending callback
handles after all chooser scopes. Owned GLib sources are destroyed in caller
`finally` blocks and their callback roots are released by destroy notification.
Cancellation removes queued work; it cannot undo a response that has already
begun. Already-entered native work and dialog teardown share the GTK owner,
and each callback ends its GTK work with its single response rather than
retaining pointers for another scope. These checks cover the automatic
multi-selection probe only. Other probe modes, physical input, native Windows
interaction and macOS execution were not verified in this batch.

The reset retry also passed on Fedora X11 and Wayland when the initial
selection was accepted without a veto, as well as when it was vetoed once.
The probe records the initial and post-reset veto displays separately and
checks that the retained handler allows the second post-reset selection.
The instrumented Windows showcase compiled; native interaction was not tested.

The ordered-place editor's parser and collection ordering passed 12 focused
tests on both Windows and Fedora 45. An instrumented portable showcase smoke
passed on Fedora under headless Weston for explicit and implicit owners; it
checks the transfer buttons, collection order, invalid input and reset before
opening the chooser. It clears the ordered list before the native cancellation,
so it does not verify the chooser's visible shortcut order. On Windows the same
managed checks completed, but both smoke cases timed out awaiting native chooser
cancellation; they are not passing Windows native-dialog results.

The folder lab's text fields and its language and known-folder selectors expose automation names matching their visible captions. Fedora 45 headless Wayland checks read all 11 names and their control roles from a separate AT-SPI client, using a private bus, stand-in registry, source-built framework assemblies and a test-only dependency adjustment. GTK's separate automatic bridge is disabled in that fixture. A separate real-registry test enables both bridges, opens the GTK chooser and finds one RPF entry and the GTK folder-name entry in English and French before cancelling. The instrumented Windows WPF showcase cross-builds; real screen-reader use, physical input and Windows execution remain unverified.

For an isolated folder-lab smoke test, build the portable dashboard with `-p:RPFApplicationProbeSource=<absolute-path-to-scripts/FolderDialogApplicationProbe.cs> -p:AllowUnsafeBlocks=true`, set `RPF_FOLDER_LAB_APP` to the resulting application DLL, and run `FolderDialogApplicationTests` from `tests/RPF.App.Smoke.Tests`. The probe checks safe-name display and cancellation using a supplied single-folder result, the reset values and retained tag and veto choice, then opens the native chooser and checks its cancellation result. On Linux it sends a synthetic GTK cancel response; on Windows an interactive desktop operator must cancel the chooser. The multi-selection test requires `RPF_FOLDER_LAB_MULTI_ROOT` to name a directory containing `First` and `Second` folders; on Linux, set `RPF_FOLDER_LAB_AUTO_MULTI=1` to select and accept them programmatically. The test checks both returned paths and their safe-name display. Tests time out and terminate their child processes if the chooser does not complete. For a headless Fedora session, GTK must use the same Wayland display as the RPF owner. The cancellation and programmatic multi-selection scenarios passed on Fedora 45 under headless Weston on 2026-11-19; the Windows WPF showcase cross-built, but Windows execution and visual comparison remain unverified. These checks do not exercise physical input or establish complete dialog parity.

`FolderLabShowsMixedOrderedCustomPlaces` uses the showcase's ordered editor and add buttons to configure a path, the `RoamingApplicationData` known folder, and a second Unicode path. The test creates a private profile and `XDG_CONFIG_HOME`, checks the managed descriptors, and compares the GTK shortcut API sequence before sending a native cancel response. Both ordered custom-place tests run the child in an explicit private working directory and require GTK 3.24's injected working-directory shortcut followed by exactly the configured sequence; unexpected entries fail the probe. This checks the API's installed shortcut order. Visible sidebar ordering remains a separate failing regression; these tests do not inspect it or exercise physical input. Both custom-place scenarios require Linux and an instrumented dashboard; they skip on Windows.

On 26 November 2026, both cases passed on Fedora 45 under isolated X11 and
headless Weston with .NET 11.0.0, using both absolute and relative application
paths. Windows builds of the showcase and smoke project passed; the Linux-only
native cases were not run on Windows. Evidence is under
`/home/rpf/rpf-mixed-showcase-20261126/smoke-final-{absolute,relative}-{wayland,x11}`.

The smoke-test runner targets .NET 10 and .NET 11. On .NET 11, its child-process checks distinguish a normal exit from termination by a Unix signal; .NET 10 retains its exit-code-only behavior. These runner checks do not by themselves establish that the showcase or native dialogs were exercised.

The folder lab's language selector temporarily sets the UI culture while the chooser is open, then restores it. RPF-created GTK chooser buttons, folder-name label, the entry's accessible name and invalid-folder warning use that culture; the Cocoa folder-name label, custom-places heading and invalid-folder alert also use shared translations. Other native text may follow the operating system language. English and French invalid-selection warning and entry-name checks passed on Fedora 45 headless Wayland with source-built framework assemblies and a test-only PresentationUI dependency adjustment; the Windows WPF showcase cross-built. Native Cocoa, including label sizing, Windows execution, screen-reader use and visual comparison remain unverified.

Run `FolderLabShowsLocalizedInvalidWarning` with the instrumented dashboard and `RPF_FOLDER_LAB_APP` set to exercise the English and French invalid-selection warnings automatically on Linux. It also checks each folder-name label's GTK mnemonic key, its association with the entry, and focus after programmatic mnemonic activation. The test uses a private temporary folder and synthetic GTK input; it does not press the mnemonic key. When assembling a test output manually from source-built binaries, copy the matching `fr/PresentationFramework.resources.dll` satellite as well as `PresentationFramework.dll`; an older satellite can cause the dialog to fall back to English. On Fedora 45 these checks, unreadable-folder selection, Contacts shortcut and automatic multiple-selection scenarios passed under headless Weston with matching source-built platform and presentation assemblies and a test-only PresentationUI dependency entry. These checks do not establish Windows behavior or visual parity.

The folder lab counts `FolderOk` attempts for each chooser session, including vetoed attempts; resetting the dialog options clears the count. On Linux, run `FolderLabAcceptsUnreadableFolder` as an unprivileged user to check an unreadable directory through the showcase. It creates a mode-000 directory, uses a synthetic GTK response to select it, and checks that `FolderOk` fires once. This test passed on Fedora 45 under headless Weston on 2026-11-20; it skips when the running user can still open the directory.

The Contacts preset uses an existing `Contacts` directory under the user's profile on Linux and macOS. This is a Unix convention, and the shortcut is omitted when the directory is absent; Windows uses the Shell known-folder mapping. `FolderLabShowsContactsShortcut` uses a private Linux profile and checks the shortcut in the GTK chooser; it passed under headless Weston on Fedora 45. Native macOS behavior remains unverified.

With the same two-folder fixture and automatic GTK selection, `FolderLabRetriesAfterFirstVeto` verifies that the first attempt is rejected, the second is accepted, and the displayed event count is two. It passed on Fedora 45 under headless Weston; Windows runtime behavior and physical input remain unverified.

To test multiple selection, set `RPF_FOLDER_LAB_MULTI_ROOT` to a directory containing `First` and `Second`, then run `FolderLabReportsNativeMultipleSelection`. Select both folders and accept; the test checks the exact returned paths. To exercise deselection on Windows, add `Third`, select all three, then deselect `Third` with Ctrl+Space before choosing **Select Folder**. This mode requires an operator or a separate input driver for the chooser. See [the native verification](../../validation/FileDialogs/MultiselectVerification.md) for the input-tested scope.

For the final-row toggle scenario, set `RPF_FOLDER_LAB_TOGGLE_ROOT` to a directory containing `First` and run `FolderLabReportsToggledFinalRow`. Select `First`, toggle it with Ctrl+Space on Windows, and choose **Select Folder**; the test checks that the returned path is `First`. The test reports the application result; it does not independently inspect the native Windows selection state.

To check the cleared-name variant, set `RPF_FOLDER_LAB_CLEARED_ROOT` to a directory containing `First` and run `FolderLabReportsClearedFinalRow`. Select and toggle `First`, clear the native folder-name field, then choose **Select Folder**. The test expects the current directory and does not independently inspect the native Windows selection state.

The live interface has search, alert filtering, two-way operator-name editing, pause/resume, a thermal policy slider, alert acknowledgement, progress visualization, styles, a button ControlTemplate, an ItemsControl DataTemplate, and a bounded event history. The twelve controls are BrandHeader, StreamStatus, ThroughputCard, LoadCard, TemperatureCard, AlarmCard, FleetToolbar, SensorTile, FleetList, AssetDetails, EventHistory, and OperatorPanel.

`TelemetryGenerator.CreateFrame(sequence, sensorCount)` produces deterministic values and synthetic timestamps separated by 50 milliseconds; `CreateBatch` prepares replay workloads. Sensor counts and seeds are explicit. `DashboardViewModel.ApplyFrame` updates existing observable models. `MainWindow` coalesces pending live frames to keep the UI dispatcher bounded and exposes `CoalescedFrames`. Closing the owner disposes the feed and closes all auxiliary windows.

**Open live views** restores any closed fleet, alerts or resources window while retaining the other open windows and their shared model. Opening another lab does not block these telemetry views. Closing the dashboard prevents further live-view launches, including when a child window closes the dashboard during startup.

**Preview heartbeat** in each stream status bar starts an opt-in opacity storyboard on the green marker. The animation reverses and repeats until **Stop heartbeat** is selected. Stopping, unloading the status control, or closing its owning dashboard/live-view window removes the clocks and restores the marker's original opacity. Owners stop their previews explicitly as part of cleanup. This preview demonstrates animation independently of live telemetry, so pausing the data producer does not stop a preview the operator started.

Interactive use materializes up to six fleet rows. `DashboardViewModel(sensorCount, materializedRowLimit)` exposes `MatchingSensorCount`, `MaterializedRowCount`, and `MaterializedRowLimit`. Benchmark initialization sets the row limit equal to the sensor count, so 16/64/256 cases increase both model and materialized UI complexity. Search and alert filtering can reduce row count independently.

`DashboardBenchmarkWorker.Initialize` creates the four windows and prepares 128 frames without starting the live service. It caches each window's `FrameworkElement` content root at a fixed size of 1280 by 800 DIPs. `Binding` applies one prepared frame, while `Layout` explicitly invalidates measure, measures, arranges, and updates layout for each cached root at that size; it does not resize the native windows. `Render` completes software rasterization using the injected probe. Construction, content-root setup, frame generation, and the initial binding and layout are outside timed operations, as are live producers and IPC. `Cleanup` closes all windows and releases the software surface.

## Current limits

The **Data grid** workspace displays two asset rows with auto-generated text, enum and Boolean columns, a value-bound status column, a selection action, a status-style toggle and controls to edit and cancel a status change. The status editor uses an explicit binding group for this cancellation demonstration. Its selection message follows changes to the selected asset's name. A Fedora 45 headless Wayland smoke verifies generated column types, displayed values, a live enum update, selection, inherited row context, combo-box style transitions, programmatic text, Boolean, enum and selected-value editor commits, and grouped status cancellation using source-built framework assemblies and a test-only dependency adjustment. The WPF showcase cross-builds; physical editing, Windows runtime, visual comparison and full DataGrid parity remain unverified.

The main dashboard uses nested StackPanels; the interaction lab uses explicit grid columns for its resizable panes. Fleet rows are materialized ItemsControl children in a scrolling viewport; the fleet window has a 600-pixel minimum height to keep that viewport usable. Full DataGrid, virtualization, chart and docking parity are not claimed. The history uses a bounded text list rather than a chart. Large row stress cases are workloads for measurement, not a production navigation design. Native screenshots and portable screenshots must be inspected separately: software rendering comparison does not measure desktop presentation latency.

## Binding validation

**Binding validation** opens an owned workspace for custom validation rules, `IDataErrorInfo`, `INotifyDataErrorInfo`, exception filtering, routed validation events, and a two-field `BindingGroup` transaction. **Run full scenario** checks invalid input, accepted boundaries, error recovery, rollback, and commit, and displays a detailed receipt. Closing the dashboard also closes this workspace. The [workspace guide](BindingValidation/README.md) describes the individual scenarios and remaining binding and validation limitations.

The **Data grid** workspace includes **Edit online as row** and **Commit row** actions. Select an asset, begin the grouped edit, change its online checkbox, and commit to see a pending value survive the replacement of the editing cell.

**Convert optional flag** demonstrates `NullableBoolConverter` by cycling through the text values `true`, `false` and an empty value, displaying the resulting Boolean or unset state. A Fedora 45 headless Wayland showcase test exercised all three conversions using source-built assemblies and a test-only dependency adjustment; the Windows WPF showcase cross-built. Windows runtime and visual comparison remain unverified.

The dashboard smoke probe opens the workspace, invokes the scenario, checks its full PASS receipt and verifies that closing the workspace removes it from the dashboard's tracked windows. The binding workspace and the other dashboard scenarios run in separate application processes, each with its own 30-second bound. Previously, all scenarios shared one deadline, which Windows portable runs sometimes exceeded. The Skia backend now reuses a bounded set of native shapers for process-lifetime font faces, reducing repeated shaping setup without approximating text widths. See the [wrapped text benchmark](../../benchmarks/RPF.TextLayout.Benchmarks/README.md) for measurements and their scope. The focused tests passed in native Windows WPF, Windows portable RPF and a Fedora 45 WSL graphical session. The Fedora run used Windows-built output with its runtime selection adjusted for the installed .NET 11 release candidate. This check does not establish physical keyboard input or complete validation parity.

## MultiBinding

**MultiBinding** opens two independent name workspaces with converter-backed and formatted bindings, named elements, item templates, fallback values and expression refresh, clear and reapply operations. **Run full MultiBinding scenario** checks both workspaces and their isolation and displays the detailed receipt. The dashboard smoke test runs the scenario in a separately bounded application process and verifies ownership and closure. See the [workspace guide](MultiBinding/README.md) for its supported binding behavior and remaining limitations.

The collection, validation and MultiBinding workspaces provide dark text for their light surfaces, including button and item templates. Dashboard controls supply their own light foregrounds instead of imposing a light TextBlock style application-wide; this also keeps generated `DisplayMemberPath` items readable. The smoke probe checks representative rendered labels, collection items and button captions on each backend, as well as a light heading on the dark dashboard.

## Runtime XAML

**Runtime XAML** opens an owned window that parses a WPF-namespace visual tree, saves an unattached copy and reparses it. The two graphs appear side by side with a comparison status and the serialized XAML. Use **Round trip again** to repeat the operation, **Reload source** to restore the original graph, and either runtime button to exercise its routed click event. The native WPF and portable backends use their respective runtime XAML APIs through a shared adapter. The scenario does not demonstrate resources, templates, event attributes, deferred dictionaries or BAML loading; see the [runtime XAML sample](../RuntimeXamlSample/README.md) for its existing validation scope.

The dashboard smoke probe checks ownership, initial and repeated round trips, the routed button and closure. It passes on Windows WPF, Windows portable RPF and Fedora 45 WSL in an isolated graphical session. The portable dashboard was built on Windows from a freshly packed local SDK feed and a new package cache; the same output passed on Fedora after its runtime configuration was adjusted for the installed .NET 11 release candidate. These checks do not establish full visual or platform parity.

## Collection views

**Collection views** opens an owned workspace for filtering, sorting, current-item synchronization, bound source replacement, grouping and editable transactions. **Run full collection-view scenario** exercises the workspaces and displays a detailed receipt, including add, edit, cancel and refresh behavior. The shared sources are also used by the [standalone validation](../../validation/COHORTS.md), which describes the remaining grouped-presentation and live-shaping limits.

**Cancelable currency navigation** demonstrates a temporary `CurrentChanging` guard, movement before and after the item range, an empty filtered view, and recovery. The dashboard's separately bounded `collection-view` smoke phase checks the full receipt and invokes the Previous, Next, and Reject next move actions. It passed on Windows WPF, Windows portable RPF, and Fedora 45 WSL in a graphical session; those automated actions do not establish physical-input parity.

The dashboard smoke probe opens the workspace, runs its complete receipt and checks closure. It passes on Windows WPF, Windows portable RPF and Fedora 45 WSL in an isolated graphical session. The portable output was built on Windows from a local package feed and run on Fedora with its runtime configuration adjusted to the installed .NET 11 release candidate. The probe does not establish physical input or visual parity.

## Interaction lab

**Inspection gallery** opens an owned offline image viewer with three deterministic synthetic scenes: a thermal survey, optical alignment grid and network signal map. Previous/next wrap through the scenes. Fit frame preserves aspect ratio, Fill frame crops to the available frame, Actual pixels displays the current image at 1×, and Zoom cycles through 1×–3× with scrolling. Fit and Fill follow window resizing and reset zoom to 1×. Grayscale converts the current image to Gray8 with WPF `FormatConvertedBitmap`; clearing it restores the original color image. Center crop uses `CroppedBitmap` to display the central 240 × 135 pixels of the 480 × 270 source. Both choices remain active when changing scenes and can be combined or cleared independently. The color-profile example loads a bundled gradient through `ColorConvertedBitmapExtension`, using the CC0 profiles described in [ICC validation](../../validation/IccMatrixProfile/README.md). These are synthetic examples, not measurements of real equipment. The signed-component examples resolve images and color profiles from a public-signed fixture by version and token, including resource names with literal or escaped semicolons. The dashboard smoke probe checks the sizing controls, cropped pixels, restoration and color-profile source chain.

Use **Interaction lab** in the main dashboard to open the shared [DesktopControlLab](../DesktopControlLab) scene. The dashboard project links its `MainWindow*.cs`, `InteractionWindow.xaml.cs` and `InteractionWindow.xaml`; both SDK variants use those shared sources. The lab is an owned window and closes with the dashboard. It opens only from the launcher, so normal dashboard startup and the four-window benchmark scene retain their existing window set.

The shared lab now includes **Lab → Run** nested commands and **View → Show activity**, a checkable action that keeps its submenu open. `MainWindow.Menu.cs` is picked up by the existing source wildcard. See the [shared menu description and scoped raster/measurement runner](../DesktopControlLab/README.md#shared-desktop-menu); the recorded standalone software rasters and Microsoft shared-source compile are distinct from a new full dashboard execution.

Hold a RepeatButton to add actions, compare press/release Button actions, edit and clear a PasswordBox, resize star-grid panes with a GridSplitter, and open an independent ToolTip or Popup. The lab's responsiveness and memory commands each stop after 120 updates, its visible activity list holds at most 24 rows, and the background command queues at most 64 UI updates. Stop invalidates pending run results, and closing the lab stops its scheduled work. These are interactive exercises; the displayed elapsed time and managed-memory values are not isolated benchmark results.

The dashboard application smoke test invokes the background-update button through its automation peer, waits for all 64 updates, checks the 24 retained rows, observes a stopped run for further UI changes and verifies owned-window cleanup. It does not exercise physical pointer input.

Portable Popup and ToolTip hosting has Linux X11 and core Wayland, Windows Win32 and macOS Cocoa implementations. Linux X11 has local native protocol and real-host lab evidence; core Wayland has a focused WSLg `xdg_popup` integration pass for presentation, repositioning and nested-owner closure. Windows has GNU cross-target Rust checks, and macOS has Rust-only checks that bypass foreign Objective-C compilation. Windows/macOS native execution and broader Wayland compositor coverage remain pending. Microsoft WPF uses its own Windows implementation. See the [desktop interaction guide](../../docs/desktop-interaction-controls.md) for API examples, fixed portable timing defaults, template/automation limits, splitter preview and right-to-left limits, raster checks, capture commands and bounded benchmarks.

The **2026-10-14** SDK-only standalone lab run used local `0.1.0-preview.0.89` packages and the real Rust/X11 host under Xvfb. It produced six [programmatic scene captures and a report](../DesktopControlLab/README.md#local-evidence--2026-10-14). The SDK-only dashboard also passed a strict Release build with zero warnings/errors for each of .NET 8–11 using the same preview.0.89 packages (`artifacts/interaction-sdk-dashboard-all.log`). The build validates compilation of the shared lab source; the captures concern the standalone lab, not a fresh dashboard interaction run. Captures rasterize arranged content after direct property changes; they do not establish physical typing/dragging, operating-system screenshots or Microsoft WPF pixel parity. See the [dated validation record](../../docs/desktop-validation.md) for suite totals and the earlier dashboard evidence.

## Maintenance planner

**Maintenance planner** opens an owned offline planning window with WPF `Calendar`, `DatePicker`, `ListBox`, `Button`, and `ScrollViewer` controls. The scene deliberately uses the fixed November 2026 planning month, with an inclusive production blackout from 14–16 November. The date controls and list share a selection; unavailable days remain visible as disabled list items. Selecting a day updates the selection summary and reservation action. Clearing the selection in any of the three controls clears the others and disables reservation until another day is selected.

A separate French date picker inherits `fr-FR` from its containing panel, demonstrating localized date formatting and the culture's first day of the week independently of the planner selection.

**Show French right-to-left calendar** changes the planner calendar's labels and direction while retaining its selected day. Select the calendar heading twice to see the right-to-left decade range. The same button restores the calendar's initial language and direction; reservations and the other date controls continue to use the shared selection.

The maintenance-planner application smoke checks the French labels, both calendar and item direction, a synthetic Right-arrow selection, the labels after replacing the calendar template, the decade heading and restoration of the original selection and direction. It passed on Windows with Microsoft WPF 11 and portable RPF, and on Fedora 45 WSL under headless Weston, using .NET 11.0.0. The portable runs used the 0.1.0-preview.0.2202 package set with a separately source-built PresentationFramework candidate; they do not verify a complete package set built from current source. The checks use programmatic input and do not establish physical keyboard input or visual parity.

On 26 November 2026, the planner smoke was repeated against a fresh 40-package
feed built from commit `d25e2de40`, with NuGet auditing enabled. Windows and
Fedora 45 each published the portable application and passed the focused test
on .NET 11.0.0; Fedora built and ran its consumer under headless Weston. Each
consumer's 38 restored RPF packages matched the fresh feed's SHA-512 hashes.
The package build also compiled macOS targets, but macOS execution, physical
input and pixel-level visual parity were not tested. The feed predates later
commits, including the calendar boundary changes. Evidence is retained under
`C:/Temp/rpf-showcase-d25e2de40-fresh` and its adjacent pack and publish logs.

Reserve the selected day to add one maintenance slot, then highlight a reservation and cancel it to release the day. Duplicate reservations are disabled. Reservations remain in memory for that planner window only; no operations are sent to equipment or a service. The ordered scheduling model independently enforces range, blackout, duplicate and cancellation rules. Focused TUnit tests cover these rules on Windows and Fedora.

**Next free day** moves forward from the selected day, skipping both the production outage and existing reservations, and requests that the selected item be brought into view. It stops at the end of November without wrapping. The summary shows remaining slots, and cancellation is enabled only when a reservation is highlighted. The scheduling model also supports inclusive next-free-day searches and reports no result when capacity is exhausted. These additions have Windows and Fedora 45 .NET 10/11 TUnit coverage and a clean Windows packaged portable build; fresh desktop interaction verification remains pending.

Selection, reservation and cancellation were exercised in the earlier list-based portable application on Windows and Fedora WSLg and in native WPF 11 on Windows. The new calendar and date-picker selection checks use the dashboard smoke scenario; physical pointer and keyboard interaction remain separate checks. Mouse-wheel scrolling did not visibly move the list in one earlier WSLg attempt; navigation to later dates by scrollbar or keyboard remains unverified there.

The calendar and date-picker popup were also opened and selected with desktop automation on Windows and Fedora 45 WSLg. The Fedora check includes closing and reopening the popup. The systems' default cultures produced different date formats and first weekdays. A further Fedora `en-GB` visual check matched the Windows weekday order, though weekday labels and long-date formatting still differed. These checks do not establish pixel parity or physical-input coverage. On older Wayland compositors an unchanged popup placement no longer requires a reposition request, but a genuinely changed placement remains unsupported when the compositor lacks that protocol operation.

## Media and 3D lab

Use **Media and 3D lab** in the dashboard or interaction window to open the shared C# scene. It includes 48/96-tower scene replacement, shared frozen resources, camera/animation/picking commands, two independent media surfaces, worker-access checks and 120-update mutation/layout measurements. The window closes with its owner and releases retained resources even when a media callback throws. See the [guide](../../docs/desktop-media-viewport-dashboard.md) for optional engine requirements, counter meanings and exact validation limits. Current preview.0.132 local packages support the managed scene/ownership and missing-engine probes; they do not contain the optional native media/viewport engines or establish playback/geometry rendering.

## Incremental WPF control catalog

`ControlCatalogWindow` hosts a separate `ControlCatalog` UserControl with stable named controls for probes. Open it with the main window's Control catalog button. Operator edits, alarm filtering, pause/resume, slider policy, progress, observable history, header templates, GroupBox, Expander and RadioButton exercise the shared live model. The catalog also shows `VisibleSensors` in single and multiple-selection ListBoxes, with an item template bound to each sensor name; changing the search while paused exercises collection removal and insertion without advancing telemetry. Its explicit Stream and Operator tabs bind their content to shared model properties, and a Separator provides a simple presentation element. The acknowledgement button forwards an event to the window and calls the existing view-model action.

The mixed-content panel at the end of the catalog shows text before and after a visual child. Its custom content collection and `IAddChild` implementation use the same append policy; text becomes a displayed `TextBlock` while the original visual remains in sequence. Below it, two custom decorators show implicit and explicit markup for the inherited `Child` property. The following user controls use implicit visual content, explicit `Content` markup and text content; each uses the inherited content contract.

The catalog is separate from the existing four-window benchmark scene. It covers current portable concrete controls plus supported presentation elements; abstract WPF base classes are exercised through their concrete subclasses. The [compatibility ledger](../../docs/control-compatibility.md) lists the full public Microsoft WPF Control-derived inventory, missing implementations, scenario IDs, and pending OS validation. Building either backend does not establish full control parity or cross-platform native interaction success.

The catalog's shared `ShiftThemeDictionary` uses ordinary WPF resource keys and a canonical `OnGettingValue` override. Its counter lets the [content validation probe](../../validation/DecoratorContent/README.md) verify actual brush-consumer dispatch during theme updates alongside focused rendered pixel changes. The override keeps the base cache policy; the separate [resource-hook example](../../validation/COHORTS.md) exercises changing, uncached values and ownership checks.
## Rich report editor

Use **Rich report editor** in the main dashboard to open the large editable operations report. The reusable `RichTextRibbon` UserControl raises `EditRequested` events; its host applies formatting to the selection or future caret input. It provides font family/size, bold/italic/underline, foreground/highlight colors, paragraph alignment, clipboard operations, undo/redo, and image/hyperlink insertion.

The editor's **Spelling example** opens plain and rich text fields with a misspelled sentence. Check the first suggestions, correct or ignore them, reset the text, switch the plain editor's flow direction, try `photo` or similar letters, or edit and use the default context menu. The available suggestions depend on the platform dictionary; see [spell checking](../../docs/spell-check.md) for RPF dictionary setup. A Fedora 45 headless smoke checks the actions and dictionary-driven suggestions, including a large related-character group, with an isolated test dictionary; the WPF build has not been run on Windows for this example.

The seeded document includes styled text, four paragraph alignments, an embedded local bitmap, a sample hyperlink, Unicode text, and enough content to demonstrate scrolling. Stream controls save an in-memory snapshot and load it back. **Inspect all formats** exercises Text, UnicodeText, RTF, HTML, XAML, and XamlPackage where the active backend supports them. Native WPF does not support HTML or UnicodeText through `TextRange.Save`; the same shared source reports those capabilities via `CanSave`. Unicode text remains a supported clipboard format. Plain text intentionally omits rich formatting. The editor opens only on the explicit dashboard button, so benchmark scenes retain their existing window set.

Portable Linux clipboard paths include X11 and core Wayland. Core Wayland publication needs a focused RPF window plus genuine input and keeps the publishing process alive as selection owner; persistent `copy=true` ownership is not available without a compositor clipboard manager. The host preserves exact rich representations between RPF processes and advertises standard text, RTF, HTML, XAML and image MIME types for interoperability. This allows the same editor commands and document payloads to run on native Windows WPF, Windows Portable RPF and pure Linux RPF while retaining each operating system's ownership rules.

The injected dashboard smoke probe opens this window, checks its editor bounds and embedded content, invokes the ribbon, verifies selection and caret formatting, round-trips the four native WPF stream formats, and performs copy/paste. Separate TUnit tests exercise keyboard input with combined future-input formatting and independent clipboard writer/reader processes. Native interaction, font fallback, bidi text, scrolling chrome and document structures still have compatibility gaps; the demonstration is not proof of complete RichTextBox parity.

The 17 October 2026 local parity replay produced the same 55 probe results on native Windows WPF, Windows Portable RPF, Linux RPF over X11, and Linux RPF over core Wayland; all boolean results were true. The Wayland replay removed `DISPLAY`, waited for a real click on the **Pause live updates** checkbox, and therefore could not satisfy the clipboard test through X11 or a synthetic input serial. This is focused dashboard and clipboard evidence, not a claim of full WPF or compositor parity.


### Folder chooser dispatcher experiment

Open **Folder chooser** and select an isolated shutdown experiment. The owned and ownerless actions call the chooser on the isolated application's dispatcher and request shutdown after two seconds. The showcase's own dispatcher stays running.

The direct-caller and already-finished-caller actions use a separate caller thread without its own `Dispatcher.Run`; the latter requests shutdown before calling the chooser. `Application.Run` remains active on the isolated application's thread. Receipts record observed dispatcher flags, callback count, caller identity and any exception. Choose a folder or cancel to finish when a chooser is shown. Native startup may exceed the request delay, so inspect the receipt rather than assuming an ordering. The parent bounds each experiment to 30 seconds and terminates only the process it started if needed; that outcome is explicitly reported as a time limit, not chooser cancellation. Closing the workspace also stops its owned experiment. If the two stop signals overlap, the first observed signal determines the reported reason. If waiting for the child fails, the parent also attempts termination and a bounded join, and reports cleanup errors along with the original failure. Receipts are retained in the reported temporary path; error messages may contain paths. Source-linked Fedora tests cover caller dispatcher ordering and worker failures without opening a chooser. The new modes have not yet been verified with native Windows or Fedora choosers.

The actions are enabled on Windows and Linux. macOS native behavior has not been verified. Launch arguments support both apphost and dotnet-hosted execution.

On 29 November 2026, five source-linked caller lifecycle cases passed without skips on Fedora 45 and Windows using the same .NET 11 test assembly and existing RPF framework binaries. They exercise real dispatcher threads, including the Windows STA assertion, but do not open a chooser. The Windows report is transient under `\\wsl.localhost\RPF-Fedora45-Dev\dev\shm\rpf-windows-caller-35aa7176a4504979bf87bcd7171acb33\results`.

On 29 November 2026, the source-linked runner and protocol suite passed 25 TUnit cases without skips on Fedora 45 and Windows using the same .NET 11 test assembly. The focused source build used the repository analyzer packages and produced no warnings or errors. Tests use fake children and do not open a chooser; the Windows report is transient under `\\wsl.localhost\RPF-Fedora45-Dev\dev\shm\rpf-windows-runner-070fd7a3c9544ad7a5fdf91b1d081297\results`. These checks do not establish full-showcase, native dialog or visual behavior.

Prior Windows verification for the owned and ownerless modes: the showcase built with zero warnings/errors on Microsoft WPF 11 and portable RPF. All 37 Dashboard TUnit cases passed (11 new process/protocol cases), including literal argument boundaries, both host forms, ownership modes, normal completion, missing receipt, deadline, workspace cancellation and cancellation before launch. Native Windows WPF checks exercised both ownership modes and the actual ownerless workspace action; the parent reported exit 0 and remained running. These earlier results do not cover the new caller modes.

A separate isolated portable output used the current source-built presentation dependency closure from the official Presentation test cohort, with matching hashes for 12 framework assemblies. Both owned and ownerless native choosers stayed open after shutdown started, returned false after cancellation, emitted ShutdownFinished and exited naturally. Platform, rendering and native-host dependencies in that output still came from package cohort 0.1.0-preview.0.2202; this is not a complete source-built SDK/package verification. The unmodified older package-only output opened the chooser but needed its watchdog after cancellation, so it does not validate the dispatcher repair. Windows semantic UI queries failed in ComputerRun; the workspace action was exercised using observed screenshots and coordinate input instead.

On Fedora 45 WSL2, the current showcase source and focused Dashboard tests built without warnings or errors, and the 11 runner tests passed. An isolated output overlaid current source-built presentation dependencies onto the older packaged platform and rendering cohort. With a private Weston compositor for the RPF host and Xvfb for the GTK X11 chooser, both ownership modes completed after cancellation and reported the observed shutdown order. On headless Wayland, both modes reached the shutdown return with an open chooser; without chooser input they reached the 35-second child watchdog, so cancellation and full completion were not verified on that backend. Those runs did not verify physical input, a full current-source package cohort or macOS UI execution. Fedora evidence is under `/home/rpf/showcase-shutdown-current`.

On Windows, a later isolated build at revision `40cbefb8f` compiled the showcase with 38 RPF libraries resolved as source projects and no RPF package dependencies. Twenty-five project runtime assemblies and 15 presentation assemblies matched their source outputs by hash. Both native ownership modes completed after cancellation, and the actual ownerless workspace action reported a successful child exit while the main showcase continued running. This build required temporary target-framework overrides and copied output-path aliases for `CompatibilityControls`; it is not an unmodified standard SDK build. Existing native binaries and XAML compiler tooling were reused, and acceptance callbacks were not exercised. The recipe, hashes and observations are under `C:/Temp/rpf-showcase-current-source`.

A later Fedora run built 40 RPF packages, the SDK and XAML compiler from an isolated source snapshot at revision `40cbefb8f`, then built the showcase against that single new cohort without an older RPF package overlay. An audit found every first-party package dependency in the same cohort and matched 156 packaged managed assembly entries to source outputs. All 36 RPF package dependencies in the resulting application used the new cohort; two local signed-resource fixture projects retained their intentional separate versions. Both owned and ownerless GTK X11 cancellation experiments completed with a private Weston host and Xvfb chooser. Both headless Wayland experiments reached the shutdown return but then hit the watchdog without input; completed Wayland interaction remains unverified. The snapshot included pre-existing working-tree changes, of which the only modified production file was macOS-specific and excluded from the Linux build. Native libraries and external toolchain binaries were reused; Servo and FFmpeg engines were not exercised. The build and runtime evidence is under `/home/rpf/showcase-current-cohort-20261126`.
