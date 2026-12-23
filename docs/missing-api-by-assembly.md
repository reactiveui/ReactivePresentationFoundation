# Missing WPF API by assembly

**WPF 11.0.0** · **13 types with open code work** · **31 open items**

All 19 in-scope assemblies expose the expected public type and member names. The core work list covers 66 types with remaining implementation or verification work. Eight additional types in XPS, printing and Ribbon have partial implementations.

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

Each core type appears in one category. The open item count measures separate code gaps within a type. Host-dependent work requires a native session, device or service. Verification entries specify the behavior that still needs comparison or confirmation.

| Assembly | Open code work | Needs a Windows or macOS host | Awaiting Windows/macOS verification only | Owner decision | Entries |
|---|---:|---:|---:|---:|---:|
| PresentationFramework | 7 | 7 | 18 | 0 | 32 |
| PresentationCore | 6 | 1 | 19 | 0 | 26 |
| WindowsBase | 0 | 7 | 0 | 0 | 7 |
| UIAutomationTypes | 0 | 0 | 0 | 0 | 0 |
| UIAutomationProvider | 0 | 0 | 1 | 0 | 1 |
| **Total** | **13** | **15** | **38** | **0** | **66** |

The 13 types below account for **31 open code items**. Parentheses give the item count for each type.

### Open code work (13 entries)

#### PresentationFramework.dll

- `Microsoft.Win32.OpenFolderDialog` (15) — Complete GTK option updates, shortcut cancellation, worker exhaustion handling and safe enumeration during changes. Check typed paths, keyboard navigation, `ValidateNames`, recent history, the navigation tree, custom places, shutdown, modal ownership, Wayland parenting without `xdg-foreign`, Cocoa options and live Native AOT interaction.
- `System.Windows.Automation.Peers.DataGridAutomationPeer` (1) — For a disconnected grid, `FindItemByProperty(null, 0, null)` returns a cell where WPF returns null. Check virtualized rows and cells in the same search path.
- `System.Windows.Documents.FlowDocument` (2) — Bound the work in each background pagination slice. Resume layout across edits involving figures or split floaters, including changes to embedded children and page content.
- `System.Windows.Documents.FrameworkRichTextComposition` (1) — Complete IME colors, underlines and reconversion commands. Check endpoint gravity and frozen pointer identity during insertion into a collapsed composition.
- `System.Windows.Documents.FrameworkTextComposition` (1) — Complete IME colors, underlines and reconversion commands. Verify the replacement range across a surrogate-pair commit and the next collapsed composition.
- `System.Windows.SystemParameters` (2) — Resolve the KDE desktop icon size approximation and fixed portable fallbacks for frame, scrollbar and caption dimensions.
- `System.Windows.Window` (1) — Handle initial bounds across window states, DPI changes and size constraints. Check Wayland compositor sizing, macOS geometry, Windows DWM backdrops and the system menu.

#### PresentationCore.dll

- `System.Windows.Input.InputMethod` (1) — Read back IME state and configuration on live hosts. Wayland and IBus approximate the open state and lack reliable conversion and sentence modes.
- `System.Windows.Media.Fonts` (1) — Match installed family and face ordering across locales, including synthetic styles and modifiers.
- `System.Windows.Media.GlyphRun` (2) — Match WPF curve normalization and the outlines for sideways oblique and simulated bold glyphs.
- `System.Windows.Media.GlyphRunDrawing` (1) — Match hinted WPF glyph rasterization, including empty render output.
- `System.Windows.Media.Imaging.BitmapImage` (1) — Correct [JPEG XR CMYK display conversion](cmyk-display-investigation.md).
- `System.Windows.Media.TextFormatting.TextFormatter` (2) — Match minimum paragraph width and emergency letter expansion during total-fit justification.

### Needs a Windows or macOS host (15 entries)

The seven WindowsBase entries require an activated Active Directory Rights Management Services (AD RMS) environment and valid licenses for end-to-end verification.

#### PresentationFramework.dll

- `System.Windows.Application` — Exercise native shutdown notifications and live Linux session signals.
- `System.Windows.Controls.InkPresenter` — Verify palette notifications during a Windows high-contrast theme change.
- `System.Windows.Controls.Primitives.Popup` — Verify dismissal through native Windows mouse capture.
- `System.Windows.Controls.PrintDialog` — Confirm that settings accepted in the macOS print panel reach the print job.
- `System.Windows.Controls.RichTextBox` — Check cross-process OLE clipboard and drag data, caret direction at embedded objects, rich text edits and pagination on desktop hosts. Keep distinct caret positions at shared UTF-16 offsets.
- `System.Windows.MessageBox` — Check right-to-left button and icon mirroring in native dialogs.
- `System.Windows.Shell.WindowChrome` — Check the Windows system menu and custom window regions.

#### PresentationCore.dll

- `System.Windows.Interop.HwndSource` — Verify child-view clipping on macOS and child focus, IME routing and GPU buffers with a real Wayland compositor and IBus daemon.

#### WindowsBase.dll

- `System.IO.Packaging.EncryptedPackageEnvelope` — Open WPF-protected packages and round-trip signed publish and use licenses.
- `System.IO.Packaging.RightsManagementInformation` — Read and write license information in WPF-created protected packages.
- `System.Security.RightsManagement.CryptoProvider` — Exercise encryption and decryption with a bound use license.
- `System.Security.RightsManagement.PublishLicense` — Acquire a use license from a valid signed publish license.
- `System.Security.RightsManagement.SecureEnvironment` — Activate a user and create a secure environment.
- `System.Security.RightsManagement.UnsignedPublishLicense` — Sign a publishing template with an activated user.
- `System.Security.RightsManagement.UseLicense` — Bind a valid use license to a secure environment.

### Awaiting Windows/macOS verification only (38 entries)

#### PresentationFramework.dll

- `System.Windows.Controls.InkCanvas` — Compare Windows Tablet PC recognition and native clipboard formats. Verify macOS interaction.
- `System.Windows.Controls.SpellCheck` — Verify COM retry behavior with Windows spell checking and compare native Windows and macOS suggestions.
- `System.Windows.Controls.TextBox` — Compare editing commands, overtype, page scrolling and mixed-direction selection rendering.
- `System.Windows.Documents.Block` — Check box layout, line stacking, breaks, floater clearance and hyphenation.
- `System.Windows.Documents.DocumentReference` — Verify HTTPS loading and HTML or XBAP conversion behavior.
- `System.Windows.Documents.Figure` — Resolve [clipped figure placement](figure-height-observations.md). WPF maps the clipped end to page −1 and RPF to page 0. Compare fragmentation with controlled font metrics.
- `System.Windows.Documents.FixedDocument` — Compare fixed-document text order, selection, search and navigation with WPF.
- `System.Windows.Documents.FixedPage` — Check native fixed-page reading order, text ranges, hit testing and selection.
- `System.Windows.Documents.Floater` — Compare narrow centered strips with native word fitting. The fallback wraps on both sides when both fit, otherwise below the floater.
- `System.Windows.Documents.PageContent` — Check HTTPS page retrieval and intranet security-zone handling.
- `System.Windows.Documents.Paragraph` — Check indentation, collapsing margins, keep rules, widows and orphans.
- `System.Windows.DragDrop` — Check cross-process color records, binary and JSON data, and storage media other than global memory.
- `System.Windows.Interop.ActiveXHost` — Exercise control lifetime, failure paths and unsupported platforms with real hosts.
- `System.Windows.Interop.HwndHost` — Check per-pixel layered child updates, native macOS hosting and real Wayland interaction.
- `System.Windows.Markup.Localizer.BamlLocalizer` — Check converter selection, deferred resources and markup extensions. A missing owner assembly stops WPF during construction while RPF still allows plain-text translation.
- `System.Windows.Media.Media3D.Viewport2DVisual3D` — Verify native touch and stylus input over a transformed visual surface.
- `System.Windows.Shell.JumpList` — Verify shell categories, rejected entries and items removed by the user.
- `System.Windows.Shell.TaskbarItemInfo` — Verify native progress, overlays, thumbnail clipping and toolbar buttons.

#### PresentationCore.dll

- `System.Windows.Input.InputLanguageManager` — Exercise keyboard layout changes and input-language notifications on live hosts.
- `System.Windows.Input.Stylus` — Confirm host-specific gesture handling and document where no native equivalent exists.
- `System.Windows.Interop.CursorInteropHelper` — Verify cursor handles and lifetime with Windows HCURSOR and macOS NSCursor.
- `System.Windows.Interop.D3DImage` — Verify Direct3D surface lifetime, dirty regions and front-buffer availability.
- `System.Windows.Interop.HwndTarget` — Check device transforms and DPI transitions across native displays.
- `System.Windows.Media.Effects.ShaderEffect` — Compare shader register limits, sampler binding and rendered output for supported shader profiles.
- `System.Windows.Media.FontFamily` — Check installed and composite family resolution, including package locations.
- `System.Windows.Media.FormattedText` — Compare formatter-produced glyph runs, metrics and drawing with native WPF.
- `System.Windows.Media.GlyphTypeface` — Check variable-font metrics, composite and fractional instances, CFF2 blends, malformed data and unsupported outlines.
- `System.Windows.Media.Imaging.BitmapDecoder` — Verify delayed downloads, streams and custom URI schemes. Compare TIFF predictor, compression and pixel format handling against WIC.
- `System.Windows.Media.Imaging.BitmapFrame` — Verify frame creation, metadata, thumbnails and decoder state across codecs.
- `System.Windows.Media.Imaging.BitmapMetadata` — Compare WIC query names, rational packing and GIF metadata fields.
- `System.Windows.Media.Imaging.CachedBitmap` — Compare WIC conversions, color contexts, tile boundaries and deferred cross-thread reads.
- `System.Windows.Media.Imaging.ColorConvertedBitmap` — Compare Windows system color management and macOS profile conversion.
- `System.Windows.Media.Imaging.FormatConvertedBitmap` — Compare pixel conversions against a Windows WPF image corpus and check macOS output.
- `System.Windows.Media.Imaging.LateBoundBitmapDecoder` — Compare delayed initialization, download completion and decoder failure behavior.
- `System.Windows.Media.Imaging.WmpBitmapEncoder` — Check JPEG XR quality mapping, metadata, color contexts, thumbnails and additional frames.
- `System.Windows.Media.TextFormatting.TextLine` — Compare line metrics, dependent lengths, collapse, hit testing and continuation behavior with native WPF.
- `System.Windows.Media.Typeface` — Verify physical and synthetic face selection, composite fonts and package locations.

#### UIAutomationProvider.dll

- `System.Windows.Automation.Provider.AutomationInteropProvider` — Exercise native text, text version 2 and item-container providers on Windows x86, x64 and ARM64, including VARIANT, SAFEARRAY and text range marshaling.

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
- `System.Windows.Controls.FlowDocumentPageViewer` needs native verification of live selection, including dragging past a page edge. See [page selection](flow-page-selection.md).
- RPF pins the [WPF assembly identity](../build/WpfAssemblyIdentity.props) to `10.0.0.0`. WPF 11 reference assemblies use `11.0.0.0`.

## Packaging and platform limits

- `System.Windows.Presentation` and `UIAutomationClientSideProviders` are outside the release package set and SDK references. The client-side provider description table is empty because portable hosts lack Win32 control proxies.
- `PresentationUI` needs release signing, macOS runtime and visual verification.
- Ribbon consumers need an explicit `RPF.Ribbon` package reference. The SDK does not include it.
