# Nexus Operations dashboard

A shared-source infrastructure dashboard composed from twelve custom UserControls in a separate control library, a standalone ReactiveUI.Primitives telemetry service, and a WPF application. The main window opens three live views: fleet diagnostics, alert command center, and resource observatory. Every window binds to one view model and one 20 Hz producer.

The main dashboard scrolls in both directions when its content exceeds the available window size. Its application smoke test resizes the window and checks that the lower action buttons remain reachable; it uses programmatic scrolling rather than physical mouse input.

The **SDK switch** workspace demonstrates a templated button whose click updates a bound property through `INotifyPropertyChanged`. The dashboard smoke test invokes the routed click and checks the updated label and window lifecycle.

The **Reactive frame** workspace changes a validated reactive property, renders the resulting rectangles to a PNG, previews the frame and saves it to a chosen path. Its smoke test checks the changed pixels and saved bytes.

The **Parent-change lifecycle** workspace observes loaded and unloaded events when a data-context callback throws during detach or nested reparenting. It reports exception identity, ownership and deferred lifecycle counts; its expected observations are not a claim of WPF parity.

The **Value serialization** workspace round-trips a timestamp through direct and discovered serializers, a custom distance value, and a context-provided reference serializer. It reports each serialized form and whether the original value was preserved.

The **Migration resources** workspace combines a bound click counter with a merged dictionary containing brushes, an implicit text style and keyed styles. Its dictionary is scoped to the workspace so its implicit style does not affect other dashboard windows.

The **Reusable control compatibility** workspace hosts a separately compiled control library. It exercises public dependency properties, isolated namescopes and resources, two-way editing, bubbling routed events and live reparenting; its status reports the combined result after each action.

The smoke suite also closes the three owned live views and immediately resizes the main window. This checks that a delayed KWin activation configure cannot restore the old size over the application's request.

The **Routed commands** workspace exercises command routing, can-execute checks, preview handlers and isolation across two composed controls. Its full scenario reports the results in the window. The dashboard smoke tests open the workspace, run the scenario, check its text contrast and verify that closing it removes the owned window.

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

The workspace's **Run 3D edge cases** report evaluates the same public API cases as the Windows math oracle, showing each result or exception independently. It includes default values, nonfinite and tiny matrices, empty bounds, culture-specific conversion, quaternion interpolation, degenerate inputs and serializable metadata for 2D and 3D geometry values, `Thickness` localization metadata, and invariant and French `Thickness` text conversion with `Auto` lengths. The report is an observation of the selected backend, not a claim that all its results match WPF.

On 2026-11-19 the Fedora 45 Weston smoke test checked all 54 report rows, representative values, repeatability and restoration of the caller's culture. The WPF reference cross-build passed; Windows execution and visual comparison remain unverified.

The **Linux D-Bus** workspace opens a session, system or explicitly addressed bus on request and displays its ID, the connection's unique name, daemon ownership and the current names. Each query has a ten-second cancellation budget and disposes its connection. The portable build uses the optional Linux D-Bus transport; the Windows WPF build reports that the workspace requires the Linux portable build.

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

Both UI projects include `.csproj.before` files whose only difference is `Microsoft.NET.Sdk` instead of `RPF.Sdk`. Build those baseline projects with `RPFBackend=WindowsWpf` to select the Windows framework matrix. No backend-specific application or control implementation is used. The optional benchmark probe is injected through `RPFAdvancedProbeSource`; it is separate instrumentation for software rendering.

## Workloads and controls

**Folder chooser** opens an opt-in laboratory for `OpenFolderDialog`. Set the title, directory hints, initial name, custom place and optional client GUID, then choose single or multiple selection and the recent, link, hidden-item and validation options. Reset dialog options calls `Reset` and displays the restored values, including clearing an invalid GUID; the `FolderOk` veto choice remains selected because reset retains event subscribers. The veto switch rejects selections; cancel the modal chooser and clear the switch to accept a selection on the next attempt. Accepted paths, the first path and safe folder names appear in the lab; cancellation clears the details. Native chooser behavior varies by platform; consult [file dialog limitations](../../docs/file-dialogs.md). The chooser is opened only when requested and is not part of the benchmark scene.

For an isolated folder-lab smoke test, build the portable dashboard with `-p:RPFApplicationProbeSource=<absolute-path-to-scripts/FolderDialogApplicationProbe.cs> -p:AllowUnsafeBlocks=true`, set `RPF_FOLDER_LAB_APP` to the resulting application DLL, and run `FolderDialogApplicationTests` from `tests/RPF.App.Smoke.Tests`. The probe checks safe-name display and cancellation using a supplied single-folder result, the reset values and retained veto choice, then opens the native chooser and checks its cancellation result. On Linux it sends a synthetic GTK cancel response; on Windows an interactive desktop operator must cancel the chooser. The multi-selection test requires `RPF_FOLDER_LAB_MULTI_ROOT` to name a directory containing `First` and `Second` folders; on Linux, set `RPF_FOLDER_LAB_AUTO_MULTI=1` to select and accept them programmatically. The test checks both returned paths and their safe-name display. Tests time out and terminate their child processes if the chooser does not complete. For a headless Fedora session, GTK must use the same Wayland display as the RPF owner. The cancellation and programmatic multi-selection scenarios passed on Fedora 45 under headless Weston on 2026-11-19; the Windows WPF showcase cross-built, but Windows execution and visual comparison remain unverified. These checks do not exercise physical input or establish complete dialog parity.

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

The main dashboard uses nested StackPanels; the interaction lab uses explicit grid columns for its resizable panes. Fleet rows are materialized ItemsControl children in a scrolling viewport; the fleet window has a 600-pixel minimum height to keep that viewport usable. Virtualization, DataGrid, charts, and docking are not claimed. The history uses a bounded text list rather than a chart. Large row stress cases are workloads for measurement, not a production navigation design. Native screenshots and portable screenshots must be inspected separately: software rendering comparison does not measure desktop presentation latency.

## Binding validation

**Binding validation** opens an owned workspace for custom validation rules, `IDataErrorInfo`, `INotifyDataErrorInfo`, exception filtering, routed validation events, and a two-field `BindingGroup` transaction. **Run full scenario** checks invalid input, accepted boundaries, error recovery, rollback, and commit, and displays a detailed receipt. Closing the dashboard also closes this workspace. The [workspace guide](BindingValidation/README.md) describes the individual scenarios and remaining binding and validation limitations.

The dashboard smoke probe opens the workspace, invokes the scenario, checks its full PASS receipt and verifies that closing the workspace removes it from the dashboard's tracked windows. The binding workspace and the other dashboard scenarios run in separate application processes, each with its own 30-second bound. Previously, all scenarios shared one deadline, which Windows portable runs sometimes exceeded. The Skia backend now reuses a bounded set of native shapers for process-lifetime font faces, reducing repeated shaping setup without approximating text widths. See the [wrapped text benchmark](../../benchmarks/RPF.TextLayout.Benchmarks/README.md) for measurements and their scope. The focused tests passed in native Windows WPF, Windows portable RPF and a Fedora 45 WSL graphical session. The Fedora run used Windows-built output with its runtime selection adjusted for the installed .NET 11 release candidate. This check does not establish physical keyboard input or complete validation parity.

## MultiBinding

**MultiBinding** opens two independent name workspaces with converter-backed and formatted bindings, named elements, item templates, fallback values and expression refresh, clear and reapply operations. **Run full MultiBinding scenario** checks both workspaces and their isolation and displays the detailed receipt. The dashboard smoke test runs the scenario in a separately bounded application process and verifies ownership and closure. See the [workspace guide](MultiBinding/README.md) for its supported binding behavior and remaining limitations.

The collection, validation and MultiBinding workspaces provide dark text for their light surfaces, including button and item templates. Dashboard controls supply their own light foregrounds instead of imposing a light TextBlock style application-wide; this also keeps generated `DisplayMemberPath` items readable. The smoke probe checks representative rendered labels, collection items and button captions on each backend, as well as a light heading on the dark dashboard.

## Runtime XAML

**Runtime XAML** opens an owned window that parses a WPF-namespace visual tree, saves an unattached copy and reparses it. The two graphs appear side by side with a comparison status and the serialized XAML. Use **Round trip again** to repeat the operation, **Reload source** to restore the original graph, and either runtime button to exercise its routed click event. The native WPF and portable backends use their respective runtime XAML APIs through a shared adapter. The scenario does not demonstrate resources, templates, event attributes, deferred dictionaries or BAML loading; see the [runtime XAML sample](../RuntimeXamlSample/README.md) for its existing validation scope.

The dashboard smoke probe checks ownership, initial and repeated round trips, the routed button and closure. It passes on Windows WPF, Windows portable RPF and Fedora 45 WSL in an isolated graphical session. The portable dashboard was built on Windows from a freshly packed local SDK feed and a new package cache; the same output passed on Fedora after its runtime configuration was adjusted for the installed .NET 11 release candidate. These checks do not establish full visual or platform parity.

## Collection views

**Collection views** opens an owned workspace for filtering, sorting, current-item synchronization, bound source replacement, grouping and editable transactions. **Run full collection-view scenario** exercises the workspaces and displays a detailed receipt, including add, edit, cancel and refresh behavior. The shared sources are also used by the [standalone validation](../../validation/CollectionViewWorkspaceSample/README.md), which describes the remaining grouped-presentation and live-shaping limits.

**Cancelable currency navigation** demonstrates a temporary `CurrentChanging` guard, movement before and after the item range, an empty filtered view, and recovery. The dashboard's separately bounded `collection-view` smoke phase checks the full receipt and invokes the Previous, Next, and Reject next move actions. It passed on Windows WPF, Windows portable RPF, and Fedora 45 WSL in a graphical session; those automated actions do not establish physical-input parity.

The dashboard smoke probe opens the workspace, runs its complete receipt and checks closure. It passes on Windows WPF, Windows portable RPF and Fedora 45 WSL in an isolated graphical session. The portable output was built on Windows from a local package feed and run on Fedora with its runtime configuration adjusted to the installed .NET 11 release candidate. The probe does not establish physical input or visual parity.

## Interaction lab

**Inspection gallery** opens an owned offline image viewer with three deterministic synthetic scenes: a thermal survey, optical alignment grid and network signal map. Previous/next wrap through the scenes. Fit frame preserves aspect ratio, Fill frame crops to the available frame, Actual pixels displays the current image at 1×, and Zoom cycles through 1×–3× with scrolling. Fit and Fill follow window resizing and reset zoom to 1×. Grayscale converts the current image to Gray8 with WPF `FormatConvertedBitmap`; clearing it restores the original color image. Center crop uses `CroppedBitmap` to display the central 240 × 135 pixels of the 480 × 270 source. Both choices remain active when changing scenes and can be combined or cleared independently. Images are generated as opaque BGRA32 rasters; no camera, network connection or external files are needed. These are synthetic examples, not measurements of real equipment. The dashboard smoke probe checks the sizing controls, compares cropped grayscale pixels to the corresponding source region and verifies restoration.

Use **Interaction lab** in the main dashboard to open the shared [DesktopControlLab](../DesktopControlLab) scene. The dashboard project links its `MainWindow*.cs`, `InteractionWindow.xaml.cs` and `InteractionWindow.xaml`; both SDK variants use those shared sources. The lab is an owned window and closes with the dashboard. It opens only from the launcher, so normal dashboard startup and the four-window benchmark scene retain their existing window set.

The shared lab now includes **Lab → Run** nested commands and **View → Show activity**, a checkable action that keeps its submenu open. `MainWindow.Menu.cs` is picked up by the existing source wildcard. See the [shared menu description and scoped raster/measurement runner](../DesktopControlLab/README.md#shared-desktop-menu); the recorded standalone software rasters and Microsoft shared-source compile are distinct from a new full dashboard execution.

Hold a RepeatButton to add actions, compare press/release Button actions, edit and clear a PasswordBox, resize star-grid panes with a GridSplitter, and open an independent ToolTip or Popup. The lab's responsiveness and memory commands each stop after 120 updates, its visible activity list holds at most 24 rows, and the background command queues at most 64 UI updates. Stop invalidates pending run results, and closing the lab stops its scheduled work. These are interactive exercises; the displayed elapsed time and managed-memory values are not isolated benchmark results.

The dashboard application smoke test invokes the background-update button through its automation peer, waits for all 64 updates, checks the 24 retained rows, observes a stopped run for further UI changes and verifies owned-window cleanup. It does not exercise physical pointer input.

Portable Popup and ToolTip hosting has Linux X11 and core Wayland, Windows Win32 and macOS Cocoa implementations. Linux X11 has local native protocol and real-host lab evidence; core Wayland has a focused WSLg `xdg_popup` integration pass for presentation, repositioning and nested-owner closure. Windows has GNU cross-target Rust checks, and macOS has Rust-only checks that bypass foreign Objective-C compilation. Windows/macOS native execution and broader Wayland compositor coverage remain pending. Microsoft WPF uses its own Windows implementation. See the [desktop interaction guide](../../docs/desktop-interaction-controls.md) for API examples, fixed portable timing defaults, template/automation limits, splitter preview and right-to-left limits, raster checks, capture commands and bounded benchmarks.

The **2026-10-14** SDK-only standalone lab run used local `0.1.0-preview.0.89` packages and the real Rust/X11 host under Xvfb. It produced six [programmatic scene captures and a report](../DesktopControlLab/README.md#local-evidence--2026-10-14). The SDK-only dashboard also passed a strict Release build with zero warnings/errors for each of .NET 8–11 using the same preview.0.89 packages (`artifacts/interaction-sdk-dashboard-all.log`). The build validates compilation of the shared lab source; the captures concern the standalone lab, not a fresh dashboard interaction run. Captures rasterize arranged content after direct property changes; they do not establish physical typing/dragging, operating-system screenshots or Microsoft WPF pixel parity. See the [dated validation record](../../docs/desktop-validation.md) for suite totals and the earlier dashboard evidence.

## Maintenance planner

**Maintenance planner** opens an owned offline planning window with WPF `Calendar`, `DatePicker`, `ListBox`, `Button`, and `ScrollViewer` controls. The scene deliberately uses the fixed November 2026 planning month, with an inclusive production blackout from 14–16 November. The date controls and list share a selection; unavailable days remain visible as disabled list items. Selecting a day updates the selection summary and reservation action. Clearing the selection in any of the three controls clears the others and disables reservation until another day is selected.

A separate French date picker inherits `fr-FR` from its containing panel, demonstrating localized date formatting and the culture's first day of the week independently of the planner selection.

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

The catalog's shared `ShiftThemeDictionary` uses ordinary WPF resource keys and a canonical `OnGettingValue` override. Its counter lets the [content validation probe](../../validation/DecoratorContent/README.md) verify actual brush-consumer dispatch during theme updates alongside focused rendered pixel changes. The override keeps the base cache policy; the separate [resource-hook example](../../validation/ResourceDictionaryValueHooks/README.md) exercises changing, uncached values and ownership checks.
## Rich report editor

Use **Rich report editor** in the main dashboard to open the large editable operations report. The reusable `RichTextRibbon` UserControl raises `EditRequested` events; its host applies formatting to the selection or future caret input. It provides font family/size, bold/italic/underline, foreground/highlight colors, paragraph alignment, clipboard operations, undo/redo, and image/hyperlink insertion.

The seeded document includes styled text, four paragraph alignments, an embedded local bitmap, a sample hyperlink, Unicode text, and enough content to demonstrate scrolling. Stream controls save an in-memory snapshot and load it back. **Inspect all formats** exercises Text, UnicodeText, RTF, HTML, XAML, and XamlPackage where the active backend supports them. Native WPF does not support HTML or UnicodeText through `TextRange.Save`; the same shared source reports those capabilities via `CanSave`. Unicode text remains a supported clipboard format. Plain text intentionally omits rich formatting. The editor opens only on the explicit dashboard button, so benchmark scenes retain their existing window set.

Portable Linux clipboard paths include X11 and core Wayland. Core Wayland publication needs a focused RPF window plus genuine input and keeps the publishing process alive as selection owner; persistent `copy=true` ownership is not available without a compositor clipboard manager. The host preserves exact rich representations between RPF processes and advertises standard text, RTF, HTML, XAML and image MIME types for interoperability. This allows the same editor commands and document payloads to run on native Windows WPF, Windows Portable RPF and pure Linux RPF while retaining each operating system's ownership rules.

The injected dashboard smoke probe opens this window, checks its editor bounds and embedded content, invokes the ribbon, verifies selection and caret formatting, round-trips the four native WPF stream formats, and performs copy/paste. Separate TUnit tests exercise keyboard input with combined future-input formatting and independent clipboard writer/reader processes. Native interaction, font fallback, bidi text, scrolling chrome and document structures still have compatibility gaps; the demonstration is not proof of complete RichTextBox parity.

The 17 October 2026 local parity replay produced the same 55 probe results on native Windows WPF, Windows Portable RPF, Linux RPF over X11, and Linux RPF over core Wayland; all boolean results were true. The Wayland replay removed `DISPLAY`, waited for a real click on the **Pause live updates** checkbox, and therefore could not satisfy the clipboard test through X11 or a synthetic input serial. This is focused dashboard and clipboard evidence, not a claim of full WPF or compositor parity.

