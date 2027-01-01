# Missing WPF API by assembly

**WPF 11.0.0** · **10 types with open code work** · **12 open items**

All 19 in-scope assemblies expose the expected public type and member names. The core work list covers 33 types with remaining implementation or verification work. Eight additional types in XPS, printing and Ribbon have partial implementations.

## Public API coverage

| Assembly | Missing types | Missing members | Partial types outside the core list | Members on those types |
|---|---:|---:|---:|---:|
| PresentationFramework | 0 | 0 | 0 | 0 |
| PresentationCore | 0 | 0 | 0 | 0 |
| WindowsBase | 0 | 0 | 0 | 0 |
| System.Xaml | 0 | 0 | 0 | 0 |
| UIAutomationTypes | 0 | 0 | 0 | 0 |
| UIAutomationProvider | 0 | 0 | 0 | 0 |
| UIAutomationClient | 0 | 0 | 0 | 0 |
| ReachFramework | 0 | 0 | 1 | 8 |
| System.Printing | 0 | 0 | 6 | 240 |
| System.Windows.Controls.Ribbon | 0 | 0 | 1 | 91 |
| PresentationFramework.Aero | 0 | 0 | 0 | 0 |
| PresentationFramework.Aero2 | 0 | 0 | 0 | 0 |
| PresentationFramework.AeroLite | 0 | 0 | 0 | 0 |
| PresentationFramework.Classic | 0 | 0 | 0 | 0 |
| PresentationFramework.Luna | 0 | 0 | 0 | 0 |
| PresentationFramework.Royale | 0 | 0 | 0 | 0 |
| UIAutomationClientSideProviders | 0 | 0 | 0 | 0 |
| PresentationUI | 0 | 0 | 0 | 0 |
| System.Windows.Presentation | 0 | 0 | 0 | 0 |
| **Total** | **0** | **0** | **8** | **339** |

The 339 members describe the full public surface of the eight partial types. Some already work. Use the full ReachFramework and System.Printing builds for the [member comparison](../tools/MissingApiInventory/MemberDiff.cs). `WindowsFormsIntegration` is outside the pure WPF scope.

## Work status of the remaining entries

Each core type appears in one category. The open item count measures separate code gaps within a type. Host-dependent work requires a native desktop session or device. The separate AD RMS category covers code-complete entries that need a licensing service for end-to-end tests. Verification entries specify the behavior that still needs comparison or confirmation.

| Assembly | Open code work | Needs a Windows or macOS host | Awaiting Windows/macOS verification only | Code complete, awaiting AD RMS | Owner decision | Entries |
|---|---:|---:|---:|---:|---:|---:|
| PresentationFramework | 4 | 3 | 9 | 0 | 0 | 16 |
| PresentationCore | 6 | 1 | 3 | 0 | 0 | 10 |
| WindowsBase | 0 | 0 | 0 | 7 | 0 | 7 |
| UIAutomationTypes | 0 | 0 | 0 | 0 | 0 | 0 |
| UIAutomationProvider | 0 | 0 | 0 | 0 | 0 | 0 |
| **Total** | **10** | **4** | **12** | **7** | **0** | **33** |

The 10 types below account for **12 open code items**. Parentheses give the item count for each type.

### Open code work (10 entries)

#### PresentationFramework.dll

- `Microsoft.Win32.OpenFolderDialog` (2) — Check modal ownership and Wayland parenting without `xdg-foreign`. On Windows the managed modal and option suite passed 55 tests without skips on each of .NET 10 and 11. All five [native AppKit tests](https://github.com/reactiveui/ReactivePresentationFoundation/actions/runs/53095609644/job/164417251754) passed on macOS with .NET 11 without skips. They cover panel settings in both states, recent folders, cancellation of the requested sheet with a second window present and application-modal cancellation. GTK captures chooser settings before dispatcher callbacks. A two-show option mutation and four keyboard navigation cases passed without skips on Fedora X11 and nested Wayland on both .NET 10 and 11. Closing the chooser stops subsequent shortcut lookups and discards late results. A synchronous operating system call already in progress can still run to completion. The managed GTK suite passed 72 tests on Fedora and 61 on Windows with 11 platform skips per runtime. Mutation, live custom places and worker shutdown passed on both X11 and nested Wayland under .NET 11. On Fedora x64, the strict .NET 10 Native AOT suite passed 45 known-folder and cancellation tests without skips, plus separate disabled-home and trailing-separator checks. On Fedora x64 with .NET 11, the rooted navigation tree, watcher cleanup, refresh, reentrancy and shutdown suites passed 20 tests per backend on X11 and nested Wayland without skips. A separate post-shutdown acceptance run passed one case and skipped three per backend. On Weston without `xdg-foreign`, owner cancellation, owner closure, exit-frame handling and focus selection with two active windows passed. Two single-active-window tests failed their setup on Weston because both windows remained active. Both passed on Sway 1.12 with `xdg-foreign`. On Fedora x64 with .NET 10 and 11, two explicit-owner cases passed four times per runtime on Weston and once per runtime on Sway without skips. Only the owner blocked input across a veto, both windows kept their enabled state, cancellation restored input and a frame exit request preserved the chooser. Sway traces recorded `set_parent_of` for the chooser. Weston did not expose an exporter or importer. Native stacking without that protocol remains open. Fedora GTK 3.24.52 passed the X11 and Wayland checks for shortcut mutation, cancellation, late arrivals, selection, rebuilds and navigation. X11 also preserved two user bookmarks. The Native AOT sidebar suite passed six tests on each display backend, including one live chooser test. The Windows WPF 11 sidebar suite passed eight tests without skips. All 14 activated rows matched their registered Shell targets in forward and reversed literal and mixed lists. On Fedora x64, strict .NET 10 and 11 Native AOT builds each passed both full-dialog suite tests without skips on X11 and Wayland. The chooser vetoed the first selection and returned the Unicode folder on retry. This direct framework test does not establish SDK application publish support. The worker and shortcut suite passed 36 tests on Fedora and 31 on Windows with five Unix-only skips. Five Fedora Native AOT cancellation tests passed. On Fedora X11 and nested Wayland, Return navigated to relative and absolute Unicode folders before Select raised `FolderOk` with either `ValidateNames` setting. File-list Return and double-click passed with history enabled, disabled and vetoed. With either validation setting, Windows WPF 11 and GTK accepted relative, quoted and trailing-separator folder names and rejected files and missing directories. Default GTK selection strips trailing separators except at the filesystem root. Windows and GTK returned the parent for missing absolute wildcard names with both validation settings. Relative patterns did not select the parent. GTK preserves existing literal Unix names and checks the final entry without following dangling links. The focused .NET 11 path and acceptance suite passed 110 tests on Fedora and 81 on Windows with 29 Unix-only skips. On .NET 10 and 11 the platform selection suite passed 22 tests on Fedora and 18 on Windows with four Unix-only skips per runtime. On X11 and nested Wayland, six native suites passed per backend without skips, covering typed names and links, recent history responses, persistence, identity races and both queue-capacity cases. The capacity tests inject a pending queue on the GTK dispatcher.
- `System.Windows.Documents.FlowDocument` (1) — Bound inherited property refresh, nested model collection and incremental model reuse. Attaching a subtree can still propagate properties across descendants in one turn. Fresh copies yield between blocks, list items, table columns, row groups, rows, cells and inlines, including nested spans and the contents of figures and floaters. A fresh layout description yields between blocks and after batches of up to 128 glyphs or units. Final grouping yields between columns and publishes only complete page ranges. Column fingerprints yield after at most 64 text chunks, between nested boxes and between bands of a painted box. Page comparisons yield between pages. Revision changes discard partial descriptions, page ranges and comparison results before notifying listeners. The planner yields between reused, new and trailing columns and during long line scans. Edits involving figures and split floaters reuse unchanged layout and match fresh pages after resizing embedded children and changing anchored text. All 132 focused pagination and page notification tests passed without skips on Windows and Fedora on both .NET 10 and 11, including edits between slices and clearing and refilling a document.
- `System.Windows.SystemParameters` (1) — Resolve remaining portable frame, scrollbar and caption dimensions on Linux and resize border dimensions on macOS. The frame uses the host's horizontal and vertical borders and caption. KDE Folder View sizes, activity changes, the expanded slider and fallback to global settings passed a file-based Fedora check. See [desktop measurements](platform/system-settings.md#window-dimensions).
- `System.Windows.Window` (1) — Handle initial bounds across window states, DPI changes and size constraints. Check Wayland compositor sizing, macOS geometry, Windows DWM backdrops and the system menu.

#### PresentationCore.dll

- `System.Windows.Input.InputMethod` (1) — Read back IME state and configuration on live hosts. Wayland and IBus approximate the open state and lack reliable conversion and sentence modes.
- `System.Windows.Media.GlyphRun` (2) — Simple convex TrueType contours match the Windows WPF upright and sideways samples with regular and simulated italic faces. Finish curve normalization for complex contours and verify sideways oblique CFF and simulated bold outlines.
- `System.Windows.Media.GlyphRunDrawing` (1) — Match hinted WPF glyph rasterization, including empty render output.
- `System.Windows.Media.Imaging.BitmapDecoder` (1) — Match WIC CMYK display conversion for TIFF and JPEG XR frames on Linux and macOS. On Windows x64, a perceptual ICM transform in `BEST_MODE` from the installed RSWOP to sRGB profiles, truncating each 16-bit result by integer division by 257, matched WPF 11 on 65,536 generated colors and all 651 fixture pixels. A portable equivalent is still needed.
- `System.Windows.Media.Imaging.BitmapImage` (1) — Match WIC JPEG XR CMYK display conversion on Linux and macOS. Four TIFF and JPEG XR URI cache cases passed on WPF 11. RPF passed all 15 focused imaging cases on each of Windows and Fedora under .NET 10 and 11 without skips. Both platforms check the original ink samples and reuse of the cached format in either load order. Only Windows checks display bytes against WPF.
- `System.Windows.Media.Imaging.ColorConvertedBitmap` (1) — Match Windows rounding and wide-gamut clipping in the managed color converter.

### Needs a Windows or macOS host (4 entries)

#### PresentationFramework.dll

- `System.Windows.Controls.InkPresenter` — Verify a live Windows high-contrast theme switch. Controlled palette changes redraw strokes and hide highlighters.
- `System.Windows.Controls.PrintDialog` — Verify the macOS panel ticket in the isolated RPF print job and XPS document. With a sample ticket, the print-dialog and backend suites passed 14 cases on Fedora and nine on Windows (five excluded on Windows) under both .NET 10 and 11. Native panel acceptance and cancellation are covered. The paired test awaits a macOS run.
- `System.Windows.Controls.RichTextBox` — Check cross-process OLE clipboard and drag data, caret direction at embedded objects, rich text edits and pagination on desktop hosts. Keep distinct caret positions at shared UTF-16 offsets.

#### PresentationCore.dll

- `System.Windows.Interop.HwndSource` — Verify child focus, IME routing and GPU buffers with a real Wayland compositor and IBus daemon. Eight AppKit window and input-source cases passed on macOS arm64 without skips, including child mask coordinates, clearing and detaching, and the four child positioning combinations.

### Code complete — awaiting a valid AD RMS environment (7 entries)

All seven WindowsBase implementations are code complete. End-to-end verification requires an activated Active Directory Rights Management Services (AD RMS) system and valid licenses. Offline tests cannot establish successful activation, license acquisition or binding.

#### WindowsBase.dll

- `System.IO.Packaging.EncryptedPackageEnvelope` — Open WPF-protected packages and round-trip signed publish and use licenses.
- `System.IO.Packaging.RightsManagementInformation` — Read and write license information in WPF-created protected packages.
- `System.Security.RightsManagement.CryptoProvider` — Exercise encryption and decryption with a bound use license.
- `System.Security.RightsManagement.PublishLicense` — Acquire a use license from a valid signed publish license.
- `System.Security.RightsManagement.SecureEnvironment` — Activate a user and create a secure environment.
- `System.Security.RightsManagement.UnsignedPublishLicense` — Sign a publishing template with an activated user.
- `System.Security.RightsManagement.UseLicense` — Bind a valid use license to a secure environment.

### Awaiting Windows/macOS verification only (12 entries)

#### PresentationFramework.dll

- `System.Windows.Documents.FrameworkRichTextComposition` — Confirm colored clause marks and selection reconversion with a live Windows input method in RichTextBox. Native WPF 11 tests confirm frozen endpoint identity and gravity during insertion.
- `System.Windows.Documents.FrameworkTextComposition` — Confirm the same display attributes and reconversion with a live Windows input method in TextBox. Windows and Fedora tests cover both editors, including the replacement range after a surrogate-pair commit and the next collapsed composition.

- `System.Windows.Controls.InkCanvas` — Compare Windows Tablet PC recognition and native clipboard formats. Verify macOS interaction.
- `System.Windows.Controls.TextBox` — Compare editing commands, overtype, page scrolling and mixed-direction selection rendering.
- `System.Windows.Documents.Block` — Check box layout, line stacking, breaks, floater clearance and hyphenation.
- `System.Windows.DragDrop` — Check cross-process color records, binary and JSON data, and storage media other than global memory.
- `System.Windows.Interop.HwndHost` — Check per-pixel layered child updates, native macOS hosting and real Wayland interaction.
- `System.Windows.Media.Media3D.Viewport2DVisual3D` — Verify native touch and stylus input over a transformed visual surface.
- `System.Windows.Shell.JumpList` — Verify shell categories, rejected entries and items removed by the user.

#### PresentationCore.dll

- `System.Windows.Input.InputLanguageManager` — Verify live macOS keyboard selection and distributed notifications. On Windows x64, four native cases passed without skips on both .NET 10 and 11. A hidden window switched between the loaded en-GB and en-US input languages, repeated the request and switched back. The manager reported the correct old and new languages in order with no duplicate events. The original keyboard layout was restored. The macOS test compiles for .NET 11 and awaits a live run.
- `System.Windows.Input.Stylus` — Confirm host-specific gesture handling and document where no native equivalent exists.
- `System.Windows.Interop.HwndTarget` — Check device transforms and DPI transitions across native displays.

### Owner decision (0 entries)

None.

## Declared types with partial behavior

These eight types have public declarations. The remaining work concerns behavior, native output and integration. The six printing types require access to live queues, including administrative access for configuration changes.

### ReachFramework.dll

- `System.Windows.Xps.Serialization.XpsSerializationManager` (8 members) — Compare serialized pages, effects, clipping and HD Photo resources with WPF files and Windows XPS Viewer.

### System.Printing.dll

- `System.Printing.LocalPrintServer` (15 members) — Check default queue changes and remote printer connections.
- `System.Printing.PrintJobInfoCollection` (5 members) — Verify job enumeration on remote and active physical queues.
- `System.Printing.PrintQueue` (111 members) — Check driver capabilities, ticket merging, job submission and physical output.
- `System.Printing.PrintQueueStream` (21 members) — Verify spooling, commit and job completion on a physical queue.
- `System.Printing.PrintServer` (49 members) — Verify administrative settings and remote queue installation and removal.
- `System.Printing.PrintSystemJobInfo` (39 members) — Check status changes, pause, resume, restart and cancellation on live jobs.

### System.Windows.Controls.Ribbon.dll

- `System.Windows.Controls.Ribbon.Ribbon` (91 members) — Compare native pixels and verify Ribbon popup placement across monitors and DPI settings.

## Declaration and binary compatibility

- `System.Windows.Documents.FlowDocument` derives directly from `TextElement`. WPF uses `FrameworkContentElement` as the direct base.
- `System.Windows.Data.CompositeCollection` additionally implements `System.Windows.Markup.IAddChild`.
- `System.Windows.Controls.FlowDocumentPageViewer` needs native verification of live selection, including dragging past a page edge. See [document viewers](controls/document-viewers.md).
- RPF pins the [WPF assembly identity](../build/WpfAssemblyIdentity.props) to `10.0.0.0`. WPF 11 reference assemblies use `11.0.0.0`.

## Packaging and platform limits

- `System.Windows.Presentation` and `UIAutomationClientSideProviders` are outside the release package set and SDK references. The client-side provider description table is empty because portable hosts lack Win32 control proxies.
- `PresentationUI` needs release signing, macOS runtime and visual verification.
- Ribbon consumers need an explicit `RPF.Ribbon` package reference. The SDK does not include it.
