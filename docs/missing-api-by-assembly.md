# Missing WPF API by assembly

| Assembly | Missing types | Missing members |
|---|---:|---:|
| PresentationFramework | 0 | 0 |
| PresentationCore | 0 | 0 |
| WindowsBase | 0 | 0 |
| System.Xaml | 0 | 0 |
| UIAutomationTypes | 0 | 0 |
| UIAutomationProvider | 0 | 0 |
| UIAutomationClient | 0 missing, 0 declared only | 0 missing, 0 declared only |
| ReachFramework | 0 missing, 2 declared only | 0 missing, 15 declared only |
| System.Printing | 0 missing, 7 declared only | 0 missing, 248 declared only |
| System.Windows.Controls.Ribbon | 0 missing, 1 declared only | 0 missing, 91 declared only |
| PresentationFramework.Aero | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Aero2 | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.AeroLite | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Classic | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Luna | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Royale | 0 missing, 0 declared only | 0 missing, 0 declared only |
| UIAutomationClientSideProviders | 0 | 0 |
| PresentationUI | 0 | 0 |
| WindowsFormsIntegration | out of scope | - |
| System.Windows.Presentation | 0 | 0 |

Missing types and members in the rows above come from the member-level comparison (`tools/MissingApiInventory --members`) run on 6 December 2026 against a net11.0 Release build of the RPF assemblies and the WPF 11.0.0 reference assemblies. Earlier versions of this table counted every entry that still had open work, and the per-entry "N members" counts that remain in the lists below (checked for DocumentReference, FixedDocumentSequence, PageContent, FrameworkTextComposition, FrameworkRichTextComposition, Fonts and GlyphTypeface, which are now 0) may be the size of a type's public surface rather than missing members and are not progress figures; the work that remains is behaviour and platform verification and is counted in the next section. The WindowsBase and System.Xaml rows were 8 and 1 differences, all `System.Security.Permissions` type forwards (`MediaPermission` and related types, `WebBrowserPermission`, `XamlLoadPermission`); both assemblies now declare them and the check prints `differences=0` for each (see [the forwarders page](security-permissions-forwarders.md)). The ReachFramework, System.Printing and Ribbon rows were not re-measured on 6 December.

Uniform `Border` drawing now uses WPF's inset stroke and inner background; non-solid brushes use the geometry path. Focused drawing, layout-rounding and Skia pixel tests passed on Windows and Fedora 45. One sampled text-box edge in the Windows showcase matched the WPF 11 capture. A selected radio-button edge remains visibly different at 96 DPI: a native WPF sample was `#C2C2C2` and RPF was `#DCDCDC`. The geometry matched, and explicitly enabling snapping in RPF did not change that pixel. Gradient pixel parity, other DPI and control states, Fedora visual comparison and macOS remain unverified. Redraw recording still allocates; see the [benchmark evidence](../benchmarks/RPF.Border.Benchmarks/README.md).

`FrameworkElement` now gives `SnapsToDevicePixels` the WPF inheritable, arrange-affecting metadata. A native WPF 11 probe and focused RPF tests cover inheritance, a local override, clearing it and reparenting. Inherited-value propagation still allocates and scales with subtree size; its measured costs are recorded in the same benchmark evidence. This does not establish full visual parity.

The bitmap component assembly test now checks the initially unloaded case in a fresh TUnit process, so other tests cannot preload its fixture. The full Fedora 45 Skia suite passed with 16 skips; the Windows suite retained the existing text-decoration failure and 36 skips. This fixes test isolation and does not change the component resolver or establish additional API parity.

## Recent verification progress — 13 December 2026

- Servo v0.9.0 engine (`RPF.Browser.Servo.Engine.Tests`, `net11.0`, with the engine built from the pinned source plus the RPF patch set): Windows 11 x64 232 passed, 4 skipped (the live-page cases), 0 failed; the 5 live-page cases passed in a separate run. Fedora 45 (WSL2) 236 passed with live pages and the library alias test enabled, 0 skipped, 0 failed. One scaled-input case timed out once on a cold first run and passed on rerun. macOS not run. The WebView adapter tests (`RPF.Browser.Servo.Tests`) passed on net10.0 and net11.0 on Windows and on Fedora. No inventory entry changed, so no totals or work-status lists change.
- Full sweep of every test project at `679f77966` plus later commits, Release, `net10.0` and `net11.0`, on Windows 11 and Fedora 45 (WSL2); macOS not run. Windows: all passing except the cases below. Fedora: all passing; the display dependent projects (Presentation, Platform, Wayland, Wpf.Skia, Rendering, Gpu) were rerun under the private KDE/Wayland and X11 session with the opt-in flags set, and Presentation passed 40942 with 202 skipped. Fixed: `InheritedDetachmentCallbackCanReplaceAgain` counted every `FontSize` notification and failed once a theme style was loaded (it now counts the reentrant replacement); `StoredPackageIsEncrypted` looked for two bytes of ciphertext and failed by chance on Fedora (it now looks for the four byte ZIP signature). The Windows `Reactive` project hung for two hours once during the sweep and passed 62 of 62 in four reruns; the hang was not reproduced. `Dashboard.Content`, `ReactiveFrame` and the Servo engine tests need their prerequisites (compiler build, `pack`, engine path) and pass on both platforms with them.
- Not completed, still outstanding: the operator driven Windows dialog tests (`RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS`, `RPF_WINDOWS_COMMON_DIALOG_OWNER_TESTS`, `RPF_WINDOWS_FILE_DIALOG_TESTS`; 80 skipped cases that need a person to cancel or accept real pickers) were not run. Five Fedora Linux dialog owner cases fail in headless compositors: `OwnerEnabledChangeDuringChooserPersists`, `OwnerlessChooserUsesFocusWhenBothWindowsAreActive` and `ClosingOwnerDismissesChooser` (KWin and Weston do not report window activation), `ChooserUsesForeignX11OwnerAcrossVeto` and `ClosingForeignOwnerDismissesFolderChooser` (the X11 chooser never maps in the private Xvfb); they need the scripted compositor or a real desktop. The other six of the eleven per test runs pass, including the real Wayland capture test. The entries that need a Windows or macOS host (ActiveX, JumpList, TaskbarItemInfo, WindowChrome, D3DImage, HwndTarget, the msdrm rights management paths and the others listed under that heading) have no Windows test that exercises the real API and are unchanged.
- Rust audit: with the delay patches removed, upstream v0.9.0 `DelayNode` failed 3 of 20 Web Audio engine tests on Windows, so all authored Rust modules stay; details in [the browser backend notes](browser-backend.md).

## Recent verification progress — 12 December 2026

- Full test sweep, Release, `net10.0` and `net11.0`, one project at a time on Windows 11 and on Fedora 45 (WSL2); macOS not run. No entry is complete, so no totals or work-status lists change. Passing on both platforms: Aot.Generators, Baml, Cleanup, Core, Dashboard, Dashboard.Content, Presentation (40866 on Windows with 358 skipped, 40840 on Fedora with 240 skipped), Printing, Ribbon, Themes, UIAutomationClient, Viewport, Wpf.Compatibility, WindowsBase (6148 and 6140), Media and Platform. Also passing: Wayland and Platform.Linux on Fedora under Weston (568 of 568, 216 passed with 50 skipped), Wpf.Skia on Fedora (2678 passed), Reactive on Fedora (26 of 26), Sdk on Fedora (2984 passed).
- Fixed in this sweep: `RightsManagementEncryptedStream` rewrote the envelope for identical clear text; a host `IMessageBoxService` now wins on every platform (the find tool bar blocked the Fedora Presentation run on a native dialog); `PrintDialogBackends.NativeDialogEnabled` lets the print tests avoid the native `PrintDlgEx` crash on Windows; host-culture, path-separator and reflection-switch test dependencies; Windows exclusions for fake printers, native cursor and D3D handles and UNC media sources.
- Follow-up the same day: `RPF.Build.Tasks.Tests` failed only because lingering MSBuild nodes locked `RPF.System.Xaml.Build.dll` and the tests loaded a stale copy (run `dotnet build-server shutdown` and rebuild; 40 of 40 pass). Reactive passes on all four targets on Windows (62 total, 4 skipped). `ReactiveFrame` passes on Windows and Fedora after `dotnet run tools/Build.cs -- pack`. The Sdk symlink security tests skip on Windows without the symlink privilege (8 skipped) and run on Fedora (12 of 12).- Open, not fixed: Windows `TextDecorationsAreDrawn` is excluded because the fixed "DejaVu Sans" family is absent (the test passes on Windows when the family is Arial, so it is not a product difference); Browser.Servo.Engine (450 of 472 fail on both platforms, `RPF_SERVO_ENGINE_PATH` library not supplied); macOS not run. KWin in the Fedora session can die with "no render device"; use `RPF_TEST_COMPOSITOR=weston`.
- Work status: `Floater` and `CommandConverter` left the open code work list. `CommandConverter` (2) moved to awaiting verification only (the strict Native AOT publish of `validation/CommandConverterAot` on Linux x64 for net10.0 and net11.0 and its 8 cases in the executable pass; the earlier linker errors no longer occur, and a namespace manifest now lists types nested in nested types). `Floater` (1) moved to owner decision (the side of text around a centered floater; the formatting of floater pieces per column is written and verified on Linux only, see `FlowFloaterPieceTests` and `FlowIncrementalPaginationTests`). Both stay in the missing-API table, because tests alone do not reduce API totals. Open code work fell from 34 to 32 entries (PresentationFramework 21 to 19) and from 74 to 72 items, awaiting verification only rose from 52 to 53 and owner decision from 0 to 1. Linux only; nothing was run on Windows or macOS and nothing was compared with the output of WPF.
- Work status, `BlockUIContainer`, `Table` and `BamlLocalizer` (Linux only; nothing was run on Windows or macOS and nothing was compared with the output of WPF): `BlockUIContainer` (2) moved from open code work to owner decision (the editor text offsets keep one position for the object while `TextPointer` counts three symbols; the caret, insertion position and keyboard selection code is done) and `Table` (1) moved from open code work to awaiting verification only (a text range across cells is a table cell range as `TextRangeEditTables.BuildTableRange` builds it). `BamlLocalizer` stays in open code work with one item (the markup extension compiler); its changed custom values are compiled to `PropertyCustom` records (awaiting verification, no byte comparison with WPF output). Open code work fell from 32 to 30 entries (PresentationFramework 19 to 17) and from 72 to 69 items, awaiting verification only rose from 53 to 54 and owner decision from 1 to 2. No entry is complete, so the entry total stays 111 and no member count changes.
- Work status, `BamlLocalizer`, `List` and `RichTextBox` (Linux only; nothing was run on Windows or macOS and nothing was compared with the output of WPF): `BamlLocalizer` (1 to 0) moved from open code work to awaiting verification only (a changed markup extension, a changed custom value, the `PropertyWithConverter` records with the converter of WPF's `BamlMapTable`, `TypeInfoWithSerializer` records, the static resources of deferred content, the negative `SystemResourceKeyID` and the failure for an owner type that cannot be loaded are coded; hand computed record lists from the WPF 11 sources, no BAML compiled by the Microsoft SDK holds these records and nothing was read with `Baml2006Reader`). `RichTextBox` stays in open code work with 4 items (3 to 4): the drag of the border between two columns of a table and the paste into documents with lists, tables and sections, floaters and figures and across parents are coded and tested on Linux only (awaiting verification); open are the caret without its own `LogicalDirection`, Delete and Backspace across a `BlockUIContainer` boundary, `TextRange.Text = ""` not removing a `LineBreak`, and the OLE data object of Windows. `List` (3) stays in open code work: the list editing commands (Enter, Backspace, Delete across items, toggling, indentation, flow direction, paste merge) and the layout anchoring of markers are coded, and the three remaining items are the marker baseline, the Wingdings glyph width and the list model positions of empty items, which need the native text engine and its font metrics. Open code work fell from 30 to 29 entries (PresentationFramework 17 to 16) and stayed at 69 items (`BamlLocalizer` 1 fewer, `RichTextBox` 3 to 4), awaiting verification only rose from 54 to 55, needs a Windows or macOS host stays 25; owner decision stays 2. No entry is complete, so the entry total stays 111 and no member count changes.
- Verification, RichTextBox caret, list editing, table column resize and paste structure (Linux only, `net11.0` Release; `net10.0` builds; not run on Windows or macOS, not compared with the output of WPF): `RichTextBoxParagraphBoundaryCaretTests` 32 of 32 (24 of the first 30 failed on the unchanged source; the caret rests at the end of a paragraph, list item and cell as its own stop, and Delete and Backspace join across paragraphs, items and cells); `RichTextBoxListEditingParityTests` (16), two `FlowListLayoutTests` cases and two `RichTextBoxFragmentMergeTests` cases for list editing and markers (two older tests that encoded behaviour different from WPF were changed); `RichTextBoxTableColumnResizeTests` (13, 10 failed before the change) and `RichTextBoxPasteStructureTests` (7, all failed before the change). The whole `RPF.Presentation.Tests` run for `net11.0` had about 20,500 tests with 142 skipped and 1 failure that is not in these changes (`StreamsAndSaveProbesDoNotTruncateUntilOpenFile`). Benchmarks (`--inProcess`, `net10.0` and `net11.0`, 4 cores shared with other builds): `RichTextBoxParagraphBoundaryBenchmarks` shows caret movement unchanged within the error and one join of 16 paragraphs at 89 to 99 ms for 100 paragraphs and 486 to 552 ms for 400 (a no-op before); `RichTextBoxPasteStructureBenchmarks` shows only the paste across two parents as a real change (93.8 +/- 2.9 to 48.2 +/- 1.4 ms at 100 blocks, 5145 +/- 195 to 1480 +/- 59 ms at 1000 blocks on `net10.0`), the other two cases overlap and are inconclusive; `RichTextBoxTableResizeBenchmarks` has no comparable baseline for the drag (1.26 +/- 0.05 s at 100 rows on `net10.0`) and the pointer hover at 500 rows on `net11.0` was slower after (8.63 +/- 0.39 to 9.77 +/- 0.57 s) on a loaded machine, so it needs a quiet rerun and is not accepted as a regression or as noise. Every pointer move over table cells builds the block layout twice (the existing cost). No EventPipe CPU or allocation trace and no dotTrace or dotMemory run was made, so no allocation claim is made. Details of the other `List` and `BamlLocalizer` evidence are in their entries below.
- Verification, BlockUIContainer text positions (Linux only): `TextSymbolSnapshot.IsInsertionPosition` accepts the positions inside a block container and `RichTextBox.UpdateSelection` ends a one position selection of the object behind the object; FlowBlockContainerTextTests 17 of 17 on net11.0 Release (8 of them failed before the change); the whole RPF.Presentation.Tests run had 20455 tests, 1 failed (the known `StreamsAndSaveProbesDoNotTruncateUntilOpenFile`), 142 skipped; benchmark `BlockContainerNavigationBenchmarks` (net10.0 and net11.0, in process, 5 warmups and 15 iterations, 4 cores, other jobs on the machine): the walk over all insertion positions takes 15 to 17 percent longer (two more stops for each container), the symbol offset lookup is unchanged within the error, keyboard selection of the containers is 3 to 6 percent faster at 256 containers (the baseline selected nothing). Not run on Windows or macOS; not compared with WPF output.

## Recent verification progress — 11 December 2026

- Batches committed on 11 December, all run on Linux only (net11.0 Release with the analyzers on; net10.0 builds). Nothing was run on Windows or macOS and nothing was compared with the output of WPF. No entry is complete, so the entry total stays 111; no member count and no work-status list changes (open code work stays 34 entries and 74 items). Newest first: `3e41d744c` (document sequence text model, joined fixed runs), `101e35356` (shared font data, one flow clone for the figure passes, slimmer binding observers), `f36f9d547` (Native AOT: calendar styles bound by property, annotated compatibility host), `4776841d0` (`TextRange.Text` of a `BlockUIContainer`), `578fa017b` (incremental flow document repagination), `7981e3246` (performance audit of five workloads) and `abd5fc79c` (fixed document text object model over `ITextView`).
- Fixed documents: the text object model is ported on internal `ITextContainer`, `ITextPointer` and `ITextView` interfaces (`FixedTextContainer`, the `FixedElement` tree, `FlowPosition`, `FixedTextPointer`, `FixedTextView`, the fixed to flow mapping, `FixedPageStructure.FindSnapToLine`), with the inline Run, Hyperlink and InlineUIContainer scopes, runs of equal rich properties joined into one Run node, `StaticTextPointer`, the size of an image from its `FixedSomImage` rectangle and, for a `FixedDocumentSequence`, `DocumentSequenceTextContainer`, `DocumentSequenceTextPointer`, `DocumentSequenceTextView`, `ChildDocumentBlock` and `NullTextContainer` (`FixedTextOmTests`, `DocumentSequenceTextOmTests`). Selection, ranges, find, the UI Automation text pattern and the viewer hold `ITextPointer` positions and the text-schema insertion positions are ported. Open: the viewer and automation of a sequence still use the single `FixedTextContainer`, the word, line and paragraph ranges and highlights are computed over places, and `GetBackspaceCaretUnitPosition` throws `NotSupportedException` (WPF throws `NotImplementedException`, which the analyzers forbid). `FixedDocument`, `FixedDocumentSequence` and `FixedPage` keep their counts with updated text.
- Flow documents: after an edit the paginator continues from the first changed top level block and the first column that read a changed unit, and gives the same pages as a full pagination (`FlowIncrementalPaginationTests`); it falls back to a full pagination in the cases named under `FlowDocument`. A `Floater` that does not fit what is left of its column is formatted again in the next column: the planner records the cuts, the next layout makes one box for each piece with its own width, edges, place and exclusion area, and the cuts settle in at most three repeated layouts (`FlowFloaterPieceTests`, `FlowIncrementalPaginationTests`); floaters with tables, block containers, figures or other floaters inside, and floaters of documents with inline user interface elements, stay one piece (details under `Floater`). `TextRange.Text` writes a space for the object of a `BlockUIContainer` and a paragraph break after it, as `TextRangeBase.GetTextInternal` does. `FlowDocument`, `Floater` and `BlockUIContainer` keep their counts with updated text.
- Performance, audit of five workloads that had benchmarks but no measurements (`IndexedGlyphRunBenchmarks`, `MultiBindingAttachBenchmarks`, `FlowFigureColumnBenchmarks`, the new `FixedPageStructureBenchmarks` and `RPF.PackageSignature.Benchmarks`; Linux, `net10.0` and `net11.0`; Windows and macOS not run): the simple-text-line decision of a `PortableTextLine` is made once per line and the nominal glyph check looks each ASCII character up once per text (the repeated `GetIndexedGlyphRuns` call fell from 13.2 to 0.86 microseconds at 1000 characters, and the first call at 1000 characters is back to the cost before the feature); `FixedTextContainer.PageCount` and `Locate` no longer allocate (176 B to 0 B per query); `BindingExpressionBase` creates its two validation error lists on first use (about 66 B less per multi-binding child). Package signature verification still enumerates the signature parts again in each call, and the fixed page read was 6 to 19 percent slower than before the structure commit (unexplained); both are recorded in [performance measurements](performance-measurements.md).
- Performance, perf3: typefaces of one font file share their parsed font data (a bounded cache keyed by path, face index, write time and length), the figure passes of a flow pagination share one clone of the document, and the children of a MultiBinding hold one slot array for their path segments (Linux, `net10.0` and `net11.0`; Windows and macOS not run). Measurements, allocation traces and the work that stays open (fonts of XPS and pack packages, laying out again only from the first block a moved figure touches, the `BindingExpression` of each child) are in [performance measurements](performance-measurements.md). These are not API work and no totals change.
- Native AOT: see the pass of 11 December 2026 in the paragraph that ends "enum-registration diagnostics remain unresolved" (no analyzer finding in the 44 projects that build on Linux; the themed controls fixture passes 54 of 54 but its publish and the strict `tests/RPF.Aot.Smoke` publish still report the generated enum registrations). No Native AOT support is claimed and no totals change.
- Fixed documents, fixedmodel4 (pushed as `eaba22f04`; Linux only, Windows and macOS not verified): `FixedTextRange`, the selection, find, annotations, rich copy, the text pattern ranges and the viewer hold `ITextPointer` positions, and `TextSchema` and `TextPointerBase` give the insertion positions. Presentation suite 20233 total, 20096 passed, 135 skipped, 2 failed (known: `StreamsAndSaveProbesDoNotTruncateUntilOpenFile` and `UnprocessedQueueDoesNotRetainClientsAndPrunesOnlyOnOwner(True)`); UIAutomationClient 80 of 80. No entry is complete and no totals change.
- Native AOT findings pass, aot4 (pushed as `4bcf091f8`; Linux only, Windows and macOS not verified): see the change log paragraph "Native AOT findings pass of 2026-12-11". Aot.Generators 28 of 28; WindowsBase 3066 of 3067 (the known order-dependent `ConverterComesFromRegisteredTypeWhenReflectionIsOff` fails); Presentation 20109 passed with the 2 known failures; Sdk 1485 passed, 9 skipped. No Native AOT support is claimed and no totals change.

## Recent verification progress — 10 December 2026

- The native dashboard baseline copy now confines linked sources and output
  paths to its allowed directories and rejects source and destination symbolic
  links. Six focused TUnit cases passed with zero failures or skips on Windows
  .NET 10 and 11 and Fedora 45 .NET 10 and .NET 11 RC3; the existing native
  baseline copy case passed on Windows and Fedora .NET 10. Fedora executed a
  Windows-built test binary. macOS remains unverified. Release timing shows a
  resolved increase in this build helper, with allocation traces and profiler
  limits recorded in the [10 December security review](daybreak-security-review-2026-12-10.md).
  No public API totals change.
- Reconciliation with the batches merged to `main` that had not reached this file
  (flow documents, fixed document copies, drag and drop, UI Automation interop,
  `HwndHost`, imaging, rights management envelopes, binding, localization, spell
  check, the XAML schema switches and the Native AOT analysis). All of it was run
  on Linux only; nothing was run on Windows or macOS. No entry is complete, so the
  entry total stays 111. Open code work fell from 39 to 36 entries and from 121
  to 81 items. `DataGrid` and `BitmapMetadata` (the TIFF frame thumbnail) moved to
  awaiting verification only, and `EncryptedPackageEnvelope` moved to the entries
  that need a Windows host (msdrm.dll run, file-share semantics). Item counts fell
  for `DragDrop` (8 to 3), `AutomationInteropProvider` (5 to 1), `HwndHost` (4 to 2),
  `ColorConvertedBitmapExtension` (4 to 1), `BamlLocalizer` (7 to 1), `MultiBinding`
  (5 to 1), `SpellCheck` (6 to 3), `FixedDocument` (3 to 1), `FlowDocument` (3 to 2),
  `Table` (2 to 1), `BitmapDecoder` (7 to 6), `BitmapImage` (2 to 1), `InputMethod`
  (2 to 1) and `CommandConverter` (3 to 2); `List`, `BlockUIContainer`,
  `RichTextBox`, `Floater` and `Figure` keep their counts with updated text.
- Native AOT: `RPF.PresentationFramework` imports `build/NativeAotAnalysis.props`
  and the findings recorded for it in [the analysis](native-aot-analysis.md) are
  cleared on net11.0 on Linux; the registration generator now registers custom
  command owners (`CommandConverter`, awaiting verification). `RPF.WindowsBase`
  imports it too (see the later batches bullet below). The
  managed package signature code
  ([package signatures](package-digital-signatures.md)) has no inventory entry;
  a Windows run and a macOS compile are open. XAML schema lookup now follows
  `RPF.ReflectionFallbackEnabled` and the registered namespace manifests
  ([manifests](xaml-namespace-manifests.md)); the only Native AOT publish done for
  it is `validation/XamlSchemaTypesAot` (schema lookup, linux-x64). No Native AOT
  support is claimed for XAML loading.
- Later batches of 10 December (fixed document text model, text formatting,
  binding and GridView header, flow documents, package signatures, Wayland child
  windows), committed as `fbeb53efd` (fixed model step 1), `61ca2f120` (text
  formatting), `76694f6ce` (binding and flow documents), `0c94c1048` (package
  signature Native AOT analysis) and `e7589cd3e` (Wayland child windows). All of
  it was verified on Linux only, with the net11.0 analyzers on; nothing was run on
  Windows or macOS and no Native AOT application was published. No entry is
  complete, so the entry total stays 111. Open code work fell from 36 to 34
  entries and from 81 to 74 items; `MultiBinding` and `GridViewColumnHeader` moved
  to awaiting verification only (50 to 52 entries). Item counts fell for
  `BamlLocalizer` (3 to 1), `MultiBinding` (1 to 0), `GridViewColumnHeader`
  (1 to 0), `Fonts` (2 to 1), `HwndHost` (2 to 1) and `HwndSource` (4 to 3);
  `FixedDocument`, `FixedDocumentSequence`, `FixedPage`, `Figure`,
  `RichTextBox`, `IndexedGlyphRun`, `InputMethod` and `DragDrop` keep their
  counts with updated text, and `Floater`, `FlowDocument`, `CommandConverter` and
  `Window` are unchanged.
  - Fixed documents: the page text follows the WPF flow order (`FixedFlowMap`,
    `FlowNode`, `FixedPageStructure`, `FixedLineResult`, `FixedTextBuilder`,
    `FixedSomElement`); the `ITextContainer` side of the text model is open.
  - Text formatting: `Fonts` downloads `ftp` font locations;
    `IndexedGlyphRun` follows the nominal glyph check of `Typeface` with the GSUB
    and GPOS typography of the face (not compared with WPF output).
  - Binding: the children of a `MultiBinding` are `BindingExpression` instances;
    the floating header of a `GridViewColumnHeader` reorder has the type of the
    dragged header (`Activator`, or the additive
    `RPF.GridViewColumnHeaderTypeRegistry` without reflection); `BamlLocalizer`
    shares the binary decoders of the other `PropertyCustom` serializers with
    `Baml2006Reader`; `DragDrop` is recorded as not verifiable for `Color` and
    `BinaryFormatter` payloads.
  - Flow documents: a `Figure` on a multi-column page is a page level obstacle,
    and a `RichTextBox` paste merges a fragment structurally with floaters and
    figures.
  - Wayland child windows: a child `HwndSource` has show and hide, reattach,
    keyboard focus from the toplevel and popups; `HwndHost` tracks child focus and
    enabled state; `InputMethod` reads back the open state (scripted compositor
    only).
  - Package digital signatures (`PackageDigitalSignatureManager`,
    `PackageDigitalSignature`): signing, countersigning and verifying use a managed
    `ds:Signature` envelope (`SignatureEnvelope`) and no `SignedInfo`,
    `Signature.LoadXml` or `SignedXml`; `RPF.WindowsBase` imports
    `build/NativeAotAnalysis.props` and builds with zero IL2xxx, IL3xxx and IL4xxx
    findings (net11.0 and net10.0, Linux). The `PackageDigitalSignature.Signature`
    getter is annotated `RequiresUnreferencedCode` and `RequiresDynamicCode`
    because WPF types it as `System.Security.Cryptography.Xml.Signature`. On
    Linux the signature test classes (differential comparison of the envelope
    loader with `Signature.LoadXml`, byte-identical XML with `Signature.GetXml()`,
    WPF-written fixtures, `SignedXml` interop, forgery, countersign, and sign,
    verify and countersign with `RPF.ReflectionFallbackEnabled` off) pass on
    net11.0. Not verified: Windows, macOS and a real Native AOT publish. The
    inventory has no entry for these types, so no totals change.
- Performance: `ColorConvertedBitmap` parses each colour context's profile once
  (Linux, `net10.0` and `net11.0`; Windows and macOS not run). Measurements and
  the allocations and costs that stay open (the `ValuePublicationPhase` per
  transfer, unsized style binding lists, the resource dictionary snapshot, the
  `Freezable` graph change list) are in
  [performance measurements](performance-measurements.md). These are not API
  work and no totals change.

## Recent verification progress — 9 December 2026

- A 9 December source review found that designer scratch paths could be redirected
  by a project-controlled `AssemblyName`, and that the RPF XAML compiler accepted
  DTDs which a genuine WPF 11 build rejects. This batch fixes both boundaries
  and the earlier designer XML parser. Fifteen XAML tests, two designer XML
  tests, and one designer path test passed on Windows .NET 10 and 11 and
  Fedora 45 .NET 10 and .NET 11 RC3, with zero failures and skips. Fedora ran
  Windows-built binaries after its source build stalled in MinVer. The designer sentinel
  regression failed against the isolated parent and passed with the fix.
  Targeted coverage reached 99/99 `XamlDocument` lines. Release benchmarks
  and baseline/fix allocation traces were collected; compiler timing intervals
  overlapped, while designer .NET 11 timing drift remains unresolved. macOS
  execution was unavailable. No API totals change. See the
  [security review](daybreak-security-review-2026-12-09.md).

- A genuine Windows WPF 11.0.0 public `OpenFolderDialog` was cancelled after
  its custom-place enumerator started caller-dispatcher shutdown on the first
  `MoveNext`. The test passed with caller-thread callbacks in the order
  `enumerate|move|current|end|dispose` and a false result. The uncommitted RPF
  public-dialog test passed with the same order and result on Fedora 45 .NET 11
  X11 and nested Weston Wayland, and additionally checked that its shortcut was
  installed. An instrumented X11 rerun passed and covered 12/19 lines and
  62.5% of branches in `PrepareFolderPlaces`. The WPF fixture did not inspect
  the shortcut row; owned dialogs,
  other shutdown points, physical input, visual parity and native macOS remain
  unverified. Receipts are under `artifacts/public-place-wpf-comparison-20261210`.
  This comparison does not change API totals.

- Genuine Windows WPF 11 and the uncommitted RPF Windows Shell integration
  each passed four supervised .NET 11 edited-name cases: with `ValidateNames`
  false and true, an existing file showed an invalid-folder warning before
  `FolderOk`, while an existing directory was accepted with one callback and
  the expected path. On Fedora 45 .NET 10 and .NET 11, the uncommitted GTK
  regression passed its two cases on each of X11 and nested Weston Wayland per
  runtime; the .NET 10 test assembly was built on Windows. Instrumented runs
  covered 61/86 lines and 23/38 branches of the GTK acceptance probe and
  144/237 lines and 42/114 branches of `WindowsFolderDialog` for one accepted
  directory case. The Windows warning was inspected separately from the TUnit
  assertions; GTK's driver recognizes a message without checking its text.
  Input was injected or programmatic. Physical input, broader validation,
  visual parity and native macOS remain unverified. Receipts are under
  `artifacts/wpf-edited-existing-20261210`,
  `artifacts/rpf-windows-edited-existing-20261210` and
  `artifacts/folder-edited-existing-20261210`; API totals are unchanged.
  In an additional WPF run with `ValidateNames` false, Enter on a typed
  relative child folder navigated into it while leaving the chooser open; a
  subsequent Select Folder click accepted it. The previous GTK X11 behavior
  accepted the child immediately. An uncommitted candidate instead validates
  entry activation and requests navigation without raising `FolderOk`, then
  accepts on Select. The opt-in native regression passes on Fedora X11 and
  nested Weston Wayland under .NET 10 and .NET 11; the focused recent-response
  and folder-name suites also pass on both backends and runtimes. These keyboard
  inputs are synthetic, and the folder-name suite also uses programmatic entry
  activation. Seventy-five focused acceptance and tree-navigation
  TUnit cases pass on Fedora and Windows .NET 11, including rejected navigation
  and reentrant cancellation. One instrumented Fedora .NET 11 native case
  covers 6/14 lines and 3/8 branches of `NavigateToValidatedFolder`; it does
  not cover the failure branches. The candidate is not committed, so the open
  code count is unchanged. Other entry forms, physical input, visual parity
  and native macOS remain unverified. Receipts are under
  `artifacts/folder-enter-observation-20261210`,
  `artifacts/wpf-edited-existing-20261210` and
  `artifacts/folder-entry-candidate-20261210`.

- Fedora 45 X11 Release BenchmarkDotNet runs used the public dialog with a
  real injected Return, 5 warmups and 15 measurements for child names of 5,
  64 and 200 characters. The .NET 10 baseline was 413.9 ± 6.32, 415.5 ± 8.69
  and 413.7 ± 7.90 ms; the post-profile candidate repeat was 476.8 ± 4.43,
  475.5 ± 5.54 and 476.1 ± 4.68 ms. The .NET 11 baseline was 417.4 ± 7.67,
  414.2 ± 6.38 and 411.3 ± 13.21 ms; the candidate repeat was 478.6 ± 0.62,
  474.9 ± 5.52 and 472.9 ± 5.89 ms. Errors are 99.9% confidence-interval
  half-widths. The baseline incorrectly closed the chooser, whereas the
  candidate navigated and required a later Select driven by a timer; these are
  different operations, so the timings do not establish a speed change.
  Separate EventPipe sampling and GC-verbose captures ran 30 dialogs per
  variant. Managed sampled allocation totals were 3.84 MB baseline and
  4.15 MB candidate on .NET 10, and 3.74 MB and 4.05 MB on .NET 11; these
  include startup, dispatcher and test-driver allocations and are not exact
  object sizes or per-operation rates. Candidate samples include strings in
  `GtkFileSystemPath.Decode` and dispatcher timers in `GtkDialogLoop.WaitUntil`.
  Sampled thread stacks are dominated by waits; in the .NET 11 candidate,
  `Dispatcher.WaitForFrameWork` accounted for 1.03% self and 1.71% inclusive
  sampled time. Native GTK allocations are outside managed EventPipe coverage.
  Raw traces and benchmark output are under
  `C:\Temp\rpf-folder-entry-traces-20261210` and
  `C:\Temp\rpf-folder-entry-{baseline,candidate-repeat}-<runtime>-20261210`.
  An additional post-profile baseline repeat used the current benchmark and
  an earlier pre-change framework assembly: .NET 10 measured 414.5 ± 7.11,
  414.8 ± 4.86 and 413.0 ± 5.43 ms; .NET 11 measured 415.4 ± 5.20, 415.0 ±
  4.34 and 413.2 ± 6.70 ms. Portable-PDB checksums matched the current 2,230
  unchanged framework source files and reconstructed originals for the three
  changed files. The reused .NET 10 framework was built on Windows, and these
  repeats mix it with the current benchmark's other assemblies; exact binary
  equivalence to the original baseline has not been established. The different
  dialog interactions also preclude a like-for-like speed conclusion.

- On 10 December, the delayed GTK folder-startup signal scenario passed once
  on Fedora 45 X11 and once on nested Weston Wayland using a fresh .NET 11
  build of the uncommitted checkout, with no skipped tests. The scenario covers
  natural and replayed startup notifications, edits, later navigation and
  acceptance before notification. Input was programmatic; physical input,
  visual parity and native macOS remain unverified. The separate FUSE-held
  startup case also passed once on nested Wayland without skips. The managed
  startup-probe suite passed 40 tests on Fedora and 39 on Windows with one
  Unix-only skip, using the Windows-built .NET 11 test assembly on both.
  Receipts are under `artifacts/startup-signal-20261210`; API totals are
  unchanged.

- On 10 December, an uncommitted GTK custom-place candidate reuses one lazy
  cancellation callback per worker read. Fedora passed 123 production-probe
  tests on each of .NET 10 and .NET 11, and 35 worker tests on each runtime,
  including a cross-probe disposal check. Fedora ran a Windows-built test
  binary for the .NET 10 worker tests. Windows passed 105 production-probe
  tests with 18 Unix-only skips on each runtime, and 30 worker-class tests
  with five Unix-only skips on each runtime. The Windows .NET 11 coverage
  collector excluded the test assembly's linked probe, so that run provides no
  probe coverage figure. Fedora's real GTK chooser
  passed the existing-parent invalid-child case on X11 and headless Wayland.
  The callback helper has 100% line and branch coverage in the Fedora .NET 11
  production-probe run; its surrounding filesystem helpers remain partially
  covered. macOS remains unverified. The
  [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/GtkPreflightDelegateEvidence-2026-12-10.md)
  records worker allocation checks, traces and timing with measurement limits.
  Four focused real-filesystem cases passed in the linked Linux Native AOT
  fixture. Receipts are under `artifacts/gtk-delegate-20261210`; totals are
  unchanged.

- On 9 December, three additional WPF 11 fake-COM cases confirmed a long
  suffix is skipped when its first parent is missing, with and without a
  trailing separator, while an invalid first component is rejected. The
  corresponding Fedora GTK and shared .NET 11 regressions passed. A newer
  uncommitted allocation candidate joins Unix parent prefixes directly to
  the captured directory. Fedora passed 172 shared and 123 GTK production-probe
  tests on each of .NET 10 and .NET 11; Windows passed 137 shared tests with
  35 Unix-only skips on each runtime. Two GTK disposal-during-lookup cases
  passed on Fedora .NET 11, and four focused real-filesystem cases passed in
  a Fedora .NET 10 Native AOT fixture. A real GTK chooser also rejected the
  invalid child beneath an existing literal parent on X11 and headless Wayland.
  The shared parent-existence helper has 100% line and 91.67% branch coverage;
  the GTK long-remainder scanner has 100% line and branch coverage, while its
  parent-existence helper has 61.54% line and 50% branch coverage in the
  production-probe run. macOS and the remaining branches remain unverified. The
  [filesystem performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/RootedFilesystemEvidence-2026-12-09.md)
  records separate traces and profiler-free timing comparisons. Receipts are
  under `artifacts/parent-allocation-20261209` and
  `artifacts/parent-order-20261209/wpf-long-suffix`; totals are unchanged.

- On 9 December, four further WPF 11 fake-COM observations confirmed that
  invalid colon or forward-slash syntax in a later component is reached only
  after both earlier Windows parents exist. An uncommitted Unix candidate
  checks corresponding literal prefixes in order and stops on cancellation.
  After extending that candidate to the WPF-observed 256-unit later-component
  boundary, 165 shared resolver tests passed on Fedora 45 on each of .NET 10
  and .NET 11; Windows passed 137 with 28 Unix-specific skips on each runtime.
  Fedora's GTK production-probe suite passed 117 tests on each runtime for
  that candidate. A subsequent long-path fast path passed the same suites on
  both Fedora runtimes and passed 137 shared tests with 28 skips on each Windows
  runtime. The Fedora GTK coverage report shows 100% line and branch coverage
  for the rooted-drive method, 80% line and 78.57% branch coverage for the
  long-remainder method, and 88.89% line and 83.33% branch coverage for GTK
  parent lookup. A separate real-chooser single-dot control passed on X11 and
  headless Wayland after the fast path;
  it does not independently exercise the new parent-order cases. The
  [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/RootedParentEvidence-2026-12-09.md)
  records the comparisons and unresolved prefix allocations.
  These literal Unix prefix checks do not map Windows drives to Unix mounts.
  Receipts are under `artifacts/parent-order-20261209`; totals are unchanged.

- A 9 December WPF 11 fake-COM comparison passed seven rooted-component length
  observations: a missing first component of 255 characters is skipped, while
  256 and 512 throw `ArgumentException` (0x80070057). A 256-character child
  throws beneath the existing Windows directory but is skipped when an earlier
  parent is missing. The previous Fedora GTK candidate skipped both 255 and
  256 rather than throwing for 256. After
  an uncommitted first-component check, four ASCII and four Unicode GTK cases
  pass, as do 155 shared cases on Fedora and 137 with 18 Unix-only skips on
  Windows, each on .NET 10 and .NET 11. Fedora's real GTK chooser check passed
  on X11 and headless Wayland. WPF also passed four Unicode and two NUL-boundary
  observations, and the corresponding Fedora GTK tests pass. The full GTK probe
  run passed 106 of 108 with the two known parent-order failures; its coverage
  report covered all ten lines and all reported branches of the optimized
  drive helper. The [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/RootedComponentEvidence-2026-12-09.md)
  records the measured fast-path tradeoffs. The real chooser passed again on
  both backends after an initial integrity-guard failure caused by concurrent
  coverage instrumentation. A WPF long-total-path control also passed.
  Parent-dependent later components remain open. Receipts are under
  `artifacts/rooted-scan-20261209` and `artifacts/component-limit-20261209`;
  inventory totals are unchanged.

- Four earlier WPF 11 fake-COM cases established that a later colon or slash
  is rejected beneath an existing Windows parent but skipped when an earlier
  parent is missing. The preceding uncommitted classifier scanned ahead of
  lookup and failed both Fedora GTK .NET 11 missing-parent regressions. The
  subsequent candidate and its limits are recorded above. Evidence is under
  `artifacts/rooted-scan-20261209`; inventory totals are unchanged.

- Additional WPF 11 fake-COM checks on 9 December passed 33 separator-boundary
  cases and six rooted-drive cases. The tested `C:/` spellings, a forward slash
  later in a `C:\` spelling, and a second colon throw before a later custom
  place; a missing backslash-only rooted path is skipped. All six newly added
  rejected cases failed on the earlier uncommitted Fedora shared resolver and
  independently built GTK probe (.NET 11), which reached the resolver or later
  place instead. After the uncommitted classifier change, the focused shared
  suite passed all 147 cases on Fedora and 137 with 10 Unix-only skips on Windows,
  each on .NET 10 and .NET 11 using Windows-built test hosts. Fedora's separately
  built GTK probe passed all 94 cases on .NET 11. Windows coverage of the new
  drive helper was 2/3 lines and 50% branches; the Fedora native GTK test host
  covered all helper lines and branches. The real folder chooser passed on X11
  and headless Wayland. The [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/RootedDriveEvidence-2026-12-09.md)
  records the exception samples and an unresolved accepted-path cost: the
  .NET 11 shared control repeat did not overlap, while the other repeated
  control intervals did. Absolute Unix colon names remain a
  separate compatibility control. Results are under
  `artifacts/drive-root-colon-20261209`; inventory totals are unchanged.

- On 9 December, an expanded 25-case WPF 11 fake-COM run confirmed five
  relative forward-slash-before-colon inputs throw `ArgumentException`
  (0x80070057) before the next place; the tested missing backslash variants
  instead reached the next place. The current uncommitted RPF candidate failed
  all five new shared-resolver regressions on Windows and Fedora 45 (.NET 11,
  Windows-built test hosts), and Fedora's independently built GTK production
  probe failed all five. After an uncommitted classifier change, the shared
  resolver passed 137 cases with one Unix-only skip on Windows and all 138 on
  Fedora 45, each on .NET 10 and .NET 11 using Windows-built test hosts.
  Fedora's independently rebuilt GTK probe passed all 88 cases on .NET 11,
  and the real folder chooser rejected the slash-colon case on X11 and headless
  Wayland. The [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/SeparatorColonEvidence-2026-12-09.md)
  records sampled exception allocations and an unstable GTK timing control;
  the repeated shared-control intervals overlap. Backslash results can depend on filesystem state;
  absolute Unix colon names remain a separate control. Evidence is under
  `artifacts/separator-colon-20261209`. No inventory totals changed.

- The current uncommitted custom-place candidate rejects the tested longer
  invalid initial colon prefixes, including non-ASCII, emoji and underscore
  cases, before resolving later places. A 17-case WPF 11 fake-COM comparison
  covers additional invalid prefixes, accepted ASCII prefixes and separator
  ordering. Windows passed 126 shared-resolver cases with one Unix-only skip,
  and Fedora passed all 127, on each of .NET 10 and .NET 11 using Windows-built
  test hosts. Fedora's independently built GTK probe passed 77 cases, and its
  real folder chooser rejected `a_:first` on X11 and headless Wayland. The
  WPF `parent/a_:first` failure and related spellings are addressed by the
  newer regressions above; virtual Shell namespace items, host-dependent drive errors and
  macOS remain open. WPF also passed six valid and invalid prefix cases at 32,
  128 and 512 characters. After moving the longer-prefix scan behind the shared
  resolver's existing classification, Windows passed 132 shared cases with one
  Unix-only skip and Fedora passed all 133 on each runtime; Fedora passed 83
  GTK probe cases and real chooser checks on X11 and Wayland. The
  [performance evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/LongColonPrefixEvidence-2026-12-09.md)
  records the 128-character accepted-prefix cost, allocation samples and the
  uninspected CPU snapshots; performance sign-off remains open. Receipts are under
  `artifacts/long-prefix-20261209`; API totals have not changed.

- On 9 December, an additional genuine WPF 11 fake-COM observation found that
  `1:first`, `é:first`, `+:first`, `@:first`, `_:first` and `:first` throw
  `ArgumentException` (0x80070057) before the later place on this Windows host.
  The previous uncommitted candidate failed all six new shared-resolver
  regressions on Windows and Fedora 45 and all six Fedora GTK probe cases.
  The updated candidate passed 98 shared tests on Windows with one Unix-only
  skip and 99 on Fedora, each on .NET 10 and .NET 11; Fedora used Windows-built
  test hosts. Fedora passed 60 GTK probe tests on .NET 11 and the real GTK
  chooser check on X11 and headless Wayland. The WPF fake-COM run passed all
  31 asserted boundary cases. WPF also rejected tested colon-only,
  rooted invalid-prefix, two-non-ASCII-character and emoji-prefix cases, but
  passed `11:first` to the fake dialog. These are observations, not native
  chooser or cross-host verification. The candidate at that point did not yet
  implement the observed longer non-ASCII, emoji and underscore-containing
  prefix failures; see the newer entry above. The
  [benchmark record](../benchmarks/RPF.FolderPlaces.Benchmarks/ColonPrefixEvidence-2026-12-09.md)
  includes separate allocation and CPU captures and inconclusive repeated
  control timings; CPU snapshots still need inspection. Results are retained under
  `artifacts/colon-boundary-20261209`; the inventory counts remain unchanged.

- WPF 11 configured two `::{GUID}` Shell namespace items through the fake
  dialog without throwing. The earlier colon-prefix candidate incorrectly
  rejected them as empty prefixes; the current candidate passes the spelling to
  the shared resolver. On .NET 10 and .NET 11, 99 shared tests passed on Windows
  with one Unix-only skip and all 100 passed on Fedora using Windows-built test
  hosts. The Fedora .NET 11 GTK probe passed 60 tests, including a literal Unix
  directory whose name resembles a namespace item. Native namespace mapping on
  GTK and macOS is not implemented or verified; passing the spelling to a
  filesystem resolver is not equivalent to supporting the WPF virtual item.
  The [namespace benchmark record](../benchmarks/RPF.FolderPlaces.Benchmarks/ShellNamespaceEvidence-2026-12-09.md)
  records inconclusive unchanged-input timing intervals and the limits of the
  sampled allocation and CPU evidence.

- An uncommitted candidate rejects nonempty drive-relative custom places before
  resolving later places in GTK and the shared folder resolver; absolute Unix
  colon names remain available. Fedora 45 passed 46 GTK production-probe tests,
  two targeted colon-path checks and 84 shared-resolver tests on each of .NET 10
  and .NET 11. Windows passed 83 shared-resolver tests on each runtime, with one
  Unix-only test skipped per run. The WPF 11 fake-COM
  comparison passed 14 cases. Real GTK folder choosers passed the drive-relative
  check on Fedora X11 and headless Wayland. macOS panels, a real Windows Shell
  dialog and unavailable-drive exception differences remain under investigation;
  this test evidence does not reduce API totals. Release .NET 10/11 timing and
  allocation samples are recorded in the [benchmark evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/DrivePlaceEvidence-2026-12-09.md).
  Repeated GTK control timings were inconclusive and CPU snapshots still need
  inspection before a performance decision.
  On this Windows host `a:b` produced a `Win32Exception`, so the candidate's
  general `ArgumentException` for drive-relative letters does not yet establish
  WPF parity for unavailable or device-backed drives. A direct Shell diagnostic
  on the same host returned 0x8007000F (ERROR_INVALID_DRIVE) for the tested
  `A:` spellings and 0x80070057 for `C:b` and `Z:b`; this does not establish a
  portable rule for other drive mappings.

- On 9 December, genuine WPF 11 and the current RPF Windows configuration
  backend each passed 14 fake-COM colon-spelling checks on this Windows host.
  They rejected the tested nonempty `C:` drive-relative spellings with
  `ArgumentException` before the later place, including `C:first` while `first`
  existed in the isolated current directory. They accepted `C:` as the drive
  root and passed the tested `rpf:`-prefixed spellings to the fake dialog. On
  Fedora 45, two managed tests of the current production GTK probe showed that
  `C:first` resolves a Unix directory of that name when present and skips it
  when absent, continuing to the later place in both file and folder modes.
  The Windows fixture does not show a real Shell dialog, and the Fedora check
  does not open GTK; native display, arbitrary drive mappings and URI-like Shell
  items remain unverified. Instrumented runs passed on both hosts;
  Mtpunittestmcp reported 12/15 lines and 50% of branches in Windows
  `ConfigureItemDialog`, and 8/10 lines and 71.43% of branches in GTK
  `ResolveDirectoryAtCapture`. Receipts are in `artifacts/colon-place-20261209`.

- On 9 December, the previously unrun initial-hint native scenario failed on
  Fedora 45 X11 before reaching the custom-place disposal assertions. A retained
  .NET 11 test assembly dispatched automation to the shared GTK thread after a
  direct backend had initialized GTK on the test thread, raising an affinity
  exception. With an uncommitted test-driver correction, a Fedora Release
  .NET 11 build passed with zero warnings and errors. The direct-backend
  initial-hint scenario, including the resolver-plus-disposal failure, and a
  shared-dispatcher callback-failure scenario each passed once on X11 and
  nested Weston Wayland (four tests, no skips). The same Fedora-built assembly
  passed 13 managed folder-demo tests on Windows. An instrumented X11 rerun
  passed once without skips; Mtpunittestmcp reports 95/160 lines and 68/170
  branches in the production `GtkFolderCustomPlacesProbe`, but the report does
  not include coverage of the test driver itself. These checks use synthetic
  input and do not establish Windows Shell or visual parity. Failure and passing
  native receipts are under `artifacts/native-driver-20261209`.

- On 9 December, the uncommitted GTK candidate's native custom-place shutdown
  test initially failed on Fedora 45 X11 because its expected `MoveNext`
  sequence omitted the now-observed `Current` callback. After updating the
  test, a Release .NET 11 build passed with zero warnings or errors; shutdown
  during `Count`, enumerator creation, `MoveNext` and `Current` each passed on
  isolated X11 and nested Weston Wayland (eight tests, no skips). The directly
  constructed GTK backend reads `Current` after successful `MoveNext` and stops
  before resolving or adding the place. The existing WPF 11 fake-COM shutdown
  oracle continues to `AddPlace` and advances the enumerator; the fixtures exercise different
  hosts, and the shutdown behavior remains open. An instrumented X11 `MoveNext`
  rerun passed; Mtpunittestmcp reported 14/19 lines and 56.25% of branches in
  production `PrepareFolderPlaces`. Receipts, including a separate incidental
  GTK sidebar-order failure, are under
  `artifacts/gtk-place-shutdown-20261209`.

- A public ownerless `OpenFolderDialog.ShowDialog` test now starts caller
  dispatcher shutdown inside the first custom-place `MoveNext`. On Fedora 45
  X11 and nested Weston Wayland, the uncommitted candidate kept the observed
  enumerator callbacks on the caller thread, read `Current`, installed the shortcut,
  advanced and disposed the enumerator, displayed the chooser and returned
  false after synthetic cancellation (one test per backend, no skips). An
  instrumented X11 rerun passed; Mtpunittestmcp reported 12/19 lines and 62.5%
  of branches in production `PrepareFolderPlaces`. The Fedora-built test
  assembly passed 13 managed folder-demo tests on Windows. The public test does
  not establish real WPF Shell shutdown behavior, an owned-session result,
  physical input or visual parity. Receipts are under
  `artifacts/public-place-shutdown-20261209`.

- The public GTK test driver now waits for the requested shortcut before
  cancelling, avoiding cancellation while preparation is still pending. The
  custom-place shutdown case and the existing post-shutdown chooser case each
  passed once on Fedora 45 X11 and nested Weston Wayland (four tests, no skips);
  an instrumented X11 public-place rerun also passed. Mtpunittestmcp reported
  12/19 lines and 62.5% of branches in production `PrepareFolderPlaces`. The
  same Fedora-built assembly passed 13 managed folder-demo tests on Windows. An
  opt-in genuine WPF public-dialog fixture built on Windows with zero warnings
  or errors, and its default run correctly skipped the interactive test. The
  desktop-control launch dry run returned a tool error, so no real WPF dialog
  was opened or compared. Receipts are in
  `artifacts/public-place-readiness-20261209`.

- An isolated, locally patched GTK 3.24.52 experiment ordered application
  shortcut rows by their stored index. With that scratch library, the Fedora 45
  .NET 11 candidate passed three mixed-place, one seeded-bookmark, one Unicode
  and one single-dot run on each of X11 and nested Weston Wayland (12 tests,
  no skips). The stock Fedora build still exhibits the ordering failure; neither
  installed GTK nor RPF production code was changed. Collisions, dynamic sidebar
  changes, accessibility, distribution and visual parity remain unverified.
  Patch and receipts are in `artifacts/gtk-places-20261208/experimental`.

- On 8 December, the uncommitted GTK folder-dialog candidate was freshly built
  on Fedora 45 with .NET 11. Isolated X11 custom-place runs passed once and
  failed once; nested Weston Wayland failed twice on displayed shortcut order.
  All four shortcuts navigated correctly in the failed runs. Unicode and
  single-dot scenarios passed once on each backend. Each run contained one test
  with no skips; receipts are in `artifacts/gtk-places-20261208`. The ordering
  issue remains open; visual and Windows Shell parity are unverified.

- A balanced fresh-process follow-up to the `InputScopeName` reflection timing
  comparison found wide, overlapping intervals on .NET 10 and .NET 11. It did
  not establish equivalence or explain the earlier gap; methods, limits and
  allocation counters are in the [benchmark evidence](../benchmarks/RPF.InputScope.Benchmarks/README.md).

- `InputScope` and `InputScopeName` converter attributes now use the version
  recorded by WPF 11. Nine focused tests passed on Windows and Fedora 45 under
  each of .NET 10 and .NET 11, including converter resolution with main's
  version-10 assembly identity. Fedora used Windows-built binaries. The cause
  of an observed reflection timing gap remains unresolved; see the [benchmark
  evidence](../benchmarks/RPF.InputScope.Benchmarks/README.md). macOS and full
  input-method parity remain unverified.

- Shared custom-place preflight now handles observed Desktop-relative path forms
  and skips malformed place paths. A clean snapshot passed the focused selection
  on Windows (106 passed, six Unix-only skips) and Fedora 45 (112 passed) under
  both .NET 10 and .NET 11; Fedora used Windows-built binaries. Native chooser
  and visual parity remain open. See the [benchmark evidence](../benchmarks/RPF.FolderPlaces.Benchmarks/relative-places-2026-12-08.md).

- An uncommitted span-based relative-place classifier passed all 71 focused
  tests on Windows and Fedora 45 under .NET 10 and .NET 11. Windows managed
  benchmarks for four relative paths were faster with non-overlapping intervals
  on both runtimes; allocation samples no longer show the classifier `Split`
  calls. An earlier scanner candidate's focused Windows coverage report showed
  all lines and branches in `IsSimpleNestedPlace` and
  `HasOrdinaryTrailingComponents`; class coverage was 129/160 lines and
  142/204 branches. CPU attribution and native chooser
  parity remain unverified. A further path-joining allocation reduction passed
  77 focused cases on Windows and Fedora 45 under both runtimes. A clean
  snapshot also passed a broader selection under both runtimes: 106 passed with
  six Unix-only skips on Windows, and all 112 passed on Fedora. The final
  timing comparison is recorded. See
  `benchmarks/RPF.FolderPlaces.Benchmarks/relative-places-2026-12-08.md`.
- On 8 December, the uncommitted folder-dialog candidate's focused platform
  suite passed 359 tests and skipped 28 on Windows under each of .NET 10 and
  .NET 11. The skips require Unix filesystem or permission behavior. Fedora 45
  passed 386 and skipped one Windows UNC case under both runtimes. Performance
  review of relative custom-place parsing remains in progress. A test split in
  the working tree repairs the source-linked benchmark fixture: 56 linked tests
  and 40 production-assembly tests passed on Windows and Fedora with .NET 10.
  Fedora used Windows-built binaries for these reruns. These results do not
  establish native chooser or visual parity.
- An uncommitted SDK build candidate runs the WPF event API generator as a
  managed tool even when the parent enables Native AOT. Seven focused tests
  passed on Windows and Fedora 45 under both .NET 10 and .NET 11. They check
  the actual generator output, host selection and the generator's restore
  graph. Repeated Windows net10 benchmarks found a small generator slowdown;
  its cause and a correction remain under investigation. CPU attribution and
  allocation comparisons remain limited as documented in
  `benchmarks/RPF.WpfEventGenerator.Benchmarks/README.md`. These checks do not establish product Native AOT support.
- On 8 December, a new scripted Wayland regression test on Fedora 45 and
  .NET 11 failed: a surface configure with no new toplevel proposal replayed
  an earlier 80-pixel size after a constraint had raised the current size to
  100 pixels. An earlier uncommitted candidate passed four focused Fedora .NET 11
  configure tests, including the regression and a popup proposal. The full
  Fedora Wayland suite passed 258 tests on each of .NET 10 and .NET 11; some
  existing environment-dependent cases return early. The Windows .NET 11
  Wayland suite initially reported 239 passed, 11 failed and 8 skipped when
  Linux-specific tests tried to load `libc.so.6`. After those tests were made
  explicit platform skips, Windows reported 239 passed and 19 skipped; the
  new scripted tests were among the skips. A Fedora retest after the skip
  changes could not start because the host ran critically low on disk space.
  Source review also found early publication of maximized state before the
  surface configure commits; a further candidate passed six filtered Fedora
  .NET 11 configure tests. The handler also retains normal dimensions and
  request ordering through scripted configure batches;
  the Wayland suite after the upstream update passed 262 and skipped six on
  Fedora for each of .NET 10 and .NET 11 without a compositor. Windows .NET 10
  and .NET 11 each passed 239 and skipped 31, including Linux-specific cases. Some Fedora
  environment-dependent cases return early. Fedora .NET 10 and .NET 11
  headless Weston runs passed a mapped-window maximize and restore check and
  the full suite (269 passed, one keyboard-dependent skip per runtime). Earlier
  popup tests crashed Weston before their owners were mapped; presenting those
  owners first made the isolated popup and subsequent full runs pass; production
  handling of an unmapped popup owner remains unverified.
  Other compositor, WPF, platform and performance verification remain open; see [initial
  window-size evidence](window-initial-size.md). This does not remove the
  `Window` inventory entry or establish platform parity.
- On 8 December, 45 package-signature and related cases passed on Windows and
  Fedora using the uncommitted .NET 10 package-update candidate. One external
  interoperability case returned without testing an external input. These
  checks do not establish packed-consumer behavior or complete WPF parity.
- A WPF 11 bitmap pixel comparison exposed a difference in Skia's standard
  linear sampling. An uncommitted device-space coverage and explicit bilinear
  sampling candidate matches one guided opaque bitmap row within three channel
  values; four focused .NET 11 tests pass on Windows and Fedora 45. The shader
  creation currently allocates per call and is not connected to rendering;
  EventPipe sampled uniform dictionaries, shader wrappers and arrays in the
  candidate on .NET 10 and .NET 11. Transparency, transforms, other sampling
  modes and performance remain open.
- WPF 11 pixels confirm that malformed dynamic guidelines on one axis disable
  snapping on both axes. An uncommitted two-axis frame capture models this
  atomic publication; five focused .NET 11 tests pass on Windows and Fedora 45.
  Performance checks remain in progress, and the renderer does not yet use it.
- An uncommitted dynamic-guideline capture helper now sorts source pairs by
  driven position before native-style validation, preserving the order of
  equal positions. Seventeen focused .NET 11 tests pass on Windows and Fedora 45,
  including a warmed managed-allocation check. WPF 11 pixel checks distinguish
  sorted out-of-order input from a malformed sorted sequence, for which WPF
  renders without snapping.
  Large non-NaN inputs now use a stable index-aware sort; NaN keys retain the
  native insertion comparisons. The helper is not yet connected to rendering;
  dynamic animation, scoped frames and full performance validation remain open.
- On 8 December, a Windows WPF 11.0.0 pixel comparison established the
  reflected-transform result for two orderings of coincident dynamic guideline
  pairs. Both corresponding TUnit cases pass on Windows and Fedora 45 in the
  uncommitted package and rendering candidate. An initial Fedora build reported
  two MinVer warnings because its Windows worktree metadata was not a valid
  Linux Git path. Rebuilding with Linux `GIT_DIR` and `GIT_WORK_TREE` paths to
  the same checkout completed without warnings, and both tests passed again.
  These cases do not resolve the other guideline failures below.
- An uncommitted VS Code designer dependency candidate updates the main Node
  type definitions and adds a separately pinned minimum-host compile check.
  On Windows both compile checks passed; nine existing extension tests passed
  with an explicitly selected candidate host. The default bundled host failed
  its render case because its older runtime configuration uses invariant
  globalization. Rebuilding the bundle, a fresh Fedora host build and a real VS
  Code 1.90 host run remain open. No WPF inventory count changed.
  A clean Fedora npm install with lifecycle scripts enabled and both compile
  checks passed; nine extension tests passed against the candidate host and
  VSCE generated a manifest for an existing VSIX. Actual release signing and
  the VS Code 1.90 host remain unverified.
  A clean Windows npm install on the checkout's NTFS filesystem also succeeded
  with lifecycle scripts enabled; nine extension tests passed with the
  candidate host, and VSCE generated a manifest for an existing VSIX.
  A direct Fedora protocol smoke check of that existing portable host publish
  returned a PNG and the expected four element types for simple XAML; malformed
  XAML produced a diagnostic. This is not a fresh Fedora build or extension test.
  The uncommitted relative host-path fix passes a TUnit integration test on
  Windows and Fedora 45 under .NET 10 and .NET 11. It covers ordinary relative
  paths, child startup, and direct-file, directory and PATH cases involving a
  symlink followed by `..`. Fedora also rebuilt the test project with zero
  warnings and ran both targets using a temporary Linux Node runtime. A
  Fedora pre-fix run failed the directory case. Windows same-drive relative
  and root-relative paths passed; discovery of an existing other-drive and
  WSL UNC file also passed on .NET 10 and .NET 11. Child launch from those
  paths and performance remain unverified. No WPF inventory entry was removed.
  Two TUnit integration tests now pass on each OS and runtime, including a
  real designer-host render through a symlink and `..`; the host was an
  existing portable publish, not a fresh host build.
  A source audit found Operations Dashboard is the only executable project
  under `samples`; the other six projects are supporting libraries. The
  dashboard links the lab and card sources, but runtime behavior and platform
  coverage were not verified by this audit.
- A fresh .NET 11 full graphics test run against the uncommitted package and
  rendering candidate failed on both systems: Windows passed 1,382 cases,
  failed six and skipped 36; Fedora passed 1,403, failed five and skipped 16.
  Five guideline-rendering cases failed on both, and a text-decoration case
  failed only on Windows. The candidate also includes unrelated rendering work,
  so these results do not establish that package versions caused the failures.
  A Windows WPF comparison also found a real underline pixel difference and
  guided decoration shapes in the WPF drawing tree; adjusting the test's dark
  pixel threshold alone would leave that difference unresolved.
  An uncommitted follow-up records the observed decoration scopes and
  guidelines; 31 focused decoration and 76 AccessText tests pass on each of
  Windows and Fedora 45 under .NET 10. The tested Windows underline fringe
  still differs from WPF, two other Skia area checks fail, and broader
  regression and performance checks remain open.
  A subsequent .NET 11 graphics run of the uncommitted candidate reported
  Windows: 1,409 passed, eight failed, 36 skipped; Fedora: 1,429 passed,
  seven failed, 17 skipped. Five guideline cases fail on both platforms, two
  decoration coverage assertions need comparison with the WPF oracle, and
  the Windows WPF pixel oracle detects an additional real fringe mismatch.
  Warm rendering measurements also found increased allocations in this
  candidate; optimization and verification are ongoing. No inventory entry
  has been removed on the basis of this incomplete work. After correcting the
  text-effect command expectations against the observed decoration scopes,
  the .NET 11 TextBlock regression group passed all 2,544 cases on each of
  Windows and Fedora 45 using separately built binaries; this does not
  establish graphics-pixel parity.
  A Windows allocation trace of the rejected frozen-guideline cache experiment
  identified local-value snapshot allocations through the renderer's dynamic
  guideline check. The cache remains removed; rendering allocation and WPF
  guideline behavior still require a tested fix.
- Current uncommitted shared custom-place and preflight tests built with zero
  warnings on Windows and Fedora 45 under .NET 11. Four selected test classes
  passed 92 cases on Windows with six Unix-specific skips, and all 98 cases on
  Fedora without skips. GTK uses a separate resolver; the earlier X11 and
  Weston chooser scenarios exercise that native path but do not establish
  native macOS or complete Windows Shell behavior. The candidate also contains
  separate relative-path work and remains uncommitted.
- The 14 `DispatcherTimerParityTests` cases passed with no skips on Windows
  and Fedora 45 using source-built .NET 11 fixtures. They include the handled
  throwing-tick case used to correct the GTK dialog test; genuine WPF runtime
  comparison remains unverified. The Windows coverage run reached 93 of 111
  executable timer lines and 29 of 44 branches.
- The source-linked .NET 10 and .NET 11 folder-dialog fixtures built without warnings on
  Windows and Fedora 45. On Windows, 47 configuration cases and 10 result and
  unsubscription cases passed with no skips; these use fake COM interfaces,
  with real Shell item resolution where applicable, and do not display a
  chooser. Fedora passed 32 configuration cases and skipped 15 Windows-only
  cases; all 10 result cases skipped. These counts were observed on each
  runtime. An interactive Windows chooser run was
  not started because the required Computer Run application-launch tool
  returned an error during its dry run. Native Windows UI and visual parity
  remain unverified.
- A Fedora 45 X11 native folder-dialog run exposed two stale test assumptions.
  The callback-failure fixture relied on its throwing dispatcher timer rearming;
  it now uses a separate one-shot failing timer and passed its focused native
  case. The managed-path fixture expected an exception for a malformed custom
  place, while the current candidate skips it as observed by the WPF 11
  configuration oracle; its focused X11 case now passes for both unpaired
  surrogate forms. After both test corrections, the full
  `NativeOpenAndSaveOperateCorrectly` scenario passed on isolated Fedora X11
  and nested Weston Wayland under .NET 10 and .NET 11 with source-built fixtures
  and no skips. The .NET 10 scenario additionally exercised a caller compiled
  against the official WPF 10.0.13 reference assemblies. The Wayland session
  used synthetic input through an Xvfb host; Weston
  reported unavailable drag-and-drop cursors and XKB keymap warnings. These are
  test corrections around uncommitted code, not a claim of native Windows,
  physical-input or full dialog parity.
- The source-linked folder-dialog focused test project now builds on Windows
  and Fedora 45 under .NET 10 and .NET 11 with zero warnings and errors after correcting
  invariant formatting in test diagnostics. Seventeen managed
  `OpenFolderDialog`, service and service-completion cases passed on each
  system and runtime with locally built assemblies. A separate five-case Windows coverage run
  exercised 22 of 64 executable `OpenFolderDialog` lines; it did not exercise
  native show paths. These results do not establish native chooser or visual
  parity, and the changes are uncommitted.
- A fresh strict Fedora 45 `net11.0` folder-dialog Native AOT publish from the
  uncommitted working checkout failed in native compilation: the log contains
  440 IL3050 and 32 IL2026 analysis-error lines, and no published executable
  was found. Generated enum registrations and XAML reflection fallbacks remain
  among the reported paths. This default-mode result does not measure the
  registered-only configuration or establish Windows Native AOT behavior; see
  the [smoke record](../validation/FileDialogs/AotSmoke/README.md). A separate
  generated-source inspection found that enum types discovered by general type
  collection enter the main converter list without the serializer enum list's
  dynamic-code guard. An AOT-safe registration that preserves provider
  lifecycle and conversion behavior remains to be implemented.
- The current uncommitted System.Xaml packaging candidate validates the restored
  Permissions version separately for each target framework and checks that the
  files from different restore paths agree. Its 17 focused TUnit cases passed on
  Windows and Fedora 45 under both .NET 10 and .NET 11; Fedora used the
  Windows-built test assemblies. Multi-target packages built on both systems
  contained Permissions 10.0.15 DLL bytes matching the restored package for
  both targets. Fedora's scratch checkout emitted MINVER1001 because it has no
  Git metadata.
  The Extensions dependency closure, full performance verification, and final
  merge are still open; this does not establish WPF parity.
- An uncommitted System.Xaml packaging correction uses the centrally configured
  permissions version instead of a stale 10.0.13 path. Eight focused tests
  passed on Windows and Fedora 45 under each of .NET 10 and .NET 11; Fedora ran the Windows-built test
  assembly against the same source. The restored Permissions 10.0.15 package
  declares an Extensions 10.0.15 minimum, but the owned Extensions input is
  pinned to 10.0.13. Packed-consumer compatibility and the ownership migration
  remain open. A fresh external package consumer resolves the XAML permission
  forwarder and exercises the Extensions access-level factory on Windows and
  Fedora under both runtimes, using Windows-built packages and binaries; it
  does not establish the full dependency closure or exercise all permission APIs.
- A later uncommitted package correction rejects a version override when it
  disagrees with the restored Permissions path. Before the correction, a
  Windows `--no-restore` pack restored at 10.0.15 silently packaged 10.0.13.
  Afterward, matching native packs succeeded and the stale override failed with
  `RPF0010` on Windows and Fedora. Ten focused tests passed under .NET 10 and
  .NET 11 on each system, including a restored fallback-cache path; Fedora used the
  Windows-built test assembly. Fresh native packs on both systems contain the
  10.0.15 permissions bytes, reject the stale override and pass a narrow
  external consumer test. A normal multi-target pack also succeeded on each
  system with both net10.0 and net11.0 outputs; Fedora reported a MINVER1001
  warning from the mounted worktree. Full package closure remains unverified.
- A subsequent review found that the uncommitted version guard rejected NuGet's
  equivalent version spellings such as `10.0.15.0`. The candidate now uses
  NuGet normalization; thirteen focused cases passed under .NET 10 and .NET 11
  on Windows and Fedora 45, with Fedora running Windows-built test assemblies.
  The direct target probe also passed on Fedora, and native multi-target packs
  succeeded on both systems after the normalization change. Four additional
  tests exercise outer-build selection and stale-version rejection in both
  framework orders using isolated simulated NuGet-generated properties. All
  seventeen focused tests passed on Windows and Fedora under both runtimes;
  Fedora used Windows-built test assemblies. These fixtures do not run a real
  restore. Isolated Windows SDK 10.0.204 and 10.0.404 probes also exercised the
  normalization task, but did not build a complete package.
- A previous candidate skipped its inline normalization task when the restored
  and configured versions already matched. The seventeen focused tests passed
  on Windows and Fedora under both runtimes (Fedora used Windows-built test
  assemblies), and native multi-target packs succeeded on both systems again.
  Isolated target timings, sampled GC traces and their limitations are recorded in
  the validation checkout's `benchmarks/RPF.BuildCache.Benchmarks/README.md`;
  full-pack timing, CPU profiling and allocation attribution remain open. The
  current candidate described above always invokes the normalization task, so
  those timing results do not measure its present implementation.
  The separate version-11 public-dependency candidate's real-pack test now
  bounds its child process and cleans up on cancellation. Its successful-pack
  path and two interruption cases passed on Windows and Fedora 45 under
  .NET 10 and .NET 11; Fedora ran the Windows-built test assemblies. The
  interruption cases assert that the launched process exited, but do not
  independently inspect every descendant process.
  A fresh isolated Windows net11 build of the version-11 candidate with
  `RPFPermissionsVersion=10.0.15` succeeded, but its `XamlLoadPermission`
  forwarder names Permissions 10.0.0.0 instead of WPF 11's 11.0.0.0. In a
  separate `--no-restore --no-build` pack with that override, the previously
  restored 11.0.0 dependency remained in the nuspec. Both the requested version
  and actual restored/build inputs therefore need validation before the
  candidate can be merged. An uncommitted compile-time guard now checks the
  configured package version and the resolved signed Permissions assembly
  identity for System.Xaml and WindowsBase. Focused net11 Windows builds of
  both projects passed; System.Xaml also built on Fedora. A stale Permissions
  10 restore was rejected on both systems when building with `--no-restore`.
  Two TUnit cases each restore Permissions 10 and check rejection of both the
  old version setting and a stale restore with the 11.0.0 setting. They passed
  for net10 and net11 target builds on Windows and Fedora using a Windows-built
  net10 and net11 test assemblies. A Windows single-framework `--no-build --no-restore`
  pack using the previously built version-10 forwarder and stale restore still
  succeeded and declared Permissions 10.0.15, even when the configured version
  was 11.0.0: the compile-time guard did not run on that path. A later
  uncommitted package-time check invokes the reference check for each target;
  the same stale-input pack then failed with RPF0010 on Windows; the ordinary
  real-pack test passed on Windows and Fedora. After restoring 11.0.0 correctly
  without rebuilding, however, that pack succeeded with the previously built
  version-10 forwarder. Hash comparison confirmed the stale System.Xaml DLL
  was in the resulting package. A subsequent uncommitted package-time task
  inspects the actual per-framework DLL selected by NuGet and rejects incorrect
  permission forwarders in System.Xaml and WindowsBase. Seven focused TUnit
  cases passed on Windows and Fedora using a Windows-built net11 test host,
  including no-build packs of isolated stale System.Xaml outputs for both net10
  and net11; no package was produced in those negative cases. Normal
  WindowsBase packages also built on both systems. The first simultaneous
  cross-OS run failed on the shared build-task lock and a Windows temporary-file
  lock; the successful reruns used sequential operating-system runs and disabled
  MSBuild node reuse for the fixture. Four stale-output pack regressions for
  both owners and both target frameworks passed on Windows and Fedora using
  Windows-built net10 and net11 test hosts. Alternate pack inputs, macOS and
  performance evidence remain open. Three direct task tests passed on Windows for the current two
  assemblies and missing or malformed metadata. Mtpunittestmcp reports 35/37
  lines and 25/34 branches for the task in that run; it does not cover the
  subprocess pack execution. A Fedora run using Windows-built task-test
  dependencies failed with BadImageFormatException; all three cases passed
  after rebuilding the test host natively on Fedora.
- A subsequent review reproduced a package bypass: a custom `None` item added
  an older System.Xaml DLL under a Windows runtime asset path despite the valid
  generic output. A further uncommitted candidate checks explicit `lib`, `ref`
  and `runtimes` assets as well as build outputs. Two focused TUnit cases using
  renamed stale inputs passed on Windows and Fedora with a Windows-built net11
  test host, covering System.Xaml and WindowsBase. A separate valid custom
  runtime asset packed on Windows, and the ordinary System.Xaml package test
  passed on Fedora. Six direct task tests passed on Windows and Fedora with a
  native Fedora test build;
  Mtpunittestmcp reported 18/22 lines and 19/26 branches for the explicit-asset
  checker. Custom nuspec inputs, wider package paths, uncovered branches,
  performance remain under investigation.
  A fresh net11 consumer referencing both this candidate and official
  Permissions 10.0.15 failed with `RPF0011` on Windows and Fedora because the
  transitive official Extensions assets compete with RPF's owner. A Windows
  net10 probe with explicit Extensions asset exclusion built and published, but
  the restored graph still contained two Permissions providers. With official
  Permissions 11.0.0 that probe selected the newer Permissions assembly while
  retaining RPF's Extensions 10.0.15 owner; its compatibility is unverified.
  This is not a general fix for the duplicate dependency graph.
  System.Windows.Extensions references System.Drawing.Common, but an affected
  consumer path has not yet been established. The Permissions pack check
  verifies the restored path and version, not the input file hash.
- A metadata comparison of the WPF 11 reference and an earlier uncommitted net11
  candidate's `System.Xaml.dll` found different forwarding assembly versions:
  WPF forwards `XamlAccessLevel` to Extensions 11.0.0.0 and
  `XamlLoadPermission` to Permissions 11.0.0.0; the candidate forwards both to
  10.0.0.0. The member inventory's zero differences does not capture this
  identity mismatch. Updating the owner and Permissions to version 11 requires
  a coordinated package and platform validation; it has not been completed.
  Bounded comparisons of the original Extensions 10.0.15 net10 Windows asset
  against the corresponding 11.0.0 net10 and net11 Windows assets passed
  three TUnit checks each on Windows and Fedora under their respective runtime:
  input hashes, the seven Drawing forwarder names and destination versions,
  and access-level factory/property/argument replay. Fedora used the
  Windows-built test assemblies. This does not cover all Extensions behavior,
  the package graph, Permissions 11 behavior or macOS.
- A further uncommitted version 11 candidate selects distinct net10 and net11
  Extensions and Permissions assets. A Windows dual-target System.Xaml pack
  succeeded; its four dependency DLL hashes match their selected upstream
  assets. Metadata for its net11 System.Xaml forwarders now names the same
  11.0.0.0 destination versions as WPF 11 for `XamlAccessLevel` and
  `XamlLoadPermission`. Eight WindowsBase media and web-permission forwards
  also name the same version 11 Permissions destination as WPF in a Windows
  metadata comparison. The 17 Permissions and six Extensions package-item
  tests passed on Windows and Fedora under each runtime, with Fedora using
  Windows-built test assemblies. Three runtime owner tests and five forwarder
  tests, including a new direct metadata identity check, passed under each
  runtime on both systems. Four net11 owner-guard cases passed on Windows and
  on Fedora after a native test build; the initial Windows-built guard test
  could not load a platform-specific dependency on Fedora. Native Fedora
  dual-target packaging succeeded with matching hashes and the licence. A
  fresh native packed consumer passed one forwarder/hash/access-factory test
  per framework on each system. A separate consumer adding official
  Permissions 11.0.0 still fails with `RPF0011` on both systems. Full package
  closure, other behavior, performance profiling and release readiness remain
  open.
- A new uncommitted `MissingApiInventory --forwarders` check compares declared
  destination identities directly from assembly metadata. The old version-10
  System.Xaml candidate reports two differences against WPF 11; the version-11
  candidate reports none. The earlier WindowsBase candidate reports 31
  mismatches: each names System.Xaml 10.0.0.0 where WPF 11 names 11.0.0.0.
  These are identity differences, not additional missing members. A later
  uncommitted shared-identity candidate sets version 11.0.0.0. Fresh Windows
  net11 builds report zero forwarding identity differences for WindowsBase
  (64 reference forwards), System.Xaml (3), PresentationCore (3), and
  PresentationFramework (6). These checks cover declared forward destinations,
  not the assemblies' full APIs or behavior.
  Nineteen compatibility-host tests, including the existing precompiled WPF
  fixture, passed under .NET 10 and .NET 11 on Windows and Fedora; Fedora ran
  Windows-built test binaries. This cross-cutting migration still needs broader
  package, platform and application testing. A native Fedora net11 WindowsBase
  build also reports zero differences for its 64 forwards, with three
  MINVER1001 warnings because its mounted worktree is not recognized by Git.
  Three focused checker tests, including nested forwarding, passed
  on Windows and Fedora under each runtime; Fedora used Windows-built test
  binaries. The member counts above have not been changed by these checks.
- WPF 11 declares version 4.0.0.0 in the `InputScope` and `InputScopeName`
  converter attributes. The declarations and snapshots now match that metadata.
  With main's version-10 assembly identity, nine focused
  tests, including converter resolution, passed on Windows and Fedora 45 under
  both .NET 10 and .NET 11; Fedora used Windows-built binaries. Performance and
  macOS verification remain open.
- The official Extensions 11 package's generic net11 asset was tested alone on
  Fedora: a TUnit call to `XamlAccessLevel.AssemblyAccessTo` threw
  `PlatformNotSupportedException` (and the build reported CA1416). The reviewed
  Windows implementation used by the candidate passed the bounded access-level
  replay there. Diagnostic-only package experiments showed that adding a
  public Permissions dependency removes the duplicate Permissions payload but
  introduces the same Extensions conflict, while SDK package preference alone
  still leaves an official Windows runtime asset in RID-less publish manifests.
  These experiments did not produce an accepted coexistence fix. Repeated
  Windows target-only benchmarks and sampled GC traces are recorded in the
  validation checkout's `benchmarks/RPF.BuildCache.Benchmarks/README.md`;
  they do not measure a complete pack or establish CPU attribution.
- A scratch-only coexistence prototype uses a public Permissions dependency,
  validates the reviewed Extensions inputs and publish paths, and selects the
  RPF runtime asset. With the prototype guard enabled, a narrow direct
  Permissions consumer published and passed one forwarder/hash/factory test
  on Windows and Fedora for net10 and net11; win-x64 and linux-x64 publishes
  also passed for both frameworks on their matching systems. Eight publish-guard negative
  and positive cases passed on each system. A separate compatibility-owner
  prototype passed eight focused tests per system, including altered, missing
  and unreviewed runtime-target cases. These are isolated prototypes, not
  integrated production changes; additional version, RID, compatibility-host,
  Native AOT, package-graph and performance validation remains necessary.
- A later scratch-only package carries version-11 System.Xaml binaries and
  scopes the SDK conflict preference to System.Windows.Extensions. Its direct
  Permissions 11 consumer passed one forwarder/hash/factory test for net10
  and net11 on Windows and native Fedora, both RID-less and with win-x64 or linux-x64 on the matching system. A Windows net11 collision probe
  confirmed an explicit consumer preference selected a separate System.Xaml
  provider while the Extensions test passed. This is not an integrated fix:
  compatibility-host replay of older callers, additional runtime identifiers,
  negative graph cases, Native AOT and performance validation remain open.
- A genuine caller compiled against Extensions 10.0.15 was replayed against
  the candidate version-11 owner. On Windows and Fedora, a normal load context
  ran its XamlAccessLevel factory but the current compatibility policy rejected
  the older requested identity. An isolated policy prototype accepted the
  caller and rejected version 12 and a different public key; three focused
  TUnit cases passed on each system (Fedora used Windows-built test binaries).
  The correction is not integrated; older target-framework owner identities,
  other caller shapes and the full host/package closure still need validation.
- The uncommitted version-11 validation candidate now permits an older requested
  Extensions version when the reviewed owner identity, key, dependencies and
  bytes pass the existing checks. A precompiled version-10 caller failed before
  this change and passed through the public compatibility host afterward.
  Three focused TUnit cases per runtime passed on Windows and Fedora, including
  rejection of a newer version and a different key; Fedora used Windows-built
  binaries. Full package-closure, host compatibility and required performance
  profiling remain open; no API inventory counts have been reduced.
- After adding a fixture metadata assertion, the full compatibility-host test
  assembly passed 23/23 cases without skips on Windows and Fedora under net10
  and net11. The tests include the older caller and identity rejection cases;
  Fedora executed Windows-built binaries. Performance profiles and broader
  package and application validation are still outstanding.
- Fedora-native isolated builds and runs also passed all 23 compatibility-host
  tests without skips under net10 and net11. Each native build emitted six
  MINVER1001 warnings: the Windows worktree metadata uses a path that MinVer
  cannot resolve in WSL, so its version fell back to 0.0.0-preview.0. Fedora
  Git can resolve the checkout with translated GIT_DIR and GIT_WORK_TREE;
  the build warning itself remains unresolved.
- Fedora MinVer was checked with `GIT_DIR` set to the translated worktree Git
  directory and `GIT_WORK_TREE` to the mounted checkout. The actual MSBuild
  MinVer target then completed without MINVER1001 and calculated
  `0.1.0-preview.0.4816`, matching Windows for this checkout. Its Git status
  scan took substantially longer on the mounted checkout. This is a scoped
  invocation workaround; the checkout metadata and normal builds are unchanged.
- In the isolated coexistence prototype, the public compatibility-host entry
  point ran a packaged Permissions 11 consumer that invokes the precompiled
  Extensions 10 caller. Four focused cases passed on Windows and Fedora with
  net10 and net11, for RID-less and matching win-x64/linux-x64 publishes.
  Fedora published natively but ran Windows-built host-test binaries. The
  runtime-owner and scoped SDK conflict changes are still prototypes; full
  package graph, AOT and required performance evidence remain open.
- The uncommitted compatibility-host candidate now validates and accepts the
  reviewed Windows Extensions runtime target while rejecting changed bytes,
  missing assets, incorrect RID, asset kind, package path or version, and a
  competing generic runtime owner. The approved case failed before the change.
  The full 31-case host suite passed without skips on Windows and native Fedora
  for net10 and net11; Fedora builds each emitted two MINVER1001 warnings from
  the mounted worktree. Targeted net11 coverage measured 63/69 policy lines
  and 61/74 branches; it does not establish full package or behavior coverage.
  The scoped package conflict fix, Native AOT and performance evidence remain
  unintegrated or incomplete.
- A Windows BenchmarkDotNet comparison of the public host using a source
  reference closure measured net10 baseline 13.21 ± 0.989 ms and candidate
  14.60 ± 1.253 ms, and net11 13.59 ± 0.592 ms and 13.57 ± 1.153 ms.
  Intervals overlap; fresh noncollectible contexts and distribution variation
  limit interpretation. Separate allocation traces and CPU snapshots were
  captured, but alternate-asset cost and CPU self/inclusive analysis remain
  open. Evidence is in the validation checkout's
  `benchmarks/RPF.BuildCache.Benchmarks/compatibility-host-2026-12-07.md`.
- The uncommitted build-owner guard now contains the tested coexistence checks
  for the reviewed official Extensions 11 inputs, while retaining the RPF
  runtime owner requirement and rejecting unreviewed publish and dependency
  assets. A source-linked TUnit harness passed 21 cases on Windows and a
  Fedora-native build, including forged versions, paths, bytes and dependency
  graphs. The test harness is currently outside the repository. Scoped SDK
  conflict resolution and the public Permissions dependency are not integrated;
  persistent regression tests, pack validation and performance remain open.
- Fourteen permanent TUnit cases now cover coexistence in restored asset,
  dependency and publish graphs, including altered bytes, unknown versions,
  incorrect RIDs, missing owners and a forged publish origin. All passed on
  Windows and Fedora-native net11. The Fedora build emitted two MINVER1001
  mounted-worktree warnings. Targeted Windows coverage was 108/125 guard
  lines and 99/146 branches; remaining branches and other framework cases are
  not established by this result. Package conflict resolution and performance
  validation remain open.
- The uncommitted WPF 11 package candidate now declares
  System.Security.Permissions 11 as a public dependency instead of embedding
  its DLL, and applies Extensions conflict resolution only to the two reviewed
  package IDs. A real packed candidate passed one forwarder/hash/factory
  consumer test on Windows and Fedora for net10 and net11, with and without
  matching OS runtime identifiers. A transitive-only net11 consumer passed on
  both systems; a Windows collision probe preserved an unrelated System.Xaml
  package preference. The permanent package-manifest test passed on Windows
  and Fedora under both runtimes, with Fedora running Windows-built test IL
  and building the package natively. The package inspector compiles with the
  changed ownership rule but a full release-feed inspection, Native AOT,
  broader package graphs and performance evidence remain open.
- After integrating the public Permissions dependency, a fresh source-reference
  build exposed a regression: net11 compatibility-host tests fail on Windows
  and native Fedora because the output selects the official generic
  Extensions assembly and lists it as a competing runtime provider. On
  Windows the full suite had 29 passes and 3 failures; Fedora's focused legacy
  cases had 3 passes and 2 failures. An isolated Windows source-project probe
  with an explicit reviewed runtime reference produced the expected hash and
  passed its factory check, but no general source-project fix is integrated.
  Earlier passing source-host results predate the dependency integration.
- The uncommitted candidate addresses the source-reference regression by
  limiting the exact Permissions central pin to its two direct project owners.
  With transitive pinning still enabled for other packages, Windows and
  Fedora-native builds select the reviewed Extensions hashes and pass all 32
  compatibility-host tests on net10 and net11. The two central-version tests
  passed on both systems; Fedora native builds had MINVER1001 worktree warnings.
  A freshly repacked candidate also passed focused direct and transitive net11
  consumers on each system. Broader central-package graphs, release-feed
  inspection, Native AOT and required performance evidence remain open.
- Build-target benchmarks on Windows found overlapping baseline and candidate
  timing intervals for direct and transitive net10/net11 consumer graphs. The
  guard now avoids a duplicate hash of accepted assets; separate before/after
  timings also overlap and sampled allocations do not establish a reduction.
  Fourteen guard tests passed on Windows and Fedora-native net11, and a freshly
  packed candidate passed one focused consumer test per runtime and system.
  CPU snapshots were captured but not analyzed; full builds, larger graphs and
  Fedora performance remain open. Details are in the validation checkout's
  `benchmarks/RPF.BuildCache.Benchmarks/extensions-conflict-2026-12-07.md`.
- The proposed Extensions 10.0.15 servicing input passed a bounded comparison
  against 10.0.13: seven Drawing forwarders and XamlAccessLevel factory replay
  passed on Windows and Fedora under .NET 10 and .NET 11. Fedora ran the
  Windows-built audit. Broader owner, package and behavior checks remain open;
  the production owner is still 10.0.13.
- An uncommitted 10.0.15 owner candidate updates the package input, provenance
  and integrity checks together. Its Windows .NET 11 ownership tests pass, and
  four build-guard cases accept the approved bytes and reject modified bytes for
  both target-framework labels on Windows and Fedora .NET 11. Fedora used a
  native build, with five MINVER1001 warnings from the mounted worktree. A stale,
  locked MSBuild task DLL required an isolated task build for the guard checks;
  full candidate package and platform verification remain open.
- An uncommitted MSBuild candidate uses source-keyed task outputs, verifies
  source hashes, serializes cache preparation, and packs the selected task.
  Twenty-two focused layout, changed-source, forced-collision, concurrent-build,
  damaged-cache, disappearing-file, preserved-timestamp, `--no-build` and interrupted-publication checks passed on Windows and
  Fedora 45 with .NET 11. Fedora used a native test build. Windows and Fedora
  packages from the earlier cache candidate held their selected tasks' exact
  SHA-256 and each passed a narrow native consumer test. The newer cache
  candidate's Windows package also matches its selected task. Broader
  concurrency, package scenarios and
  promotion remain open. Warm task-preparation timing intervals overlapped on
  .NET 10; a repeated .NET 11 run overlapped for artifacts but not legacy.
  Sampled allocation traces include startup and do not isolate the difference;
  CPU-time snapshots were captured but their call trees have not been analyzed.
  Timings predate the key-isolated intermediate build correction.
  These checks do not establish
  full package or WPF feature parity.
- The designer host's invariant-globalization setting prevents ordinary text
  previews from initializing their `en-US` culture. An uncommitted candidate
  uses normal globalization and passes nine extension tests on Windows and a
  Fedora-native host. Repeated Windows .NET 10/11 protocol timing intervals
  overlap against a baseline that requires an environment workaround; the
  unchanged default fails, and parent-traversal changes were not independently
  measured. Allocation traces show substantial existing compiler and metadata
  allocations. CPU-only profiling, AOT and macOS verification remain open.
- The VS Code extension's `minimatch` development dependency is locked to
  11.0.10 and its override requires at least that version. Clean npm installs
  and audits on Windows and Fedora 45 report zero vulnerabilities. GitHub's
  three corresponding dependency alerts are marked fixed.
- Aero2 theme tests now check WPF 11's separate border and background draws,
  including inset uniform strokes and geometry for gradient borders. The 346
  Aero2 presentation cases pass on Windows and Fedora 45 with the in-progress
  package candidate. Other full-suite failures and visual differences remain.
- The menu-navigation rendering test now releases its own mouse capture in a
  `finally` block. This fixes a Fedora full-suite interaction with a later
  GridSplitter test. With the in-progress guideline candidate and its focused
  tests present, the Fedora 45 .NET 11 Skia suite passed 1,344 tests and skipped
  16; the three later-added nearest-guideline pixel cases were not in that run.
  Windows .NET 11 passed all 12 desktop-control rendering tests. The capture
  cleanup is committed as `b1879b13e`; it does not complete a WPF API entry.
- WPF 11 pixel checks found that dynamic guideline offsets are rounded separately
  from their leading coordinate. An earlier isolated RPF candidate passed
  12 focused X/Y, transformed and retained-drawing tests on Windows and Fedora.
  A separate nearest-guideline selection and rounding helper passed 17 focused cases on
  each system, but full geometry integration is not complete.
- WPF 11 sorts public static guideline arrays before native validation; a NaN
  disables the collection in a sampled native render. An uncommitted static-axis
  capture helper now sorts into caller-owned buffers, reverses negative-scale
  device order and detects NaN. Its two-axis operation reports no captured guides
  when either axis is malformed or the push transform is rotated. The expanded
  coordinate suite passed 30 cases on Windows and Fedora 45, including a warmed
  allocation check. A Windows .NET 10/11 microbenchmark compares axis preparation
  with reusable buffers, excluding their setup; it does not measure rendering.
  This helper is not wired into rendering; dynamic animation, frame ownership
  and integration remain open.
- A separate uncommitted line/cubic device-path helper maps individual start,
  endpoint and control points and preserves contour closure. WPF 11 rendered a
  sampled quadratic identically to its cubic elevation; the candidate now
  converts original quadratic doubles before snapping. Focused tests include
  rotated and singular child transforms. Raw
  quadratic and conic verbs are still rejected by the iterator path; arc
  conversion, rendering, stroke widening and brush sampling remain unconnected.
  WPF's source also applies geometry and device transforms in separate stages.
  The candidate line, cubic and quadratic helpers now have two-stage overloads;
  all nine focused path tests pass on Windows and Fedora 45. An unconnected
  retained filled-figure traversal supports those segment families and their
  poly variants and arcs using RPF's existing float-based converter; eleven
  further focused tests and three existing converter regression cases pass on
  both systems. WPF 11 rendering comparisons for arcs, stroke gaps, brush
  mapping, performance checks and renderer integration remain open. A native WPF 11
  quadratic probe with a geometry
  translation of 16,777,216 and an opposite drawing translation differed from
  the untransformed rendering at 37 pixels (maximum channel difference 171);
  smaller sampled translations produced no pixel differences. Manually
  elevating the quadratic and applying those two float transform stages before
  handing the resulting cubic to WPF produced identical pixels to WPF's own
  staged quadratic for all four translations. This compares geometry within
  WPF and is not a complete transform characterization. A separate direct
  Skia rendering of the candidate helper on Windows and Fedora produced the
  same measurements on both systems. For the largest translation its image
  differed from WPF at 35 pixels (single-channel absolute difference sum 534,
  maximum 47), compared with 39 pixels (sum 940, maximum 144) when the
  transforms were precomposed. This is not an integrated RPF rendering test,
  and the remaining pixel differences have not been explained.
- A native WPF 11 comparison found that `PushGuidelineSet(null)` accepts the
  null value and preserves an outer guideline scope. The uncommitted RPF
  candidate now accepts it; one .NET 11 rendering test passes on both Windows
  and Fedora 45 after rebuilding the candidate's cached Skia dependency.
  Native WPF 11 also confirms that empty and X-only nested sets replace outer
  Y guidelines, and popping restores them. In the uncommitted RPF candidate,
  two replacement tests fail and the restoration test passes on both systems.
  A separate WPF 11 probe accepts null X and Y collections; the candidate now
  renders all three null-property combinations and preserves a populated opposite
  axis; six focused tests pass on Windows and Fedora 45. A native WPF 11 probe
  also rejects a mutable guideline set owned by another thread and accepts a
  frozen one. The candidate now matches both outcomes, with two focused tests
  passing on each system. Windows .NET 10/11 recording timings vary with run
  order, and GC traces show existing drawing allocations. Timings of the earlier
  non-null rendering check have overlapping intervals, while GC traces show
  existing guideline rendering allocations. The full scope implementation remains open.
- WPF maps individual geometry points to their nearest guideline, preserves the
  order of coincident guidelines, and snaps widened stroke outlines. Three
  Windows pixel tests for intermediate and coincident guidelines still fail with
  the candidate. The existing Windows TextBlock underline comparison also remains
  failing. Rotation, nested scopes, brush and bitmap sampling, other DPI values,
  visual parity and macOS remain unverified; no inventory totals have been reduced.
  See [guideline prerequisites](drawing-guideline-prerequisites.md).
- With the isolated candidate and updated NuGet package cohort, the Windows
  .NET 11 Skia suite passed 1,346, failed the same three guideline cases and one
  text-decoration case, and skipped 36. Fedora 45 passed 1,367, failed the
  same three guideline cases, and skipped 16. These package updates are uncommitted;
  this run does not establish cross-platform or visual parity.
- In the isolated package candidate, analyzer fixes in presentation tests allow
  the Windows .NET 11 presentation test project to build without warnings.
  Focused arc conversion, window placement and panning tests pass; the folder
  expansion tests pass with five Unix-specific cases skipped on Windows. Fedora
  45 builds with mounted-worktree MinVer warnings and passes all 24 selected
  arc, folder-expansion, panning and placement cases. The Fedora full
  presentation suite completed with 20,009 passed, 18 failed and 127 skipped;
  Windows completed with 19,983 passed, 19 failed and 152 skipped. Both runs
  reported unobserved task exceptions that still need review. These full runs
  used an older validation checkout whose border test helper did not include a
  later main-branch correction, so the failure counts are historical and must
  not be treated as the current failure count. These focused results do not
  establish full-suite parity.
- Find-toolbar tests now capture and assert search-completion messages via the
  existing test hook rather than leaving native modal dialogs open. The ten
  focused cases pass on Windows and Fedora; the full-suite runs used the
  earlier test binaries and do not include this fix.
- The uncommitted package candidate also aligns the System.Xaml permissions
  assembly packaged for each framework with the centrally configured input.
  Seven SDK packaging-input checks pass on Windows and Fedora 45. A Windows
  two-framework package contains the configured 10.0.15 DLL in both library
  folders, verified by SHA-256. The separate WPF assembly-ownership migration
  and macOS verification remain open.
- A Windows .NET 10/11 comparison of the old and updated graphics package
  candidates exercised rendering, bitmap loading and text shaping. Its timings
  were noisy and do not establish a performance change; a reverse-order repeat
  reversed the .NET 11 guideline result. Separate traces show existing rendering
  and text allocations. Further controlled measurements and allocation work
  remain before the package update can be accepted.

## Work status of the remaining entries

The table above counts entries. An entry stays until it is complete and verified on Windows and macOS, so that count cannot fall while the Windows and macOS runs are outstanding. This section splits the entries of PresentationFramework, PresentationCore, WindowsBase, UIAutomationTypes and UIAutomationProvider by what is still to do. **Open code work** is the number that falls as code is written. When an entry's state changes, move its name between the lists below and recompute this table in the same commit.

| Assembly | Open code work | Needs a Windows or macOS host | Awaiting Windows/macOS verification only | Owner decision | Entries |
|---|---:|---:|---:|---:|---:|
| PresentationFramework | 16 | 10 | 33 | 2 | 61 |
| PresentationCore | 12 | 8 | 21 | 0 | 41 |
| WindowsBase | 0 | 7 | 0 | 0 | 7 |
| UIAutomationTypes | 0 | 0 | 1 | 0 | 1 |
| UIAutomationProvider | 1 | 0 | 0 | 0 | 1 |
| **Total** | **29** | **25** | **55** | **2** | **111** |

Open code items counted inside the open-code entries: 69 (classified from the entry text on 6 December 2026 and corrected on 7 December after rechecking the OpenFolderDialog member count and identifying the initial window-size issue; an entry lists several items, and a missing member count above zero counts as one). The count was recomputed on 10 December 2026 after the flow document, fixed document, interop, imaging, automation, Native AOT, text formatting, binding, signature and Wayland child window batches below, and checked again on 11 December 2026 after the fixed document text model, incremental repagination, performance and Native AOT batches (no item count changed). On 12 December 2026 `Floater` and `CommandConverter` left the open code work list, which took the count from 74 to 72. On 12 December 2026 `BlockUIContainer` moved to owner decision (the editor offset model; the code for the caret, the insertion positions and the keyboard selection is written and verified on Linux only) and `Table` to awaiting verification only (the cell range of a selection follows `BuildTableRange`), which took the count from 72 to 69 (`BlockUIContainer` 2 items, `Table` 1 item); On 13 December 2026 `BamlLocalizer` (1 item) moved to awaiting verification only (the converter records, `TypeInfoWithSerializer`, deferred content hoisting, system resource key identifiers and the owner type that cannot be loaded are coded; the markup extension compiler and the custom value encoders were already awaiting verification) and `RichTextBox` (3 items) moved to the entries that need a Windows or macOS host (the column resize drag and the paste into structures are coded and verified on Linux only; the OLE data object of Windows remains), which took the count from 69 to 65. `List` keeps its 3 items with updated text.

IME focus ownership now keeps a newer editor's input state when a composition-completion handler redirects focus, and clears a failed composition while preserving cleanup failures. Deterministic host tests cover focus restoration, transfers between hosts, subscription and selection state, and callback failures. Native IME reentry, native reset ordering, visual parity and macOS behavior remain unverified; the composition entries below remain open.

On 7 December 2026, the member-level inventory compared the current Windows and Fedora `PresentationFramework.dll` builds against the WPF 11.0.0 reference and reported zero differences for the assembly. The former claim that `OpenFolderDialog` had 10 missing members was stale. This comparison does not establish behavioral, native AOT, platform or visual parity.

The managed folder-selection state now retains new direct children when a native selection report also contains a known previous-folder selection. Focused tests cover notification order, entry edits, multiple children, ambiguous external paths and trailing separators on Windows and Fedora. Whether AppKit emits such a mixed report, and the resulting native behavior on macOS, remain unverified; the `OpenFolderDialog` entry remains open.

Unix folder-name expansion now avoids constructing an output buffer for names without percent tokens while preserving its cancellation checks. Focused tests ran against the framework assembly on Windows and Fedora 45; a source-linked Fedora Native AOT fixture also passed. Fedora .NET 10 and 11 benchmarks and separate traces cover the managed name-resolution path, not native panel behavior or full dialog AOT support.

The Cocoa dialog's process-wide folder-history cache retains idle states for successful clients. A source-linked TUnit probe with a substituted successful store retained 512 states after 512 distinct client IDs on Windows and Fedora 45. Bounding that cache must preserve concurrent read/write ordering and account for its last-observed-directory recovery when storage becomes unavailable; the persistent store also retains failed-write fallbacks. Native macOS and real-storage behavior were not exercised by this probe.

Persistent TUnit regression cases now exercise 512 clients against the actual managed history and store classes, including successful writes followed by an outage, failed writes and externally observed folders followed by an outage. The cache remains unbounded; these cases protect recovery behavior while a safe reclamation design is developed.

The current recovery contract requires retaining each client's last accepted or
observed value even if storage becomes completely unavailable. A fixed-size
in-memory cache cannot preserve that behavior for an unlimited number of
distinct clients without another available store; evicting entries would break
the existing outage tests. Separating idle values from active synchronization
state may reduce per-client overhead, but does not bound retained values. Any
such change still needs deterministic overlapping-operation tests and measured
allocation and timing evidence. This is an RPF recovery constraint, not a
verified WPF requirement.

On 7 December 2026, a strict Fedora 45 `net11.0` Native AOT publish of the working checkout based on `4fcf1f5d0`, using SDK 11.0.100 and ILCompiler 11.0.0, failed during native analysis. Its retained log contains 440 `IL3050` and 32 `IL2026` error lines, including generated enum registration and XAML reflection paths. No chooser executable was produced. The build reused managed artifacts and included unrelated working-tree changes; the counts are not a controlled comparison with earlier snapshots.

The Cocoa folder-name state rejects an existing regular file supplied as an initial or edited entry, including quoted names, while accepting an existing directory control. Four deterministic state tests passed on Windows and Fedora 45. Windows WPF 11 rejected initial and edited existing files with an invalid-folder warning and no FolderOk callback for both ValidateNames settings; the RPF Shell check covered edited files. Existing-directory controls were accepted with one callback. On Fedora 45 X11 and nested Weston Wayland, the real GTK chooser also showed a validation message without a callback for initial and edited existing files and accepted directory controls with one callback for both settings. Input was injected or programmatic; native Cocoa, physical input and visual parity remain unverified for this case, and broader ValidateNames behavior remains open.

Managed .NET 11 tests now cover an enum converter provider installed before RPF registration and an instance provider installed afterward. Both providers receive typed registration and their converters remain visible on Windows and Fedora 45. This does not establish strict Native AOT enum support; the folder-dialog publish still fails analysis.

GTK custom-place display order remains open: the public shortcut list preserves insertion order, but asynchronous sidebar updates can display a different order. GTK does not expose its existing sidebar comparator for wrapping, so an ordering policy that delegates to that comparator is not a production adapter. Any replacement must preserve native rows, bookmarks and rebuild behavior, identify application-owned rows without relying only on matching paths, and verify accessibility and visual order. The WPF 11 observation covers literal folders, not mixed known-folder places.

### Open code work (29 entries)

- `Microsoft.Win32.OpenFolderDialog` (15): strict AOT publish fails; GTK setters sync; GTK Return on a typed child folder has an uncommitted X11 and nested Wayland navigation candidate, with other input forms and physical input unverified; public custom-place processing during dispatcher shutdown has one WPF comparison but other shutdown and owner cases remain; ValidateNames, recent history, nav tree, Wayland parenting w/o xdg-foreign
- `System.Windows.Window`: Windows initial outer sizing has bounded native coverage; Wayland compositor sizing, non-normal states, DPI changes, other constraints, native macOS behavior, DWM backdrop and system menu remain open. See [initial window-size evidence](window-initial-size.md).
- `System.Windows.ColorConvertedBitmapExtension` (1): Still open: strict Native AOT (TLS configs unverified)
- `System.Windows.DragDrop` (3): Not implemented and not verifiable: Color/BinaryFormatter payloads, JSON data read as `object` without a resolver, media other than global memory in `SetData`. The WPF 11 source available for comparison only forwards its NRBF serialization to System.Private.Windows.Core (no Color entry at the WPF level; BinaryFormatter only through an unsupported opt-in package and two switches) and the Core code of IComDataObject.SetData was not available, so whether WPF 11 supports these three cases cannot be decided from source; see docs/clipboard-formats.md
- `System.Windows.SystemParameters` (2): KDE DesktopIcons approximates SM_CXICON; frame/scroll/caption metrics stay constant (ambiguous: no desktop source)
- `System.Windows.Controls.RichTextBox` (4): open code: the caret has no LogicalDirection of its own, Delete and Backspace across a BlockUIContainer boundary are not special-cased and TextRange.Text = "" does not remove a LineBreak; OLE data object (Windows) and `SetDataAsJson` values across processes (they stay in the process); the drag of the border between two columns of a table (cursor, drag line, undo and redo as one unit) and the paste of ranges with one end inside a floater or figure, of ranges whose ends are in different parents and of formatted text into documents with lists, tables and sections are implemented and tested on Linux only (awaiting verification: Windows and macOS runs, no comparison with the output of WPF). Floaters in HTML and RTF are no WPF behavior (WPF has no HTML clipboard format; its RTF writer and reader know no floater or figure), so they are no open item; the HTML reader and writer are RPF additions
- `System.Windows.Controls.SpellCheck` (3): Hunspell SYLLABLENUM, MAXCPDSUGS and compound word suggestions (no Hunspell sources to port from); COM retry not ported
- `System.Windows.Documents.Figure` (1): Awaiting verification (only run on Linux): a figure on a page with several columns is a page level obstacle and the text of the columns it reaches into flows around it; open: figure parts with no room beside them (WrapDirection None or less than 20 pixels of room: the part in a later column overlaps the text, which starts at the top of the column), a figure whose own width leaves no room beside it (its anchor line moves to the next column and the figure is not reached back into), hit testing and selection on the part of a figure over a neighbouring column, a figure is not split across pages
- `System.Windows.Documents.FixedDocument` (1): Own model not FixedTextRange over ITextContainer. Steps 1 to 3 of the text model port are done (awaiting verification: managed code run on Linux only; `FixedTextOmTests`, `DocumentSequenceTextOmTests`): the page text is in the WPF flow order (FixedFlowMap, FlowNode, FixedPageStructure, FixedLineResult, FixedTextBuilder, FixedSomElement; flow nodes are Start/Run/Object/End per flow element, per inline Run, Hyperlink and InlineUIContainer scope and per text run, virtual until a page is read; consecutive text runs of one flow element with the same rich properties are one Run node with one FixedSomElement place for each text run, as WPF's FlowModelBuilder joins them), and FixedTextContainer is an internal ITextContainer with the FixedElement tree, FlowPosition and FixedTextPointer (GetPointerContext, GetElementType, GetAdjacentElement, MoveToNextContextPosition, MoveToElementEdge, GetTextInRun, offsets), the fixed to flow mapping (FixedPosition, FixedTextBuilder.CreateFlowPosition, GetFixedNodesForFlowRange, FixedFlowMap.MappingGetFixedSomElement), FixedPageStructure.FindSnapToLine with line layout boxes, and FixedTextView/FixedTextContainerView as ITextView (TextSegments, GetTextPositionFromPoint, GetRectangles, IsAtCaretUnitBoundary, GetNextCaretUnitPosition, GetLineRange, GetPositionAtNextLine); StaticTextPointer and the static members of ITextContainer and ITextPointer exist, and GetAdjacentElement sizes the picture of an image from the FixedSomImage rectangle. Step 4 is done for the model: FixedTextRange is two frozen ITextPointer positions of the container, and the selection, its anchor and active end, find, annotation anchors and the fixed selection processor, rich copy, the UI Automation text pattern ranges and the viewer hold and exchange ITextPointer positions (the places a range stands for, FixedTextPosition and FixedTextSpan, stay an internal layer under the measuring and geometry); TextSchema and TextPointerBase are ported (IsAtInsertionPosition, MoveToInsertionPosition, GetInsertionPosition, GetFormatNormalizedPosition, MoveToNextInsertionPosition and GetNextInsertionPosition of ITextPointer follow TextPointerBase for the fixed, sequence and null pointers, and FixedTextView uses them where WPF does). Still open: the viewer, the selection, find and automation of a FixedDocumentSequence still use the single FixedTextContainer and not the DocumentSequenceTextContainer; the word, line and paragraph ranges, highlights, search and carets are computed over places and not over ITextPointer moves and ITextView calls; FixedSOMPageConstructor/FixedDSBuilder driving a FlowModelBuilder (RPF builds the same structure through FixedTextFlow; nothing public observes the difference); GetBackspaceCaretUnitPosition (WPF throws NotImplementedException, which the analyzer rule SST2485 forbids and no rule may be suppressed, so RPF throws NotSupportedException) (awaiting verification: managed code run on Linux only; FixedTextRangeTests, FixedTextInsertionPositionTests and the existing Fixed*, Annotation*, DocumentSequence*, DocumentViewer*, Rich* tests)
- `System.Windows.Documents.FixedDocumentSequence` (1): shares the FixedDocument open model items; DocumentSequenceTextContainer, DocumentSequenceTextPointer, DocumentSequenceTextView, ChildDocumentBlock and NullTextContainer are ported and have the insertion positions of TextPointerBase (a next insertion position crosses from one document into the next), but the viewer, the selection, find and automation still use the single FixedTextContainer and the one FixedFlowMap of a sequence, with pages numbered across its documents (awaiting verification: managed code run on Linux only)
- `System.Windows.Documents.FixedPage` (2): FixedPageStructure, FixedFlowMap, FlowNode, FixedLineResult, the FixedElement tree, FlowPosition, FixedTextPointer, the fixed to flow mapping and FindSnapToLine are ported over an internal ITextContainer (see FixedDocument; awaiting verification: managed code run on Linux only); open: the PTS-based FixedSOMPageConstructor and the items listed for FixedDocument
- `System.Windows.Documents.FlowDocument` (2): Incremental repagination is done (awaiting verification: only run on Linux; after an edit the paginator compares the new copy of the document with the copy of the last pagination block by block, continues the layout from the checkpoint before the first changed top level block and resumes the cut into columns from the first column that read a changed unit; the pages are those of a full pagination, compared after random edits in FlowIncrementalPaginationTests); open: the longest stall of a background slice is not bounded (one paragraph or table, layout copy, final column cut); the incremental path falls back to a full pagination for documents with figures, BlockUIContainer or InlineUIContainer, with a page context with hints, and after a change of page size, columns, padding, measurer or scale, rebuilds the pagination model for the whole layout, lays out a very large top level block again after any edit inside it, and PagesChanged still reports every page as changed
- `System.Windows.Documents.FrameworkRichTextComposition` (1): Windows TSF text store (TextStore), X11 input methods, TSF reconversion and display attribute providers not written; all 4 members work from the portable composition events
- `System.Windows.Documents.FrameworkTextComposition` (1): Windows TSF text store (TextStore), X11 input methods, TSF reconversion and display attribute providers not written; all 5 members work from the portable composition events
- `System.Windows.Documents.List` (3): marker baseline alignment with the first text line, the Wingdings glyph width of symbol markers, and the list model positions of empty list items and empty lists need the native text engine and font metrics (needs native text engine output; the list editing commands and their layout anchoring are implemented, see the entry below, awaiting verification: only run on Linux)
- `System.Windows.Interop.HwndHost` (1): Open: layered child windows (Windows only). Wayland child focus/enabled state is tracked by the toplevel (FocusChild/ChildHasFocus/SetChildEnabled; scripted compositor only)
- `System.Windows.Input.InputMethod` (1): Wayland reads back the open state only (done after enable = open; disable/reset/leave = closed; approximation, scripted compositor only); conversion and sentence modes cannot be read back (no protocol state); text services that are not IME layouts show no dialog (Windows and macOS read-back and dialogs awaiting verification)
- `System.Windows.Interop.HwndSource` (3): Wayland child source has show/hide alone, reattach to another parent, keyboard focus handed from the toplevel (keys, repeat, text-input redirect) and popups through the carrying toplevel (scripted compositor only); open: macOS NSWindow not NSView; the platform window of a source does not read text-input notifications, so composition in a Wayland child source is not delivered; GPU-committed buffers are not kept across hide/show
- `System.Windows.Media.Fonts` (1): family/face names ordered by RPF rule
- `System.Windows.Media.FormattedText` (2): Single-style text drawn as one text command with renderer layout; fixed-advance measurer keeps own layout
- `System.Windows.Media.GlyphRun` (2): Curve normalization approximate; sideways oblique and bold outline are RPF rules
- `System.Windows.Media.GlyphRunDrawing` (1): Rendering does not match WPF hinted text rasterization
- `System.Windows.Media.GlyphTypeface` (5): unrounded instance values unused by ComputeSubset and instance italic; CFF2 LSB from charstring; composite bounds of an instance; infinite size throws; cvar no effect
- `System.Windows.Media.Imaging.BitmapDecoder` (6): Still open: WMP decoding, preview and palette (no JPEG XR specification); format-specific decoders; URI schemes; codec information beyond the built-in values; HTTP cache; other compression
- `System.Windows.Media.Imaging.BitmapImage` (1): WMP decode (no JPEG XR codec)
- `System.Windows.Media.Imaging.WmpBitmapEncoder` (1): Save throws NotSupportedException: no JPEG XR encoder
- `System.Windows.Media.TextFormatting.IndexedGlyphRun` (1): the native character classification table (MILGetClassificationTables, no source) is inferred: complex = U+0300..U+036F, U+0590 and up outside the fast text and ideograph ranges, surrogates; a fallback-face run is not told apart
- `System.Windows.Media.TextFormatting.TextFormatter` (2): Not reproduced: native min-width algorithm; total-fit emergency letter expansion
- `System.Windows.Automation.Provider.AutomationInteropProvider` (1): Open: the text and item container patterns of native providers are not wrapped (their members pass a variant or a native text range by value)

### Needs a Windows or macOS host (25 entries)

- `System.Windows.Application`: macOS delegate not compiled/run, Windows WM_QUERYENDSESSION path not run; Linux only against fakes
- `System.Windows.MessageBox`: macOS NSAlert not compiled or run; RTL button/icon mirroring would be macOS code
- `System.Windows.SystemFonts`: Windows and macOS font sources compiled, mapping tested, not run there
- `System.Windows.Controls.InkPresenter`: Windows high-contrast palette notification not run on Windows
- `System.Windows.Controls.PrintDialog`: PrintDlgExW and NSPrintPanel backends compiled, tested via fakes, never run on Windows/macOS
- `System.Windows.Controls.Primitives.Popup`: Windows/macOS monitor and cursor lookups and Windows capture path compiled, not run
- `System.Windows.Interop.ActiveXHost`: OLE container only run against fake; needs real ActiveX on Windows
- `System.Windows.Shell.JumpList`: ICustomDestinationList and macOS dock menu compiled, never run (Linux lacks categories by platform)
- `System.Windows.Shell.TaskbarItemInfo`: ITaskbarList3 and macOS dock tile compiled, never run
- `System.Windows.Shell.WindowChrome`: DWM/WM_NC* paths never run on Windows; "no effect" on macOS/Wayland is platform-imposed
- `System.Windows.Input.Stylus`: WM_TABLET_QUERYSYSTEMGESTURESTATUS answer compiled, not run on Windows
- `System.Windows.Input.InputLanguageManager`: Windows layout APIs not run; macOS TIS backend never run on a Mac
- `System.Windows.Interop.CursorInteropHelper`: macOS reader not compiled; HCURSOR path and compositor run open
- `System.Windows.Interop.D3DImage`: D3D9 code compiles only for Windows, not run; CPU-copy deviation needs Windows GPU path
- `System.Windows.Interop.HwndTarget`: WM_DPICHANGED/composition target run only against fake; not run on Windows/macOS
- `System.Windows.Interop.Imaging`: HBITMAP/HICON paths need Windows run and WIC comparison
- `System.Windows.Interop.InteropBitmap`: needs Windows run with a real section
- `System.Windows.Media.Imaging.ColorConvertedBitmap`: Windows system colour manager path not run; WIC comparison pending
- `System.IO.Packaging.EncryptedPackageEnvelope`: Windows msdrm.dll run and file-share semantics on Windows, macOS compile pending
- `System.IO.Packaging.RightsManagementInformation`: Windows msdrm run, WPF-written files, macOS compile pending
- `System.Security.RightsManagement.CryptoProvider`: Windows msdrm run
- `System.Security.RightsManagement.PublishLicense`: Windows msdrm run
- `System.Security.RightsManagement.SecureEnvironment`: Windows msdrm run
- `System.Security.RightsManagement.UnsignedPublishLicense`: Windows msdrm run
- `System.Security.RightsManagement.UseLicense`: Windows msdrm run

### Awaiting Windows/macOS verification only (55 entries)

- `System.Windows.Media.Imaging.CachedBitmap`
- `System.Windows.Documents.DocumentReference`
- `System.Windows.Documents.PageContent`
- `System.Windows.Annotations.AnnotationDocumentPaginator`
- `System.Windows.Annotations.AnnotationHelper`
- `System.Windows.Annotations.AnnotationResource`
- `System.Windows.Annotations.AnnotationService`
- `System.Windows.Annotations.Annotation`
- `System.Windows.Annotations.ContentLocatorGroup`
- `System.Windows.Annotations.ContentLocatorPart`
- `System.Windows.Annotations.ContentLocator`
- `System.Windows.Annotations.TextAnchor`
- `System.Windows.Annotations.Storage.XmlStreamStore`
- `System.Windows.Automation.Peers.DataGridAutomationPeer`
- `System.Windows.Automation.Peers.DocumentAutomationPeer`
- `System.Windows.Automation.Peers.DocumentViewerAutomationPeer`
- `System.Windows.Automation.Peers.GroupItemAutomationPeer`
- `System.Windows.Automation.Peers.PasswordBoxAutomationPeer`
- `System.Windows.Controls.InkCanvas`: Windows Tablet PC recognizer and native clipboard comparison, plus macOS runtime verification
- `System.Windows.Controls.GridViewColumnHeader`: Windows and macOS execution (the floating header of a column reorder is built with Activator while reflection discovery is on and from RPF.GridViewColumnHeaderTypeRegistry otherwise; no Native AOT application was run)
- `System.Windows.Controls.DataGrid`: Windows and macOS comparison (column move and hide keep the realized cells and an edit in progress; NewItemMargin compared with the pixel offset of the first row)
- `System.Windows.Controls.PasswordBox`
- `System.Windows.Controls.StickyNoteControl`
- `System.Windows.Controls.TextBox`
- `System.Windows.Data.BindingOperations`
- `System.Windows.Data.MultiBinding`: Windows and macOS comparison (the children are BindingExpression instances; a child costs about 460 B and attaching 8 or 32 children is 8 to 10 percent slower than with the former child type, Linux)
- `System.Windows.Documents.Block`
- `System.Windows.Documents.ListItem`
- `System.Windows.Documents.Paragraph`
- `System.Windows.Documents.TableCell`
- `System.Windows.Documents.Table`: Windows and macOS comparison (the cell range of a selection is built as WPF `TextRangeEditTables.BuildTableRange`; no comparison with output of real WPF; the cross-table expansion and the anchor direction of a `TextSelection` stay open)
- `System.Windows.Markup.Localizer.BamlLocalizer` (0): no open code work; awaiting verification: a changed extension is compiled as WPF's BamlWriter compiles it: MS.Internal.Globalization.BamlMarkupExtensionScanner (MarkupExtensionParser tokenizer and the escape handling), BamlMarkupExtensionCompiler (IsMarkupExtensionAttribute, CompileAttribute, constructor arguments, named properties, nested extensions, the XamlTypeMapper lookups of types, members and static members) and BamlExtensionEmitter (the records of BamlRecordWriter: PropertyComplexStart, ElementStart, ConstructorParametersStart/Text/End, Property, PropertyCustom, PropertyWithConverter, PropertyTypeReference, PropertyWithExtension, ElementEnd, PropertyComplexEnd) write the records with the ordering of WPF and WPF's error messages for text it refuses; the properties of a compiled extension and a changed plain property are written as PropertyWithConverter with the converter that WPF's BamlMapTable chooses (MS.Internal.Globalization.BamlConverterResolver with the generated tables of BamlKnownConverters: the converter of the known property, the TypeConverterAttribute of the member for an assembly that is not a framework assembly, the converter of the known type, the TypeConverterAttribute of the type, then the core types and enumerations), a converter that is not known is declared in the map table as a type, types that WPF gives a serializer are declared with TypeInfoWithSerializer and a type that is not public carries WPF's internal flag (BamlMapTable.EnsureType), {x:Static} of a system resource key and {StaticResource} or {DynamicResource} of one are written with the negative SystemResourceKeyID of WPF (BamlSystemResourceKeys.GetBamlId), an owner type that cannot be loaded makes a changed extension fail as in WPF (ArgumentException when its assembly cannot be loaded, NullReferenceException for an extension that is not one of the four optimized ones when the assembly does not define the type), and the static resources of a changed value in deferred content (the values of a ResourceDictionary) are written in the header of their key (MS.Internal.Globalization.BamlDeferredContent: OptimizedStaticResource records after the key, PropertyWithStaticResourceId numbered in the order of use, the map table records of new strings and types before the keys, key offsets and the size of the deferred content recomputed by BamlRecordWriter.PatchOffsets; DynamicResource is not moved, as in WPF); a changed custom value (boolean, enumeration, brush, dependency property, point, 3D point, 3D vector and integer collections, path data) is compiled to the PropertyCustom record of WPF's BamlWriter by MS.Internal.Globalization.BamlCustomPropertyWriter with the encoders MS.Internal.Media.BamlBinaryEncoder, BamlGeometryWriter and BamlPathMiniLanguageParser (tested on Linux with hand computed record lists from the WPF 11 sources, the refusal messages of WPF and a read and write again through the localizer's own BAML reader; no BAML that the Microsoft SDK compiled holds a changed extension, a changed custom value or a changed value in deferred content, so there is no byte comparison with WPF output and the records were not read with Baml2006Reader), the binary decoders of the five other PropertyCustom serializers are ported as MS.Internal.Media.BamlBinaryValues and shared with Baml2006Reader, and the Assembly.Load, XmlnsDefinitionAttribute, ContentPropertyAttribute, TypeConverterAttribute and MarkupExtensionBracketCharactersAttribute reads run only while reflection discovery is on, with registered-only lookup (XamlSchemaTypeRegistry.RegisterXmlnsAttributes, RuntimeTypeRegistry.RegisterTypeName, the registered XAML schema) otherwise; documented differences: the complex form of a static resource in deferred content (StaticResourceStart/StaticResourceEnd) and TextWithId in a resource section are not written, resource numbers of an unchanged dictionary are kept and only a changed value is renumbered, and a changed plain text on an owner type that cannot be loaded is written without a converter where WPF fails; tested on Linux only, no Native AOT publish and no comparison with the output of WPF 11
- `System.Windows.Media.Media3D.Viewport2DVisual3D`
- `System.Windows.Automation.Peers.UIElementAutomationPeer`
- `System.Windows.Media.FontFamily`
- `System.Windows.Media.FontFamilyMapCollection`
- `System.Windows.Media.MediaClock`
- `System.Windows.Media.MediaPlayer`
- `System.Windows.Media.RenderOptions`
- `System.Windows.Media.Typeface`
- `System.Windows.Media.Effects.PixelShader`
- `System.Windows.Media.Effects.BlurEffect`
- `System.Windows.Media.Effects.DropShadowEffect`
- `System.Windows.Media.Effects.ShaderEffect`
- `System.Windows.Media.Imaging.BitmapFrame`
- `System.Windows.Media.Imaging.BitmapMetadata`: TIFF thumbnail directory choice (WIC query /ifd/thumb) not compared with WIC on Windows
- `System.Windows.Media.Imaging.FormatConvertedBitmap`
- `System.Windows.Media.Imaging.InPlaceBitmapMetadataWriter`
- `System.Windows.Media.Imaging.LateBoundBitmapDecoder`
- `System.Windows.Media.Media3D.GeneralTransform3DTo2D`
- `System.Windows.Media.TextFormatting.TextLine`
- `System.Windows.Media.TextFormatting.TextLineBreak`
- `System.Windows.Media.TextFormatting.TextRunCache`
- `System.Windows.Automation.ControlType`
- `System.Windows.Input.CommandConverter` (2): Awaiting verification (Linux only): the strict Native AOT publish of `validation/CommandConverterAot` (net10.0 and net11.0, `IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors`) has no warning or error, and its 8 cases pass in the published executable with every reflection fallback off: standard commands, the public `Slider` and `ScrollBar` commands, custom owners of the application that the generator registers without code (a public class with a field and a property, an internal static class with an `ICommand` property), refusal of an unregistered owner, a missing member and an unknown name, and the same literals through `XamlReader.Parse` (`KeyBinding.Command`, with `local:` mapped by `XmlnsDefinition`); the XAML cases register `XamlSchemaMemberRegistry` for `KeyBinding` and `XamlCollectionSchemaRegistry` for `string` by hand (runtime XAML loading of framework types is not generated). The earlier linker errors no longer occur; the failure that remained was `XamlSchemaTypeRegistry.BuildManifest` refusing a namespace manifest because Native AOT returns an empty `Type.Namespace` for a type nested in a nested type, which made `Slider` and every other type of such a namespace unresolvable from XAML (fixed: the namespace is read from the outermost declaring type; managed test `ManifestListsTypesNestedInNestedTypes`). Owners in referenced assemblies without the generator and `clr-namespace:` URIs without a registered manifest still need explicit registration; not verified on Windows or macOS and not compared with the output of WPF 11

### Owner decision (2 entries)

- `System.Windows.Documents.Floater` (1): side of text around a centered floater (decision: WPF requests wrap around both sides or none, `fskwrBoth` or `fskwrNone`, and never the larger side; the engine that picks the side is not in the sources); the pieces of a floater that continues in the next column are formatted per column and verified on Linux only, not compared with WPF output
- `System.Windows.Documents.BlockUIContainer` (2): Awaiting verification (only run on Linux; `TextRange.Text` writes a space for the object and a paragraph break after it, as `TextRangeBase.GetTextInternal` does; the positions of `TextPointer` count three symbols (start, object, end) and the two positions inside the container (in front of and behind the object) are insertion positions, so the caret moves onto the container and Shift+Right or Shift+Left selects it as an embedded object); open (decision): the editor text offsets of `RichTextBox` (the UTF-16 projection) count the object as one position and the start and end of the container as none, as they count the structure of tables and lists, so the caret behind the object and the caret at the start of the next block share one editor offset (WPF has two text positions there)

The rows below `System.Xaml` and the sections from `UIAutomationTypes.dll` onward come from a member-level comparison with the WPF 11.0.0 reference assemblies on 11 November 2026. It covers nested and forwarded types, kind, base type, public interfaces and public and protected members. To repeat it, build the RPF assemblies and run `dotnet run --project tools/MissingApiInventory -- --members <rpfDir> <wpfRefDir> <fxRefDir> [assembly.dll ...]`, where the reference directories are the `ref/net11.0` folders of `Microsoft.WindowsDesktop.App.Ref` and `Microsoft.NETCore.App.Ref` 11.0.0. The first four rows still count only missing top-level types; their declared-shape differences are listed in their own section.

The parity target is WPF 11.0.0. The entries and totals below were generated from WPF 10.0.13 reference assemblies and retained for incomplete implementations; they have not yet been fully rebaselined against WPF 11.0.0. Member gaps on other types RPF already defines are not listed here. Entries remain until implementation and platform verification are complete; a partially implemented entry is marked below.

A bounded comparison found no public top-level type-name changes in these four assemblies between WPF 10.0.13 and 11.0.0. It does not cover the full metadata or behavior needed for parity; see [the baseline observations](../validation/COHORTS.md).

WPF 11 reference assemblies use binary version `11.0.0.0`, but RPF's WPF assembly identity is still `10.0.0.0`. Forwarders and the pinned `System.Windows.Extensions` runtime ownership also require a coordinated migration before WPF 11 binary compatibility can be claimed. A [bounded servicing audit](../validation/COHORTS.md) compares original signed 10.0.13 and 11.0.0 inputs; it does not establish package closure or approve changing the pinned owner. The two owner projects restore the reviewed 10.0.13 input automatically, while other projects retain the 11.0.0 central version.

## PresentationFramework.dll

The folder-lab probe's initial checks were extracted to fix CA1505 and its
constant environment-name array was cached to fix CA1861; the
existing cancellation scenarios passed on Fedora X11 and headless Wayland
using a cached framework cohort. This test-infrastructure refactor does not
close the `OpenFolderDialog` implementation or visual-parity work.

When an input-suppressed popup is the focused recipient, the built-in host discards
composition input instead of redirecting it to the owner. Native input-method mode
notifications still update the dispatcher state during suppression, consistent with
[WPF 11's current-state getter](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputMethod.cs#L477).
Fake-native Windows and Fedora tests cover both host
leases and delivery after release; physical input, native macOS behavior, in-flight
composition, queued input and custom-host input modality remain open.
The measured route and its performance limits are documented in the
[modal text-input benchmark](../benchmarks/RPF.ModalTextInput.Benchmarks/README.md).

If `TextBox` or `RichTextBox` loses keyboard focus inside its composition start or
update callback, RPF now finishes the pending composition after that callback and
resets the native input method. [WPF 11 requests completion on focus loss](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditor.cs#L1566-L1596).
Windows and Fedora fake-host tests cover focus moving away and back, handled and
mutating callbacks, and callback failures. Physical IME interaction, native macOS,
and exact WPF ordering and results in these reentrant cases remain unverified.

WPF 11 raises `ArgumentException` for a custom place consisting of `.`
followed by NUL, with or without trailing text. The shared resolver now checks
that native-string prefix before filesystem resolution, while retaining
known-folder precedence. This observation does not complete the remaining
folder-dialog behavior, appearance or platform verification.

A bounded native configuration check found that WPF 11 on Windows and the
working-tree GTK shortcut installer on Fedora accept the same existing custom
folder twice. It does not establish whether the visible duplicate rows match;
the broader custom-place ordering and appearance work remains open. See the
[validation catalog](../validation/COHORTS.md).

For a literal `.` custom place, a Windows WPF 11.0.0 fake-COM observation
raises `ArgumentException` (0x80070057) before adding later places. Focused
source-linked tests for that case passed on Windows and Fedora 45, and the
working-tree GTK dialog was exercised on Fedora X11 and Wayland. This is a
bounded observation; the `OpenFolderDialog` entry remains open, and macOS and
visual parity have not been verified by these checks.

The GTK custom-place preflight checks chooser lifetime before reading a caller's
collection count and checks again after that callback, so a closed chooser does
not start enumeration. Focused source-linked cancellation tests passed on Windows
and Fedora 45; the Fedora Native AOT fixture also passed. Native chooser timing,
visual parity, and macOS remain unverified.

A bounded review of the installed WPF 11.0.0 GA reference metadata found the
declared public and protected `OpenFolderDialog` signatures and exposed base-class
signatures represented in the current RPF source. This is not a complete binary
metadata comparison or behavioral parity result; the entry remains open.

For an unpaired-surrogate custom-place path followed by a valid directory, a
Windows WPF 11 configuration oracle skips the unresolved place and configures
the valid one. The GTK folder-place probe and the shared platform folder preflight
now skip names that cannot be encoded as Unix UTF-8 while retaining unrelated
resolver and filesystem failures. Focused managed tests pass on Fedora and
Windows; native chooser and macOS behavior remain unverified. See [the
custom-place evidence](../validation/FileDialogs/MixedCustomPlaces.md).

The tested Windows Shell resolves a bare custom-place name from the desktop,
even when the working directory contains an identically named folder. GTK and
the shared platform resolver now handle this bounded case and the tested dot
prefixes; managed GTK probes passed on Fedora and Windows, and shared resolver
tests passed on Fedora and Windows, with Unix-only skips on Windows. Native GTK,
macOS panel and broader Shell path syntax remain unverified. See the same
evidence for the test and coverage limits, including a test-output sharing issue.
The separately tested two-component `parent\child` and `parent/child` Shell
forms now have bounded GTK and shared-resolver handling, with focused managed
tests passing on Windows and Fedora. Other relative forms and the native panels
remain open; the [custom-place evidence](../validation/FileDialogs/MixedCustomPlaces.md)
records the limits.
The bounded handling also covers the tested deeper ordinary paths and embedded
parent components. Focused managed tests passed on Windows and Fedora, but the
native panels and remaining Shell grammar are still unverified.
The tested mixed and repeated separators and embedded dot components now have
bounded handling as well. The WPF and RPF Windows configuration oracles passed
19 isolated cases each; shared resolver tests passed on Fedora and Windows with
Unix-only skips. Native panels and other path spellings remain unverified.
The tested one- and two-component trailing-separator forms also have bounded
GTK and shared-resolver handling. WPF 11 and RPF Windows fake-COM configuration
oracles each passed eight cases, and focused managed tests passed on Fedora and
Windows with Unix-only skips. Native panels and other trailing syntax remain open.
The trailing classifier now also handles deeper paths and the tested mixed and
repeated endings. WPF 11 and RPF Windows fake-COM oracles each passed 20 tests
covering 40 configurations; focused managed tests passed on Fedora and Windows
with Unix-only skips. Native panel and broader path-grammar parity remain open.
Leading-parent custom places now fail before filesystem resolution for the
tested forms, as observed in 25 paired WPF 11 and RPF Windows fake-COM cases.
Focused shared and GTK managed tests passed on Fedora and Windows with Unix-only
skips; native panels and visual parity remain unverified.

A [WPF 11 Windows oracle](../validation/COHORTS.md) records repeated activation messages and canceled and accepted session-ending queries sent to the application parking HWND. RPF passes direct-message tests for deferred shutdown, retaining the first exit code, updating the process exit code, late window presentation and shutdown requested reentrantly by a canceling handler, plus a posted-activation test with no presentation windows on Windows. A nested dispatcher-frame comparison verifies that later queued work remains pending as the frame unwinds and is aborted when the outer application run exits. Focused tests cover callback exception routing and clearing an externally destroyed owner. Native broadcasts, real OS session termination, callback failures in native modal loops, cross-thread shutdown admission, and broader application lifecycle parity remain unverified.

For `OpenFolderDialog`, Windows WPF 11 expands percent-delimited environment variables in submitted single folder names, including quoted and untouched initial names. RPF's Unix entry resolution follows that behavior while keeping native selections literal; Fedora 45 GTK tests cover defined and unknown variables and a literal-name collision on X11 and headless Wayland. Managed name-state tests do not establish native Cocoa behavior, and macOS remains unverified. This is partial behavior, not completion of the inventory entry.

The macOS panel has a work-in-progress setting to allow native folder creation.
The `net11.0-macos` platform target compiles, but the native panel and the WPF
New Folder interaction still require runtime comparison and a behavioral test.

Full Wayland seat removal needs further lifecycle work. [GTK 3.24](https://github.com/GNOME/gtk/blob/gtk-3-24/gdk/gdkdisplay.c)
emits `GdkDisplay::seat-removed` before dropping the display's seat reference; keyboard `device-removed` can instead
occur during [seat finalization](https://github.com/GNOME/gtk/blob/gtk-3-24/gdk/wayland/gdkdevice-wayland.c). The startup
guard currently observes the latter, and its retained references may delay finalization and keyboard-repeat cleanup.
GTK event copies can contain a borrowed seat pointer, so retaining the seat until chooser closure or releasing it at
an idle callback are not yet verified safe solutions. A [Fedora Weston RDP test](../validation/FileDialogs/WaylandSeatRemoval/README.md)
now reproduces real seat-global removal and replacement: GTK 3.24.52 reports removal but does not bind the replacement
seat and logs invalid-seat criticals; focused file and folder chooser tests fail. Queued keys, repeat cancellation,
production same-display replacement-seat input and callback reentrancy remain unverified.
An isolated upstream GTK 3.24.52 build that processes pending global closures after late registry announcements passed
one run each of the unchanged same-display file and folder tests; stock Fedora GTK still failed both controls. The private
build differs from Fedora's package and is diagnostic only; closure reentrancy, removed globals and repeat behavior remain
unverified, and no production recovery is included.
An unmodified same-source, same-options GTK control also failed the folder test. A fatal-critical run with the modified
build aborted on GTK's no-seat pointer lookup during removal, so a successful reconnection alone is insufficient.
With additional diagnostic-only guards for GTK tooltip seat/pointer lookups and its existing fallback keymap, one run of
each test passed with fatal criticals enabled. Tooltip queries may be dropped, and keyboard behavior, reentrancy and
stale globals remain unverified; this is not a production recovery.
An opt-in same-display input probe reported the replacement default seat but timed out without a Wayland keyboard enter
or F8 event despite 40 submissions to the isolated RDP client; GTK also logged invalid-object criticals during cleanup.
The cleanup stack reached GTK's key-hash keymap signal disconnection; a private ownership experiment avoided that critical
in two strict timeout runs. The chooser still received no F8, and input focus and delivery remain unresolved.
In a keyboard-only control, FreeRDP and Weston logged all 39 submitted key press/release pairs while connected, but the
Wayland client received no replacement-keyboard enter or key event. Later folder and file runs with the private GTK build
and fatal criticals enabled clicked a verified empty list and received replacement keyboard enter and F8; stock GTK still
failed before `seat-added`. Those runs verified a diagnostic path but did not exercise held-key and repeat behavior.
Subsequent opt-in held-F8 file and folder runs with diagnostic GTK observed original-seat repeats, quiet intervals
before and after replacement focus, and fresh replacement-seat input. The stock GTK folder run still failed before
replacement `seat-added`. Finite observation windows do not prove all repeat timers stop, and Return acceptance,
physical hotplug and production recovery remain unverified.
An opt-in folder held-Return run with diagnostic GTK also passed after verifying
no child held focus during blocked startup and submitting one fresh Return after
reconnection and startup completion. It returned the expected backend folder;
the stock GTK control still failed before `seat-added`. This synthetic-input
experiment does not establish public WPF behavior or physical-device parity.
An isolated Weston multi-seat probe retained one registered GTK seat while a
second was removed and a third added with the diagnostic GTK build. Stock GTK
announced the second global on the wire but did not emit `seat-added`. This
observer retains seat references and does not verify finalization, repeat
cancellation or callback reentrancy. A further diagnostic run observed an F8
press and release on the surviving seat at each lifecycle stage; stock GTK still
failed before the second callback. See the [multi-seat notes](../validation/FileDialogs/WaylandSeatRemoval/README-multiseat.md).
An isolated Fedora experiment delivered one F8 key through FreeRDP to remapped
file and folder choosers on a fresh display, including selected-file cases;
folder and restored two-file selections also matched after F8. GTK criticals, owner behavior and production recovery
remain unverified or unresolved.
In a Fedora fatal-critical trace, the first critical originated in GTK's tooltip idle query calling
`gdk_seat_get_pointer` without a valid default seat. A separate GTK display opened after reconnection bound the new
seat, and a minimal window remapped to that display. In an opt-in chooser experiment, direct remapping lost the
current folder; explicitly restoring it passed multiple file-dialog runs with no selected items and one folder-dialog run
with its root selection, while GTK still logged criticals. Two later Fedora runs retained one selected file after the
same experimental remap and folder restoration. In two further Fedora runs, an opt-in test with two selected files
retained only one after remapping and folder restoration; its preservation assertion fails. Exact multiselection restoration,
input, owner relationships, display lifetime and other GTK users must be resolved before this can be used as recovery.
An opt-in test-only selection restoration preserved two selected files while excluding a third in two Fedora runs, but
temporarily selects other visible files; notification, loading, filter and reentrancy behavior remain unverified.
An alternative experiment requested missing files individually and waited for each selection; GTK dropped the first
file when selecting the second, so that approach also fails to restore the subset.

GTK startup key tracking also quarantines a Wayland seat after keyboard removal until a current keyboard's genuine
focus entry, including when removal precedes delivery of queued key events. Removed device identities are retained
until the chooser closes to distinguish stale events. The transition tests pass on Windows and Fedora 45; injected
startup callback failures clean up and propagate on Fedora X11 and headless Wayland. Physical keyboard replacement,
multiple physical seats, macOS behavior and visual parity remain unverified; `OpenFolderDialog` remains incomplete.

GTK file and save choosers now track startup Return and keypad Enter per Wayland seat. A genuine keyboard focus loss
retires only the originating seat's held keys, so a fresh press after a release outside the chooser can proceed; GTK's
grab-related focus changes do not retire them. A nested Weston test reproduced the lost press on the previous build and
passed after the change for open and save choosers, including keys held across focus return. The existing X11 held-key
suite and Windows/Fedora seat-state tests pass. Multiple physical Wayland seats, native macOS behavior and visual parity
remain unverified; `OpenFolderDialog` remains incomplete.
One headless Wayland composite chooser run timed out; later traced and untraced runs passed, but the timeout's cause
was not established. The native driver offers opt-in tracing for follow-up diagnosis.

GTK file and folder choosers retain a second acceptance received while an earlier acceptance callback is still
running. Fedora 45 native response tests cover nested acceptance and veto on isolated X11 and headless Wayland;
the folder-name, save confirmation, veto/retry and composite native chooser checks also pass on both backends. On Windows, interactive WPF 11 Shell probes
observed nested `FileOk` acceptance followed by restoration of the original file name and a separate double veto;
the RPF Shell checks matched.
The nested dispatcher now
pumps Windows messages and restores the synchronization context, with six focused tests passing against both WPF
and RPF. These checks do not establish full dispatcher or dialog parity, native Cocoa behavior, or visual parity.
`OpenFolderDialog` remains incomplete.

GTK file and folder dialogs, message boxes and system colors use a shared GTK dispatcher, with caller callbacks and
owner lifetime managed across dispatcher threads. The managed dispatcher validation suite passed on Windows and Fedora 45,
including publication, cancellation and shutdown failure paths. On Fedora 45, sequential public folder-dialog cancellation
from separate caller threads, startup cancellation during custom-place enumeration, and the broader native open/save
scenario passed on X11 and headless Wayland. The latter produced popup and missing-cursor warnings in the headless
Wayland environment. A separate existing native test passed on isolated X11 and nested Wayland for accepted selections
from two sequential caller threads, including callback affinity and final names. Its test source checksum matches the
test assembly's portable PDB; the run used existing framework outputs. Windows dialog-focused managed tests also passed,
except for a symbolic-link case skipped because the host lacks the required privilege. These checks do not establish
concurrent callers, full WPF behavior, native Cocoa behavior, or visual parity; `OpenFolderDialog` remains incomplete.

The focused GTK folder-name driver now waits for the chooser and Select control to be enabled and for GTK to report a
current folder before observing or editing it. Its existing initial-directory assertion remains in place. The focused
name, retry, navigation and link scenarios passed on Fedora 45 X11 and headless Wayland after the dispatcher integration;
the Windows focused project built and its managed folder-dialog tests passed. These checks do not establish visual parity.

The delayed startup-name navigation tests now create and dispose their direct GTK backend on the shared GTK owner
thread. All four focused startup-name scenarios passed on Fedora 45 X11 and headless Wayland; this restores test coverage
after the dispatcher integration and does not establish complete dialog parity.

An interactive Windows oracle vetoed folder A, accepted folder B and reopened the same dialog to accept A; its callback
and result observations matched on WPF 11.0.0 and RPF. The corresponding Fedora native test also checks callback thread,
rollback and chooser identity and passed on X11 and headless Wayland. One initial Wayland run timed out before the first
dialog completed; after adding bounded state diagnostics, seven fresh Wayland runs passed and the cause remains unverified.
These checks do not establish full visual or platform parity.

The GTK native-test driver now selects a visible window only when it contains a chooser. An unrelated visible window no
longer masks the chooser in a deterministic test. The full selected dialog scenario passed on Fedora 45 isolated X11
and headless Wayland using .NET 11.0.0; these checks do not establish visual or Windows parity.

GTK XDG-backed known-folder fallbacks no longer use a replacement-character home alias when native `HOME` is invalid;
independent absolute fallbacks remain available. Absolute environment overrides are also validated before decoding,
while relative overrides remain ignored. Fedora 45 managed and focused Native AOT tests and X11/Wayland showcase checks
passed. Concurrent environment mutation, malformed XDG configuration-directory values, Windows runtime and native Cocoa
remain unverified.

GTK profile and Contacts custom places omit an invalid native home path instead of resolving a replacement-character
alias. Fedora 45 managed and focused Native AOT tests and X11/Wayland showcase collision checks passed; Windows runtime and
native Cocoa behavior remain unverified. `OpenFolderDialog` remains incomplete.

GTK custom places respect configured and disabled XDG Desktop, Documents, Music, Pictures, Templates and Videos paths;
unconfigured paths retain the prior managed fallback. Fedora 45 managed and focused Native AOT tests cover all six, with
X11/Wayland showcase checks for disabled Videos and existing shortcuts. Windows runtime and native Cocoa remain unverified.

The folder-dialog showcase can set `CustomPlaces` to null and restore an empty collection on reset. Fedora 45 managed
tests and GTK X11/Wayland showcase checks cover opening, cancellation, reopening and reset. The WPF showcase cross-built;
Windows runtime and visual comparison remain unverified, and `OpenFolderDialog` remains incomplete.

GTK validates GLib's Downloads and home path bytes before conversion, avoiding a shortcut to a replacement-character
filename when XDG supplies invalid UTF-8. Fedora 45 managed and focused Native AOT tests and X11/Wayland showcase
collision checks passed. Windows runtime and native Cocoa behavior remain unverified; `OpenFolderDialog` remains incomplete.

GTK custom places omit the Downloads GUID when XDG points it at the home directory, its disabled-directory convention.
Fedora 45 managed and focused Native AOT resolver tests and X11/Wayland showcase checks cover disabled and configured
paths. Windows runtime and native Cocoa behavior remain unverified; `OpenFolderDialog` remains incomplete.

GTK custom places map the Windows Downloads known-folder GUID to the configured XDG Downloads directory; Cocoa requests
the user Downloads directory from Foundation. The showcase includes a Downloads preset. Fedora 45 managed and focused
Native AOT resolver tests and GTK X11/Wayland showcase smokes passed, while Cocoa tests inject the platform lookup. Native
Foundation behavior and Windows runtime remain unverified, and `OpenFolderDialog` remains incomplete.

The Windows user-profile known-folder GUID now maps to the platform profile directory in GTK and Cocoa custom places;
the showcase includes a corresponding preset. Fedora 45 resolver tests and GTK X11/Wayland showcase smokes passed,
including Contacts and Videos regression checks. Windows runtime and native Cocoa behavior remain unverified.

The Windows Videos known-folder GUID now maps to the configured platform Videos directory in GTK and Cocoa custom
places, and the showcase offers it as a preset. Fedora 45 resolver tests and GTK X11/Wayland showcase smokes passed.
Windows runtime and native Cocoa behavior remain unverified; `OpenFolderDialog` remains incomplete.

The folder-dialog showcase accepts an ordered list of literal custom places alongside a known-folder shortcut. Fedora 45
configuration tests cover line endings, empty lines and whitespace, and instrumented headless Wayland smokes checked
reset and installation of three real paths in GTK's shortcut list. The WPF showcase cross-built. Windows runtime and
visual comparison remain unverified.

The folder-dialog showcase displays the dialog's `ToString()` description after selection, cancellation and reset.
The instrumented Fedora 45 headless Wayland smoke checked programmatic result display and a native cancellation/reset;
the WPF showcase cross-built, while
Windows runtime and visual comparison remain unverified.

The folder-dialog showcase can reopen the same dialog instance, retaining its selection and options. Fedora 45
headless Wayland smokes checked reopening after cancellation and accepting the same multiple selection twice, displaying
one `FolderOk` attempt on the second presentation, including after a first-presentation veto and retry. Reset now
applies to that retained instance; a Fedora Wayland smoke checked its cleared name and preserved tag after cancellation,
then reopened it again. A separate Fedora Wayland smoke attached a veto handler before reset and observed it veto and
then allow a retry after reopening the reset instance.
The WPF showcase cross-built; Windows runtime, physical input and visual
comparison remain unverified.

On Fedora 45, the folder chooser can be cancelled with Escape or Return on the focused Cancel button while initial
directory resolution is blocked, without raising FolderOk. These focused tests used synthetic input on isolated X11
and nested Weston Wayland; Windows runtime and visual parity remain unverified.

Fedora 45 folder-dialog tests confirmed that a queued Escape cancels before a just-published acceptance on isolated X11
and three nested Weston Wayland runs. The Wayland fixture witnessed the key press on the chooser's connection before
releasing validation. This uses synthetic input; physical keyboard behavior, Windows runtime and visual comparison
remain unverified.

Related-character suggestion search now has its own lookup budget, preserving ordinary correction lookups without
reducing the existing related-character search budget. Fedora 45 passed 71 spelling cases and a headless showcase smoke;
the previously missed affixed correction and a deeper related-character case were compared with Hunspell 1.7.2. The WPF
showcase cross-built; Windows runtime, visual comparison and broader dictionary behavior remain unverified.

The managed Hunspell reader supports bounded `MAP` related-character suggestions, including repeated substitutions
and parenthesized sequence alternatives. Fedora 45 passed 69 spelling cases and a headless showcase smoke; selected
cases matched Hunspell 1.7.2. Search is limited to 6,000 states and 256 UTF-16 units, and complex tables and ranking
remain unverified. The WPF showcase cross-built; Windows runtime and visual comparison remain unverified.

UTF-8 Hunspell conversion patterns are ordered by Unicode scalar value, matching byte ordering for valid UTF-8. Fedora
45 passed 66 spelling cases and a headless showcase smoke with a supplementary-character suggestion; selected input and
output cases matched Hunspell 1.7.2. Malformed text and other dictionary encodings remain unverified. The WPF showcase
cross-built; Windows runtime and visual comparison remain unverified.

Hunspell conversion lookup uses an ordered pattern index that matches the tested ASCII overlapping-table behavior of
Hunspell 1.7.2 for both input and suggestions. Fedora 45 passed 63 spelling cases and a headless showcase smoke with an
overlapping table; the WPF showcase cross-built. At that revision RPF sorted decoded UTF-16 patterns while native
Hunspell sorted encoded bytes; the UTF-8 supplementary-character case is addressed in newer work. Windows runtime and
visual comparison remain unverified.

Hunspell input and output conversions recognize leading and trailing underscore word-boundary markers, with tested
context precedence and fallback. Fedora 45 passed 61 spelling cases and a headless showcase smoke using boundary
rules; selected cases were compared with Hunspell 1.7.2. Other overlapping-table behavior, malformed tables, Windows
runtime and visual comparison remain unverified or incomplete; the WPF showcase cross-built.

The managed Hunspell reader applies tested `OCONV` rules to selected suggestions, preserving duplicate outputs. Fedora
45 passed 59 spelling cases and a headless showcase smoke with paired input and output conversions; selected cases were
checked against Hunspell 1.7.2. The overlapping-table difference observed in that run is addressed in the newer work.
The WPF showcase cross-built; Windows runtime, visual comparison and broader dictionaries remain unverified.

The managed Hunspell reader applies tested `ICONV` rules once before lookup and suggestions, including overlapping-pattern,
case-sensitive and duplicate-pattern cases checked against Hunspell 1.7.2. Fedora 45 passed 57 spelling cases and a
headless showcase smoke with an isolated conversion dictionary. The WPF showcase cross-built; malformed conversion
tables, broader dictionaries, Windows runtime and visual comparison remain unverified.

The rich-report showcase includes a spelling example for plain and rich text, with suggestion, correction, ignore and
reset actions. A Fedora 45 headless smoke using an isolated Hunspell dictionary checks both editors; the WPF showcase
cross-built. Windows runtime and visual comparison remain unverified.

Application image and profile resource names may contain literal or percent-escaped semicolons without being mistaken
for component assembly qualifiers. Fedora 45 passed 16 resource-path cases, seven component-resource cases and 23
color-extension cases; one HTTPS case was skipped because its isolated trusted certificate was not supplied. A headless
gallery smoke displayed both name forms using source-built assemblies, a test-only dependency adjustment and synthetic
input. The generated resource fixture was reproduced byte for byte. The WPF oracle and showcase cross-built; Windows
runtime, other escaped characters and visual parity remain unverified. WPF's resource ID normalization is described in
[ResourceIDHelper](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/ResourceIDHelper.cs).
The `OpenTypeFontMetrics/FocusedTests` project now tests the built presentation-core assembly through a signed friend
assembly instead of compiling a stale source copy. All 393 focused font cases passed on Fedora 45.

Color-converted bitmap resources can be loaded from a public-signed component assembly using matching token-only or
version-and-token component URIs in the tested Fedora 45 cases. Three component-identity cases and 23 extension cases
passed; one HTTPS case was skipped because this run did not provide its isolated trusted certificate. A headless gallery
smoke displayed the signed component image using source-built assemblies, a test-only dependency adjustment and
synthetic input. The WPF oracle and showcase cross-built; mismatched tokens, other signed assemblies, Windows runtime and
visual parity remain unverified.

Compiled `ColorConvertedBitmap` markup accepts unqualified writable `object`, `ImageSource`, `BitmapSource` and
`ColorConvertedBitmap` properties on an application-defined FrameworkElement when compiler symbols prove the target.
Template targets also require an accessible dependency-property field. Fedora 45 passed 354 selected compiler cases and
a headless gallery smoke that displayed images from custom properties, and checked literal and resource-backed template
values, rendering, local override and restoration. With the synthetic CMYK source profile, the smoke observed the
format-converted fallback in object, image-source and bitmap-source properties, and an XamlParseException with an
InvalidCastException cause for the specifically typed converted-bitmap property. The smoke used source-built assemblies,
a test-only dependency adjustment and synthetic input. The Microsoft WPF showcase cross-built; fallback behavior on
Windows, other custom property types and visual parity remain incomplete or unverified.

Compiled `ColorConvertedBitmap` markup supports `Header` on the compiler's framework headered-content and
headered-items controls, including their own and declaring-base qualifiers. Repeated header assignments are rejected.
Fedora 45 passed 342 selected compiler cases and a headless gallery smoke that displayed a resource-backed group-header
image using source-built assemblies, a test-only dependency adjustment and synthetic input. Other owners and template
forms have generated-code coverage. The Microsoft WPF showcase cross-built; Windows runtime, visual parity and custom
header owners remain unverified or incomplete.

Compiled `ColorConvertedBitmap` markup supports `Content` on the framework content controls recognized by the compiler,
including their own owner-qualified attributes and `ContentControl.Content` on derived content controls. Literal,
static-member and static-resource arguments are supported; duplicate content assignments are rejected. Fedora 45 passed
352 selected compiler cases and a headless gallery smoke that displayed and rendered a same-owner button image and a
base-owner checkbox image using source-built assemblies, a test-only dependency adjustment and synthetic input. Other
owners and template forms have generated-code coverage. The Microsoft WPF showcase cross-built; Windows runtime,
visual parity, custom content owners and other owner-qualified forms remain unverified or incomplete.

Compiled image-brush opacity property elements accept `StaticResourceExtension` and `DynamicResourceExtension` objects.
Fedora 45 passed 352 focused compiler cases and a headless Wayland gallery smoke that checked static retention, dynamic
updates and rendered alpha using source-built assemblies, a test-only dependency adjustment and synthetic input. The
Windows WPF showcase and probe cross-built. Other scope and template arrangements have generated-code coverage; Windows
runtime, macOS and visual parity remain unverified.

Compiled image brushes accept numeric text or a WPF `mscorlib` `Double` object inside `ImageBrush.Opacity` or
`Brush.Opacity`. Fedora 45 passed 340 focused compiler cases and a headless Wayland gallery smoke that rendered keyed and
inline examples and checked alpha, using source-built assemblies, a test-only dependency adjustment and synthetic input.
The Windows WPF showcase and probe cross-built. Template and numeric edge cases have generated-code coverage; Windows
runtime, macOS and visual parity remain unverified.

Compiled image brushes accept a `Binding` object in `ImageBrush.Opacity` or `Brush.Opacity`, including alongside a nested
image source, and reject duplicate assignments. Fedora 45 passed 328 focused compiler cases; a headless Wayland gallery
smoke checked an inline binding's updates and rendered alpha using source-built assemblies, a test-only dependency
adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Keyed and template forms have generated-code
coverage; Windows runtime, macOS and visual parity remain unverified.

Compiled image brushes accept `Binding` markup on `Opacity`. Fedora 45 passed 315 focused compiler cases and a headless
Wayland gallery smoke that updated an inline bound brush and checked rendered alpha, using source-built assemblies, a
test-only dependency adjustment and synthetic input. Keyed and template forms have generated-code coverage. The Windows
WPF showcase and probe cross-built; other binding options, Windows runtime, macOS and visual parity remain unverified.

Compiled image brushes accept `StaticResource` on `Opacity`, with positional or named string and `x:Type` keys. Fedora 45
passed 310 focused compiler cases and a headless Wayland gallery smoke that rendered keyed and inline brushes and checked
their opacity stays fixed after resource replacement, using source-built assemblies, a test-only dependency adjustment and
synthetic input. Template and type-key forms have generated-code coverage. The Windows WPF showcase and probe cross-built;
Windows runtime, macOS and visual parity remain unverified.

Compiled resource dictionaries accept `System.Double` declarations in the WPF `mscorlib` CLR namespace. Fedora 45 passed
302 focused compiler cases; a headless Wayland gallery smoke used a compiled double for image-brush opacity and checked
rendered alpha, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF
showcase and probe cross-built. Numeric edge-case parity, Windows runtime, macOS and visual parity remain unverified.

Compiled image brushes accept `DynamicResource` on `Opacity`, with string or `x:Type` keys. Fedora 45 passed 293 focused
compiler cases and a headless Wayland gallery smoke that changed an inline brush's opacity and checked rendered alpha,
using source-built assemblies, a test-only dependency adjustment and synthetic input. Keyed and template forms have
generated-code coverage. The Windows WPF showcase and probe cross-built; Windows runtime, macOS and visual parity remain
unverified.

Compiled image-brush static-resource attributes accept named `ResourceKey=...` arguments with string or `x:Type` keys.
Fedora 45 passed 285 focused compiler cases; template and type-key forms have generated-code coverage. The headless
Wayland gallery smoke rendered keyed, enclosing-scope and inline named-key brushes, using source-built assemblies, a
test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Windows runtime,
macOS and visual parity remain unverified.

Keyed image brushes resolve static image sources in their own dictionary before enclosing lexical element scopes, for
both attribute and `StaticResourceExtension` object forms. Fedora 45 passed 276 focused compiler cases and a headless
Wayland gallery smoke that rendered enclosing and locally shadowed images, using source-built assemblies, a test-only
dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built; other resource arrangements,
Windows runtime, macOS and visual parity remain unverified.

Compiled image brushes accept a `StaticResourceExtension` object inside `ImageBrush.ImageSource`, with literal or
`x:Type` keys. Fedora 45 passed 274 focused compiler cases, including deferred inline lookup and malformed-object cases.
The headless Wayland gallery smoke exercised keyed, inline and template brushes with source-built assemblies, a test-only
dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other resource scopes,
Windows runtime, macOS and visual parity remain unverified.

Compiled image brushes accept a `DynamicResourceExtension` object inside `ImageBrush.ImageSource`, with literal or
`x:Type` keys. Fedora 45 passed 263 focused compiler cases, including literal-key and malformed-object cases. A headless
Wayland gallery smoke exercised keyed, inline and template instances with resource changes and rendered output, using
source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe
cross-built; Windows runtime, macOS and visual parity remain unverified.

Compiled inline and keyed image brushes accept `DynamicResource` on either spelling of `ImageSource`, with string or
`x:Type` keys. Fedora 45 passed 252 focused compiler cases and a headless Wayland gallery smoke that changed a resource
and rendered the same inline and keyed brushes, using source-built assemblies, a test-only dependency adjustment and
synthetic input. A subsequent Fedora headless gallery smoke also checked a template brush's resource updates, rendering,
and local override restoration. The Windows WPF showcase and probe cross-built. Windows runtime, macOS and visual parity
remain unverified.

The portable compiler accepts the owner-qualified `ImageBrush.ImageSource` attribute for the supported URI,
`StaticResource`, `Binding` and `ColorConvertedBitmap` forms, and rejects duplicate source assignments. Fedora 45
passed 242 focused compiler cases and a headless Wayland gallery smoke that checked qualified brush rendering and
binding updates with source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF
showcase and probe cross-built. Windows runtime, macOS and visual parity remain unverified.

Compiled `ColorConvertedBitmap` markup on an `Image` accepts the owner-qualified `Image.Source` attribute as well as
`Source`, and rejects duplicate source assignments. Fedora 45 passed 225 focused compiler cases and a headless Wayland
showcase smoke test that rendered qualified literal and resource-backed images. The Windows WPF showcase and probe
cross-built. Template forms have generated-code coverage; Windows runtime and visual parity remain unverified.

The Fedora 45 headless gallery smoke now checks a target-update validation failure on an inline image-brush binding, including error content and clearing after a valid update. The showcase exposes the rejection and recovery through its validation action. The run used source-built assemblies, a test-only dependency adjustment and synthetic input; the Windows WPF showcase and probe cross-built. Other validation failure cases, Windows runtime and visual parity remain unverified.

Fedora 45 passed 181 focused compiler cases, including ordered validation-rule construction for keyed, inline and template image-brush binding objects. The headless Wayland gallery smoke checked target-update rule invocation and rendering for those forms using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Validation failures, other rules and binding options, Windows runtime and visual parity remain unverified.

Fedora 45 passed 178 focused compiler cases, including deferred lookup of an inline image-brush binding converter. The headless Wayland gallery smoke checked converter identity across keyed, inline and template binding objects, converter invocation on source changes, and rendering, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other binding options, validation rules, Windows runtime and visual parity remain unverified.

Image brushes accept a `Binding` object inside `ImageBrush.ImageSource`. Fedora 45 passed 177 focused compiler cases, including three valid keyed, inline and template cases rejected by the previous compiler. The headless Wayland gallery smoke checked data-context inheritance, source updates and rendering for all three forms using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other binding options, validation rules, Windows runtime and visual parity remain unverified.

Keyed image brushes accept `Binding` on `ImageSource`. Fedora 45 passed 174 focused compiler cases, including one rejected by the previous compiler. The headless Wayland gallery smoke checked a resource-owner data context, source-property changes, brush identity and rendering using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other resource-owner arrangements, binding configurations, Windows runtime and visual parity remain unverified.

The Fedora 45 headless gallery smoke now verifies an inline image-brush binding inside a control template, including inherited data context, source-property updates and rendering, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other template binding configurations, Windows runtime and visual parity remain unverified.

Inline image brushes accept `Binding` on `ImageSource`. Fedora 45 passed 173 focused compiler cases, including two rejected by the previous compiler. The headless Wayland gallery smoke checked data-context binding, source-property changes, brush identity and rendering using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Template bindings have generated-code coverage only; keyed brushes, other binding configurations, Windows runtime and visual parity remain unverified or incomplete.

Inline image brushes accept `StaticResource` image sources, using deferred visual lookup outside templates and the captured dictionary inside the tested template. Fedora 45 passed 171 focused compiler cases, including two rejected by the previous compiler. The headless Wayland gallery smoke checked shared bitmap identity, rendering and template brush restoration using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other resource scopes and lookup timing, Windows runtime and visual parity remain unverified.

The Fedora 45 headless gallery smoke now renders a nested `BitmapImage` in an inline text-background brush and verifies template brush override and restoration, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other inline owners, Windows runtime and visual parity remain unverified.

The Fedora 45 headless gallery smoke now exercises static and dynamic `Image.Source` resources inside a control template. It checks a dynamic resource replacement and local override restoration, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other template scopes, Windows runtime and visual parity remain unverified.

Compiled `Image.Source` supports static image resource references, alongside existing dynamic references. Fedora 45 passed 169 focused compiler cases, including two static cases rejected by the previous compiler. The headless Wayland gallery smoke verified shared identity and replacement of a dynamic image while the static image remained unchanged, using source-built assemblies, a test-only dependency adjustment and synthetic input. Reusing the gallery profile reduced this smoke run from a 30-second timeout to about 12 seconds. The Windows WPF showcase and probe cross-built. Template resource instances, other scopes, Windows runtime and visual parity remain unverified.

Compiled `Image.Source` property elements accept a nested `BitmapImage` with supported initialization options. Fedora 45 passed 165 focused compiler cases, including two valid cases rejected by the previous compiler and malformed-source diagnostics. The headless Wayland gallery smoke checked the decoded image, rendered its brush and verified template source override and restoration, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other nested image sources, Windows runtime and visual parity remain incomplete or unverified.

Compiled `BitmapImage` declarations support literal `CacheOption` and named or numeric `CreateOptions` flags. Fedora 45 passed 159 focused compiler cases, including five valid cases rejected by the previous compiler. The headless Wayland gallery smoke checked `OnLoad`, `PreservePixelFormat`, Bgr24 output and rendered pixels for a 24-bit BMP, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other flags, cache lifetimes, Windows runtime and visual parity remain incomplete or unverified.

Compiled `BitmapImage` declarations support literal `SourceRect` values, parsed during initialization. Fedora 45 passed 151 focused compiler cases, including two valid values rejected by the previous compiler. The headless Wayland gallery smoke checked the crop rectangle, compared a cropped pixel with the corresponding original pixel and rendered the brush, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Malformed literals, other crop cases, WPF resampling, Windows runtime and visual parity remain unverified.

Compiled `BitmapImage` declarations support named and numeric `Rotation` values during initialization. Fedora 45 passed 148 focused compiler cases, including four valid values rejected by the previous compiler. The headless Wayland gallery smoke checked the rotation property, compared a rotated pixel with the corresponding original pixel and rendered the brush, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other runtime rotations, WPF resampling, Windows runtime and visual parity remain unverified.

Compiled image brushes accept a nested `BitmapImage` in `ImageBrush.ImageSource`, with literal URI and supported decode dimensions. Fedora 45 passed 141 focused compiler cases, including three valid nested cases rejected by the previous compiler and malformed-source diagnostics. The headless Wayland gallery smoke decoded and rendered a keyed nested bitmap using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Inline and template forms have generated-code coverage only; other nested sources, Windows runtime and visual parity remain unverified or incomplete.

Compiled keyed `BitmapImage` resources support literal `DecodePixelWidth` and `DecodePixelHeight` during initialization. Fedora 45 passed 134 focused compiler cases, including three rejected by the previous compiler. The headless Wayland gallery smoke checked and rendered an 80 × 45 bitmap using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. RPF uses nearest-neighbour scaling; pixel parity, other bitmap options and Windows runtime remain unverified or incomplete.

Compiled URI-based `BitmapImage` resources now preserve the literal `UriSource` and set the compiled page URI as `IUriContext.BaseUri` during initialization. Fedora 45 passed 130 focused compiler cases; the updated URI-context assertion failed against the previous compiler. The headless gallery smoke verified the relative URI, shared bitmap identity and rendered pixels using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built; Windows runtime URI behavior and visual comparison remain unverified.

The portable compiler supports a keyed `BitmapImage` with literal `UriSource` and a keyed `ImageBrush` whose `ImageSource` is a `StaticResource` referencing an earlier entry in the same dictionary. The bitmap URI is resolved against the compiled page and passed as an absolute constructor URI. Fedora 45 passed 130 focused compiler cases, including a shared-resource case that failed with the previous compiler. The headless gallery smoke loaded and rendered the shared bitmap using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Bitmap initialization options, URI metadata parity, other resource scopes and forms, Windows runtime and visual comparison remain incomplete or unverified.

Inline image brushes now support `TextBlock.Background`. Fedora 45 passed 126 focused compiler cases, including two that failed with the previous compiler. The headless Wayland gallery smoke checked the background brush and verified local override and restoration of both TextBlock brush properties in a control template, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built; Windows runtime and visual comparison remain unverified.

The Fedora 45 headless showcase smoke now renders a TextBlock with the converted inline foreground brush and confirms multiple opaque image colors appear in its glyphs. It uses source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built, but WPF runtime comparison, other foreground owners, template instances and overall visual parity remain unverified.

Inline image brushes accept `TextBlock.Foreground` and foreground properties qualified by Control, Button, CheckBox, TextBox, ComboBox, Slider, ProgressBar or Label. Fedora 45 passed 124 focused compiler cases, including 20 that failed with the previous compiler. The headless Wayland gallery smoke checked the TextBlock and Control foreground brush assignments and rendered the brushes in a swatch, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Foreground glyph rendering, other newly supported owners and template instances, Windows runtime and visual parity remain unverified.

Inline image brushes accept the derived-owner forms `Canvas.Background`, `DockPanel.Background`, `WrapPanel.Background`, `UniformGrid.Background`, and `Background` or `BorderBrush` qualified by CheckBox, TextBox, ComboBox, Slider, ProgressBar or Label. Fedora 45 passed 104 focused compiler cases, including 22 that failed with the previous compiler. The headless Wayland gallery smoke rendered Canvas and CheckBox forms using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other newly supported owners and template forms have generated-code coverage only; Windows runtime and visual parity remain unverified.

Inline image brushes also accept `Panel.Background` on Canvas, DockPanel, WrapPanel and UniformGrid, and `Control.Background` or `Control.BorderBrush` on CheckBox, TextBox, ComboBox, Slider, ProgressBar and Label. Eighty-two focused compiler cases passed on Fedora 45, including 22 that failed with the previous compiler. A headless Wayland gallery smoke rendered Canvas and CheckBox examples using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other newly supported owners and template forms have generated-code coverage only; Windows runtime and visual parity remain unverified.

Inline image brushes now accept `Panel.Background` on Grid and StackPanel and `Control.Background` or `Control.BorderBrush` on Button. Sixty focused compiler cases passed on Fedora 45; all eight new valid base-owner cases failed with the previous compiler, and unrelated owners were rejected. The headless Wayland gallery smoke exercised Grid and Button forms, including template values overridden locally and restored after clearing, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. StackPanel runtime, other derived owners, Windows runtime, macOS and visual parity remain unverified.

Inline `ImageBrush` values now compile for `Grid.Background`, `StackPanel.Background`, `Button.Background` and `Button.BorderBrush`, in addition to the existing `Border` properties. Fifty focused compiler cases passed on Fedora 45; the eight new panel and control cases failed with the previous compiler. The headless Wayland gallery smoke rendered the Grid background and both Button brush forms using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. StackPanel and template forms were checked in generated code only; other owners, Windows runtime, macOS and visual parity remain unverified or incomplete.

The portable compiler now accepts an inline `ImageBrush` in `Border.Background` and `Border.BorderBrush`, including color-converted sources and the supported literal brush attributes. Forty-two focused compiler cases passed on Fedora 45, including five that failed with the previous compiler. The headless Wayland gallery smoke rendered an inline `Border.Background` color-converted brush and checked pixels. It also instantiated a template containing both brush properties, checked that local values override them, and confirmed that clearing those values restores the template brushes. The showcase used source-built assemblies, a test-only dependency adjustment and synthetic input; the Windows WPF showcase and probe cross-built. The non-template `Border.BorderBrush` path, other owners, Windows runtime, macOS and visual parity remain unverified or incomplete.

Keyed `ImageBrush` resources now compile literal stretch, tile mode, viewport and viewbox rectangles and units, and horizontal and vertical alignment. Defined enum names are case-insensitive and defined numeric values are accepted; rectangles are parsed at initialization. Thirty-seven focused compiler cases passed on Fedora 45, including eight layout cases that failed with the previous compiler. The headless Wayland gallery smoke rendered a color-converted brush with a repeating viewport and checked repeated pixels, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Other enum spellings, rectangle edge cases, Windows runtime, macOS and visual parity remain unverified.

Keyed `ImageBrush` resources now accept a nonempty image URI literal, resolving it against the compiled page and creating a `BitmapFrame`. Twenty-five compiler cases passed on Fedora 45; four new URI forms failed with the previous compiler. The headless Wayland gallery smoke resolved and rendered a relative application-content URI alongside the color-converted brush, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase and probe cross-built. Escaped, rooted and HTTPS URI forms were checked in generated code only; WPF URI metadata, cache and stream lifetime, Windows runtime, macOS and visual parity remain unverified.

The portable compiler supports keyed `ImageBrush` resources with a `ColorConvertedBitmap` image source and optional literal opacity. The inspection gallery applies one to a swatch; its Fedora 45 headless Wayland smoke verifies both the image-source chain and differing rendered pixels. Twenty-one focused compiler cases passed, including three that failed before the change. The showcase used source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase cross-built. Other `ImageBrush` resource properties and source forms, Windows runtime, macOS and visual parity remain unverified or incomplete.

The compiled `ColorConvertedBitmap` image form also accepts the canonical `clr-namespace:System.Windows;assembly=PresentationFramework` mapping for its short and full extension names. Sixteen compiler cases passed on Fedora 45, including rejection of different CLR namespaces and assemblies; the two new CLR-name cases failed with the previous compiler. The headless Wayland gallery smoke passed both its presentation-namespace and CLR-namespace profile actions, using source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase cross-built. Other CLR namespace spellings, Windows runtime, macOS and visual parity remain unverified.

The compiled `ColorConvertedBitmap` image form now recognizes the full extension name and presentation-namespace prefixes, and leaves empty markup to the extension's missing-image diagnostic. Twelve compiler cases passed on Fedora 45, including namespace validation; four failed with the previous compiler. The headless Wayland gallery passed using the prefixed full name with source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase cross-built. Windows runtime, macOS, visual comparison, other target properties and other markup forms remain unverified or incomplete.

The portable XAML compiler now accepts the space-delimited `ColorConvertedBitmap` form on `Image.Source`, passing the page's component URI to the extension. The inspection gallery uses that compiled form with application content. Content resolution also recognizes an entry assembly loaded again from the same file and with the same identity, using attributes from the resolved assembly's context. Four compiler cases and a duplicate-load regression passed on Fedora 45; the regression and the modified headless Wayland gallery failed before the resource fix. The gallery used source-built assemblies, a test-only dependency adjustment and synthetic input. The Windows WPF showcase cross-built; Windows runtime, macOS, visual parity, other markup targets and forms, and duplicate loads without physical locations remain unverified.

Fedora 45 passed 14 HTTP and HTTPS color-context cases, including trusted loopback TLS snapshots and redirects, and two color-converted bitmap extension cases that check converted pixels using HTTP and HTTPS profiles. Without a supplied certificate the two HTTPS context cases skip and the 12 HTTP cases pass. The shared Windows WPF oracle cross-built, but was not run on Windows. HTTPS image loading, other TLS configurations, physical display and visual parity remain unverified.

At `47557e8b`, a fresh Fedora 45 build and 37 focused cases passed after the installed-font changes: 22 managed color-conversion cases, three conversion-chain cases and 12 HTTP color-context cases. Windows execution, HTTPS and visual comparison were not covered by this run; the color-converted bitmap entry remains incomplete.

DataGrid's base cancellation hook now refreshes the edited cell's binding-group targets without crossing another cell, and combo-box cancellation delegates to that hook while retaining WPF's declared override. Seventeen focused DataGrid cases and a Fedora 45 headless Wayland showcase cancellation check passed; the two new focused cases failed against the preceding framework. The showcase uses an explicit group on its status editor, source-built assemblies and a test-only dependency adjustment. Automatic row-group creation, text-column cancellation, Windows runtime, physical input and visual comparison remain incomplete or unverified.

DataGrid now begins, commits and cancels an explicitly supplied row binding group, removes the outgoing cell's group expressions before replacing its visual, and transfers a compatible shared proposal to a replacement two-way binding. This follows the [WPF cell](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridCell.cs) and [binding-group](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingGroup.cs) implementations. The previously lost checkbox value now commits in the Fedora 45 showcase's grouped row-edit scenario. Twenty-nine focused DataGrid and binding-group cases passed, including proposal commit, cancel, item isolation and disabled sharing. The showcase test uses synthetic input, source-built assemblies and a test-only dependency adjustment. Automatic row-group creation, one-way and incompatible proposal handoff, generic content replacement, Windows runtime, physical input and visual comparison remain incomplete or unverified.

At `e0fe5fce`, the Fedora 45 headless Wayland folder-lab accessibility test passed acceptance and veto/retry in English and French with both the RPF and GTK AT-SPI bridges active. The instrumented showcase used source-built WindowsBase and presentation assemblies and a test-only dependency adjustment. These synthetic actions do not verify physical input, a screen reader, Windows runtime or visual parity.

On GTK dispatcher shutdown, a pending accepted recent-folder update now emits the manager's changed signal before its observer is detached. GTK's class handler attempts the bookmark write synchronously; normal modal acceptance and owner cancellation are unchanged. On Fedora 45, the showcase's four English and French accessibility acceptance and veto cases persisted their selected entries after immediate shutdown, without the earlier three-second test delay; all four failed before this change. Three cancellation, multi-selection and veto/retry cases passed with recent history enabled on Wayland, with history disabled on Wayland, and with the GTK chooser on X11 and a Wayland showcase owner. A source-linked native GTK signal test passed in managed and strict Native AOT builds. The showcase used synthetic input, source-built presentation assemblies and a test-only dependency adjustment; the Windows WPF showcase cross-built. GTK writes remain best effort: disabled settings, an observer timeout before shutdown, a write error or abrupt termination can prevent persistence. Signal listeners and filesystem I/O run synchronously during shutdown, and GTK's already scheduled notification may fire again if another GLib loop continues. Real screen readers, physical input, Windows runtime, macOS and visual parity remain unverified.

At merge `6a78211f`, Fedora 45 again passed the 13 managed folder-dialog contract cases, four English and French AT-SPI acceptance and veto cases, and native cancellation, multiple-selection and veto/retry showcase checks. The headless Wayland showcase used synthetic input, source-built presentation assemblies and a test-only dependency adjustment. A separate showcase value-serialization smoke also passed. These checks do not establish Windows runtime behavior, physical input or visual parity.

The showcase's Data grid workspace demonstrates `NullableBoolConverter` with true, false and empty inputs. The Fedora 45 headless Wayland scenario passed all three conversions using source-built assemblies and a test-only dependency adjustment; the Windows WPF showcase cross-built. The converter now preserves the fixed Boolean metadata needed by its WPF-required `NullableConverter` base and uses a narrowly targeted assembly-level trimming suppression, leaving the public constructor's attributes unchanged. A source-linked strict Native AOT fixture passed standard conversion and a custom Boolean provider on Fedora 45. A registered-only strict folder-dialog publish based on `786b2ac4` with this change overlaid still failed with 626 emitted analysis-error lines, but no longer reported the converter constructor diagnostic. Windows runtime, visual comparison and full folder-dialog Native AOT support remain unverified.

`BindingListCollectionView.CustomFilter` continues to invoke the underlying `IBindingListView.Filter` setter in the ordinary WPF-compatible mode. When collection-view reflection fallback is disabled, the additive `BindingListFilterRegistry` accepts a trim-safe operation registered for the exact list type; an unregistered type fails explicitly rather than silently assuming the filter can survive trimming. The callback's implementation and its metadata remain the application's responsibility. Fedora 45 passed nine source-linked Native AOT registry cases, a registered-only collection-view integration case, 30 focused managed cases and a headless showcase check that applies and clears a data-view filter. The Windows WPF showcase cross-built. A registered-only strict folder-dialog publish based on `c9185ba9` with this change overlaid failed with 625 emitted analysis-error lines, one fewer than the 626-line baseline; the removed line was the filter setter diagnostic. The showcase uses source-built assemblies and a test-only dependency adjustment. Windows runtime, physical input, visual comparison and complete Native AOT support remain unverified.

Value-serializer discovery can now use an explicit, replaceable attribute reader for an exact type without registering its full reflection surface. The reader takes precedence when registered and is called for each discovery outside the registry lock; the application must supply its required provider behavior and preserve the reader's dependencies. Without an explicit reader, ordinary reflection-enabled discovery still uses `TypeDescriptor`. Fedora 45 passed 18 managed serializer cases, a source-linked Native AOT reader case using `System.Type`, 30 focused framework cases and a headless showcase example; the Windows WPF showcase cross-built. A registered-only strict folder-dialog publish based on `12b7ecaf` with this change overlaid still failed with the same 625 emitted analysis-error lines as its baseline. Automatic broad registrations, the full serializer Native AOT publish, Windows runtime and visual comparison remain incomplete or unverified.

An assembly can opt an exact value type out of its generated broad serializer value-type registration with `XamlValueSerializerReaderOnly`, when it supplies an appropriate reader or explicit metadata registration before registered-only discovery. Other assemblies' generated registrations and converter and schema registrations are unaffected. A source-linked strict Native AOT generator fixture on Fedora 45 passes with the opt-in and fails on generated `System.Type` reflection requirements without it; unrelated value-type registration remains automatic. Fedora 45 also passed 18 managed serializer cases, 30 focused framework cases and a headless showcase check using source-built assemblies and a test-only dependency adjustment; the Windows WPF showcase cross-built. This does not establish full serializer or folder-dialog Native AOT support, Windows runtime behavior or visual parity.

DataGrid combo-box editing now captures the original selected item, selected value or text according to binding precedence, following the [WPF 11 implementation](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridComboBoxColumn.cs). Fifteen focused DataGrid cases passed on Fedora 45; the value and text capture cases failed against the preceding framework. A headless Wayland showcase check also passed for a value-bound status column using source-built assemblies and a test-only dependency adjustment. Default cancellation and binding-group behavior, Windows runtime, physical input and visual comparison remain incomplete or unverified.

DataGrid combo-box cells now rebuild when their active display or editing style changes, leave the current visual alone when the inactive style changes, and do not substitute a default for an explicit null style, following the [WPF 11 column implementation](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridComboBoxColumn.cs). Twelve focused DataGrid cases and the Fedora 45 headless Wayland showcase passed; the showcase style check failed against the preceding framework. The showcase uses source-built assemblies and a test-only dependency adjustment. Windows runtime, physical input, visual comparison and broader DataGrid parity remain unverified.

DataGrid combo-box display cells now use a bound, theme-keyed ComboBox, and their shared default styles target ComboBox with currency synchronization disabled, following the [WPF 11 implementation](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridComboBoxColumn.cs). Eleven focused DataGrid cases and a Fedora 45 headless Wayland showcase check passed; the latter verifies a row state notification updates the display and a subsequent edit commits, and failed against the earlier framework. The showcase check uses source-built assemblies and a test-only dependency adjustment. Windows runtime, physical input, visual comparison and broader DataGrid parity remain unverified.

The Fedora 45 headless Wayland showcase smoke also checks the initial Boolean and enum cell values and commits programmatic edits through their generated editors, using source-built assemblies and a test-only dependency adjustment. The instrumented WPF showcase cross-builds; physical input, Windows runtime, visual parity and broader DataGrid behavior remain unverified.

Generated DataGrid cells now inherit their row's data context instead of retaining the column as their item context. A Fedora 45 headless Wayland showcase smoke checks displayed values, a changed row context and a text-editor commit using source-built assemblies and a test-only dependency adjustment; the edit failed against the preceding framework. Ten existing focused DataGrid cases also passed. Windows runtime, physical editing and visual comparison remain unverified.

The showcase DataGrid's selection message now follows a selected asset's name changes. Its Fedora 45 headless Wayland smoke verifies a programmatic rename using source-built framework assemblies and a test-only dependency adjustment; the Windows WPF showcase cross-builds. Physical editing, Windows runtime and visual parity remain unverified.

DataGrid auto-generated enum columns can use explicitly registered typed values when dynamic code is unavailable or the fallback is disabled; the managed default retains `Enum.GetValues(Type)`. Fedora 45 passed the strict Native AOT registry fixture with both switch settings, ten managed DataGrid cases and the showcase workspace on headless Wayland. A registered-only strict folder-dialog publish based on `46a0df0f` with this change overlaid still failed with 625 analysis-error lines but did not report the previous enum-column diagnostic. The Windows WPF showcase cross-built; Windows runtime, physical editing, visual parity and full application Native AOT support remain unverified.

The XAML object writer can use registered schema-member metadata for factory-method lookup when its reflection fallback is disabled. The default reflection path is unchanged. Fedora 45 passed a strict 13-case Native AOT registry fixture, 20 managed schema integration cases and the showcase's factory example on headless Wayland with source-built assemblies. A registered-only strict folder-dialog publish based on `7f630693` with this change overlaid still failed with 623 analysis-error lines but did not report the previous factory lookup diagnostics. The Windows WPF showcase cross-built; Windows runtime and full dialog Native AOT support remain unverified.

The separate folder-dialog AT-SPI test client now retries read-only entry discovery after the known retired-object traversal error, without repeating an edit or activation after an error. Six focused policy cases and the four English and French showcase acceptance and veto cases passed on Fedora 45. The error is simulated in the focused tests; Windows runtime and visual parity remain unverified.

The Fedora 45 showcase's real-registry accessibility check now covers a veto and retry through the same GTK entry while both RPF and GTK bridges are active. English and French passed under headless Wayland, with source-built framework assemblies and a test-only dependency adjustment. Windows runtime, physical input and visual parity remain unverified.

At `a9df9004`, the Fedora 45 folder-dialog response suite passed on isolated X11 and a nested Weston Wayland seat. It exercises Select, Return in the folder-name entry, the native location entry, stock and file-activated responses, and cancellation with recent-history and veto options. The keyboard input was synthetic. Windows runtime and visual parity remain unverified; `OpenFolderDialog` remains incomplete.

At `93babf3a`, the Fedora 45 showcase's native GTK folder-dialog cancellation and veto/retry smokes passed under headless Wayland with a freshly built platform assembly and previously source-built showcase and presentation binaries. The generated dependency manifest included a test-only PresentationUI entry. These tests do not exercise the Cocoa lookup race, Windows execution, or visual parity; the `OpenFolderDialog` entry remains incomplete.

At `d27e88a7`, four additional Fedora 45 showcase smokes passed under headless Weston: the French invalid-selection warning, selection of an unreadable folder, the Contacts shortcut, and automatic multiple selection. A first warning test failed because the manually assembled output contained an older French satellite; copying the satellite matching the source-built presentation assembly resolved it. The test output also used a test-only PresentationUI dependency entry. Windows and macOS runtime and visual comparison remain unverified.

The Cocoa invalid-folder alert now retrieves the shared dialog warning using the current UI culture, rather than hard-coding English. Fedora 45 tests cover English, French-Canadian fallback and Japanese in a source-linked fixture; the portable platform assembly builds cleanly and the strict Linux Native AOT fixture passed 423 cases with nine skips. The AppKit backend was not compiled or run on this host, and Windows runtime and visual parity remain unverified.

The GTK folder-name entry label now follows UI culture with translated mnemonics. On Fedora 45, all 96 managed and strict Linux Native AOT resource cases passed, and the source-built showcase's French label and invalid-folder warning passed under headless Wayland; the label check failed with the preceding presentation binary. The Windows WPF showcase cross-built, while Windows runtime and visual comparison remain unverified.

The Fedora 45 headless Wayland showcase checks the GTK folder-name label's mnemonic key and target entry in both English and French, along with the invalid-selection warning. Both cases passed with source-built presentation assemblies and a test-only PresentationUI dependency entry. At `6fd6e0cf`, a fresh Linux platform and dependency build succeeded with no warnings or errors; the English and French cases, cancellation, and veto/retry smokes passed using those binaries. Programmatic GTK mnemonic activation also focused the entry in both languages. This does not press the key; physical input, Windows execution and visual comparison remain unverified. The showcase uses RPF's Wayland backend, so an attempted X11-only launch could not start it.

The focused native GTK fixture also checks the folder-name label, mnemonic association and focus after programmatic activation in English, French-Canadian fallback and Japanese. All six combinations passed on Fedora 45 under isolated X11 and headless Wayland. This does not exercise physical keyboard input, the AppKit panel, Windows execution or visual parity.

The same Fedora fixture moves focus away from the folder-name entry and sends its Alt mnemonic through XTest; English, French-Canadian fallback and Japanese all returned focus to the entry on X11 and through a private nested Weston Wayland seat. The Wayland cases inject synthetic input through the Weston X11 host, rather than using a physical keyboard. AppKit and Windows remain unverified by this check.

The experimental registered-only folder-dialog AOT smoke now disables private-access type reflection as well. On Fedora 45, controlled strict publishes before and after that switch failed with 630 and 629 analysis-error lines respectively; the private-access lookup warning disappeared, but no verified native chooser was produced. Managed configuration and private-access writer tests passed. This does not establish complete registration or Native AOT support.

XAML attribute type-name lookup has an opt-in registered path; reflection remains the default. Four focused managed tests passed on Fedora 45 in each configuration, including a default-only lazy-lookup check, and a separate strict Native AOT registry fixture passed. A headless showcase probe exercised its named-converter action in default mode using a test-only source-built System.Xaml override. Controlled strict dialog publishes before and after enabling the option failed with 627 and 625 analysis-error lines; the two attribute-name lookup warnings disappeared. These checks do not establish registration completeness or Native AOT support for the full dialog. Windows runtime and visual comparison remain unverified.

Fedora 45 real-chooser checks cover selecting and typing multiple Unix folder names containing quotes, backslashes, surrounding spaces and Unicode. X11 and headless Wayland passed, including the formatted entry and `FolderOk` paths. A further check selected the two names with synthetic click and Ctrl-click events on X11 and a private nested Weston Wayland seat; acceptance was programmatic. Physical input, Windows Shell comparison and visual parity remain unverified.

The GTK folder-name entry now exposes its localized visible label as its accessible name. Fedora 45 real-chooser tests check the name before and after editing, and an independent AT-SPI client finds the text entry in English, French-Canadian fallback and Japanese on X11 and headless Wayland. The showcase's English and French folder labs passed headless Wayland checks with source-built framework assemblies and a test-only dependency adjustment. Real screen-reader use, Windows comparison and native macOS behavior remain unverified.

An independent AT-SPI client can replace a prefilled folder name through the editable-text interface and invoke the entry's `activate` action; Fedora 45 real-chooser checks accepted the Unicode result and observed it in `FolderOk` on X11 and headless Wayland in English, French-Canadian fallback and Japanese. No programmatic Select response was used. Actual screen-reader and Windows behavior remain unverified.

The Cocoa folder-name accessory label now uses shared translations and reserves additional label width. Fedora 45 tests cover supported cultures and fallback; all 19 focused cases passed against both source-linked resources and freshly built presentation and platform assemblies, and 439 strict Native AOT folder-fixture cases passed with nine skips. AppKit compilation, label sizing and native macOS behavior remain unverified, as do Windows runtime and visual comparison.

The Cocoa custom-places menu heading also uses the selected UI culture. On Fedora 45, 35 focused managed resource cases passed against both source-linked resources and freshly built platform and presentation assemblies, and 455 strict Native AOT folder-fixture cases passed with nine platform-specific or opt-in skips. Native AppKit compilation, menu layout and behavior remain unverified, as do Windows runtime and visual comparison.

Missing types: 61. Missing members (including on missing types): 46.

The GTK invalid-folder warning follows the current UI culture with neutral fallback and 13 supplemental translations. Fedora 45 real-chooser checks submitted a missing folder, inspected the warning and returned to the chooser in English, French, French-Canadian fallback and Japanese on X11 and headless Wayland. The showcase folder lab's French invalid-selection smoke passed on headless Wayland, and all 80 common-dialog resource cases passed under strict Native AOT. The warning is RPF-authored; translation review, WPF Shell wording, Windows runtime and visual comparison remain unverified.

RPF's GTK folder, open and save chooser and prompt buttons use the current UI culture for Cancel, Select/Open/Save, Yes/No and OK, with a neutral fallback and 13 supplemental translations. Fedora 45 native chooser and prompt tests checked English, French, French-Canadian fallback and Japanese on X11 and headless Wayland; all 64 common-dialog resource cases passed in a strict Native AOT fixture. The showcase folder and file labs offer a temporary language choice; their French paths passed headless Wayland smoke tests. These labels are RPF-authored, need translation review, and do not establish Windows Shell wording or visual parity. Other native chooser text may follow different localization rules.

The supplemental GTK root tree exposes a localized accessible name through its GTK accessibility object. RPF supplies a neutral name and translations for its 13 satellite cultures; these supplemental labels are not WPF resource strings. A strict Fedora 45 Native AOT resource fixture checks all of them and fallback, and real-chooser tests inspect English, French, French-Canadian fallback and Japanese on isolated X11 and headless Wayland. A separate AT-SPI client finds the named tree and role, expands its root row and reads a child in English and French, including French-Canadian fallback, on both backends; an absent-name check also passes. It selects a child and verifies chooser navigation on X11 in English and headless Wayland in French. After a programmatic GTK accept response, the callback and the dialog’s `FolderName` contain that child. An experimental external search for the accept button timed out or encountered AT-SPI query errors, so external activation remains unverified; see the [fixture notes](../validation/FileDialogs/README.md). Actual screen-reader interaction, translation review and Windows comparison remain unverified.

An independent AT-SPI client edits and activates the GTK folder-name entry, then retries the same entry after a first `FolderOk` veto. The Fedora 45 fixture verifies the original name is restored before retry and the second path is accepted in English, French-Canadian fallback and Japanese on isolated X11 and headless Wayland. The separate accessible button search remains unverified. Actual screen-reader use and Windows behavior have not been tested.

The fixture's missing-name searches retry a specific retired-object AT-SPI error after clearing cached hierarchy data, without counting an incomplete traversal as absence. The tree control passed three consecutive runs on each Fedora 45 backend and the entry control passed once on each. Other query stages and Windows behavior remain unverified; this is a test-client change, not a framework parity claim.

GTK typed-folder resolution now checks cancellation after each path lookup, including the final lookup and missing results. On Fedora 45, 43 source-linked acceptance cases pass in managed and strict Native AOT runs, and the showcase's unreadable-folder chooser smoke passes on headless Wayland with source-built presentation assemblies and a test-only PresentationUI dependency entry. The chooser smoke does not reproduce the lookup race; Windows runtime and visual comparison remain unverified.

The shared GTK and Cocoa link resolver now checks cancellation after link metadata, native target resolution and optional candidate resolution; Cocoa selection handling also checks after each directory-existence lookup. On Fedora 45, 89 focused managed cases and 418 source-linked strict Native AOT cases passed, with nine platform-specific or opt-in skips in the latter run. Four new cancellation cases failed against the previous implementation. The showcase's native GTK cancellation and veto/retry smokes passed on headless Wayland with source-built presentation assemblies and a test-only PresentationUI dependency entry; those smokes do not reproduce the lookup race. A filesystem call already in progress remains non-interruptible. Windows runtime, native Cocoa behavior and visual comparison remain unverified.

Unix typed-path parent resolution now checks cancellation after both canonical-path lookups, discarding missing and successful results after abandonment. On Fedora 45, 50 focused managed acceptance cases and 459 strict Native AOT fixture cases passed, with nine skips in the latter. Real GTK folder-name scenarios passed on X11 and headless Wayland, and the showcase cancellation smoke passed under headless Wayland with source-built assemblies and a test-only dependency adjustment; those chooser tests do not reproduce the lookup race. A running filesystem call remains non-interruptible. Windows runtime, native Cocoa behavior and visual comparison remain unverified.

The Cocoa startup-history helper now discards resolved initial and remembered directory hints when cancellation occurs during either lookup. The enclosing preflight already suppressed delivery after cancellation; the helper now also returns no stale candidate. On Fedora 45, 26 managed history cases and 413 source-linked strict Native AOT cases passed, with nine platform-specific or opt-in skips in the latter run. A lookup already in progress remains non-interruptible; actual AppKit, Windows runtime and visual behavior remain unverified.

A Fedora 45 strict Native AOT publish of the `5db97ddf` working checkout failed with 482 analysis-error lines and produced no folder-dialog executable. Managed outputs were retained and native analysis was forced to rerun. Generated enum registrations and expression-serialization converter discovery remain among the failures; see [the AOT smoke notes](../validation/FileDialogs/AotSmoke/README.md) for the configuration and limits. Windows runtime verification remains unavailable.

Document viewer and `Glyphs` dependency-property registrations now use concrete property types. A Fedora 45 strict folder-dialog publish reported 472 analysis-error lines; the four earlier IL2067 warnings and the eight subsequent IL2111 warnings associated with the private helpers were absent. The source revisions and build options differ, so the totals are not a controlled comparison. Thirty-one focused viewer, reader and glyph tests and a fixed-report Wayland showcase smoke passed on Fedora; the Windows WPF showcase cross-built, but Windows execution and full Native AOT support remain unverified.

The private DataGrid registration helpers now propagate their property-type constructor requirements. A Fedora 45 strict folder-dialog publish of a working checkout based on `135a4a85` emitted 470 analysis-error lines and no longer reported the two helper IL2087 diagnostics. No DataGrid helper IL2111 diagnostics appeared. The publish still failed; the revisions and build conditions differ from the earlier run, so the totals are not a controlled comparison. Nine focused grid cases passed on Fedora; Windows execution and full Native AOT support remain unverified.

An independent managed component-model fixture confirms that Fedora .NET 10.0.13 and .NET 11 release candidate do not upgrade a type's default reflection metadata when registration occurs after ordinary property inspection. Registered-only XAML writing after that ordering remains unresolved; see [runtime registration](native-aot-type-registration.md). The fixture does not establish Windows behavior or Native AOT support.

The showcase folder lab resets its `FolderOk` attempt count before validating either GUID, so an invalid new request does not display a previous attempt count. Its Fedora 45 headless Wayland smoke checks both invalid fields and native chooser cancellation with source-built presentation assemblies and a test-only PresentationUI dependency entry. The Windows WPF showcase cross-builds; Windows runtime and visual comparison remain unverified.

After cancellation, the folder lab now labels the dialog's retained `FolderName`, stored-name count and `SafeFolderName` separately from an accepted result. A Fedora 45 headless Wayland smoke cancels a real chooser with a prefilled name and verifies the displayed state using source-built framework assemblies and a test-only dependency adjustment. The Windows WPF showcase cross-builds; Windows runtime and visual comparison remain unverified.

The showcase folder lab's text fields and language and known-folder selectors now expose automation names matching their visible captions. On Fedora 45 headless Wayland, a separate AT-SPI client reads all 11 names and roles using a private bus, stand-in registry, source-built framework assemblies and a test-only dependency adjustment. The 65-case bridge suite passes with GTK's separate automatic bridge disabled in that fixture. A separate real-registry showcase check enables both bridges and finds an RPF text field and the GTK folder-name entry in English and French while the chooser is open. The instrumented Windows WPF showcase cross-builds; real screen-reader use, physical input and Windows execution remain unverified.

The folder lab also displays the names and veto state observed in its most recent `FolderOk` callback. A Fedora 45 headless Wayland smoke observes the rejected multi-selection during a first veto and the allowed selection on retry; separate multiple-selection and cancellation checks pass. The smoke uses source-built presentation assemblies and a test-only PresentationUI dependency entry. The Windows WPF showcase cross-builds, but Windows runtime, physical input and visual comparison remain unverified.

The registered converter helper accepts direct `TypeDescriptor` registration and instance-specific registered providers without requiring an additional RPF registration. Seven source-linked converter cases pass on Fedora 45 in both managed discovery modes and in a strict Native AOT executable. XAML writer property, local-expression and constructor-argument converter lookups use that helper, and registered-only lookup lazily registers the built-in dynamic-resource, single-binding, multi-binding, priority-binding, template-binding and RPF compiled-binding expressions. Writer property enumeration also uses the current instance provider in registered-only mode. Forty non-explicit managed writer cases pass on Fedora 45; an explicit late-registration case remains failing after earlier ordinary metadata inspection. The showcase exercises serialization and a property-provider comparison in a headless Wayland smoke using source-built presentation assemblies and a test-only PresentationUI dependency entry. Full writer or folder-dialog Native AOT support and Windows execution remain unverified.

The XAML writer's null-default collection check now uses the same typed attribute lookup and equality as `AttributeCollection.Contains`. Forty-two non-explicit managed writer cases pass on Fedora 45, including custom attribute indexers and collection-tag decisions, and the showcase serializes a null-default collection in a headless Wayland smoke with a test-only PresentationUI dependency entry. A strict folder-dialog Native AOT publish no longer reports the previous `NeedToWriteExplicitTag` `AttributeCollection.Contains` diagnostic, but still fails on other analysis errors. The Windows WPF showcase cross-builds; Windows execution, the explicit late-registration regression and full Native AOT support remain unresolved or unverified.

The XAML writer discovers dictionary key interfaces through the existing collection-schema registry. Its reflection fallback preserves the normal lookup; registered-only mode requires the exact dictionary type to be registered. Forty-five non-explicit managed writer cases pass on Fedora 45, and the showcase typed-dictionary example passes a headless Wayland smoke using a test-only PresentationUI dependency entry. A strict folder-dialog Native AOT publish no longer reports the writer's direct dictionary interface-scan diagnostic but still fails, including on the enabled schema reflection fallback. The Windows WPF showcase cross-builds; Windows execution, the explicit late-registration regression and full Native AOT support remain unresolved or unverified.

The focused writer suite now also checks array-extension collection-tag decisions for reference covariance, incompatible value and reference arrays, signed and unsigned integer arrays, and nested arrays. Forty-six non-explicit cases pass on Fedora 45 against source-built framework assemblies. WPF 11 source uses CLR array assignability for this decision; the writer's dynamic array-type creation remains a Native AOT diagnostic, and Windows execution remains unverified.

With the existing XAML array dynamic fallback disabled, the writer now uses the exact registered vector type for its array-extension comparison; unregistered element types require registration. The default path retains dynamic array-type creation. Fifty non-explicit managed writer cases passed on Fedora 45, and a separate source-linked strict Native AOT fixture passed two registered-array checks. The showcase array example passed a headless Wayland smoke with source-built presentation assemblies and a test-only PresentationUI dependency entry; the Windows WPF showcase cross-built. A registered-only strict folder-dialog publish still failed with 633 analysis-error lines, with no diagnostic in the new array-type helper; its settings and source differ from earlier publishes. Windows runtime, visual comparison and full Native AOT support remain unverified.

The XAML writer also has an opt-in registered type-attribute path; ordinary `TypeDescriptor.GetAttributes` remains the default. On Fedora 45, 55 non-explicit managed writer cases, three source-linked strict Native AOT cases and a separate default-path side-effect check passed. The showcase's type-attribute comparison passed a headless Wayland smoke with source-built presentation assemblies and a test-only PresentationUI dependency entry; the Windows WPF showcase cross-built. A registered-only strict folder-dialog publish failed with 630 analysis-error lines but no longer reported the three previous writer type-attribute diagnostics. The registered-only path can throw when a provider installed before registration leaves the runtime metadata unregistered; the default path retains that provider. Windows runtime, visual comparison and full Native AOT support remain unverified.

The showcase now includes a fixed-report view for a two-page `FixedDocument` and a two-document `FixedDocumentSequence`, with selection, copy, Find and an accessible-text inspector. A Fedora 45 headless Wayland smoke test exercises reading order, synthetic double-click word selection, Select All across both forms, Find and clipboard copy using source-built framework assemblies and a test-only PresentationUI dependency entry. A Fedora render snapshot was inspected. The Windows WPF showcase cross-builds for .NET 10 and against final WPF 11.0.0 reference packs using the .NET 11 release-candidate SDK with a test-only targeting-pack override; Windows runtime, physical input, Native AOT and cross-platform visual comparison remain unverified. See [fixed-document text limitations](fixed-document-text.md).

Windows open/save dialogs now route through the Shell picker and use the file-dialog event sink, managed selection transaction, and warning presenters. On Fedora 45, 67 synthetic configuration, event, selection and prompt checks passed after the routing change; 15 real-Shell configuration cases and two interactive Windows cases were skipped. A source-backed showcase file-lab smoke subsequently passed under headless Wayland with a test-only PresentationUI dependency entry. The expected close result after a file callback throws is inferred from WPF's shared callback and a WPF 10 folder observation; the WPF 11 open/save oracle has not run. Actual Windows Shell behavior and visual comparison remain unverified.

The WPF 11 file callback oracle and the RPF focused fixture now share an interactive open/save test for a `FileOk` veto followed by cancellation, including restoration of the previous name and filter. Both fixtures build on Fedora 45; the WPF fixture cross-build uses the final 11.0.0 reference packs, and both cases skip on Fedora. Neither implementation has executed this shared test on Windows.

The Windows file-selection transaction reads names and the filter index through supplied Shell readers, applies WPF's managed extension and confirmation checks, and restores state after vetoes or failures. Nine Fedora 45 cases cover fake COM filter-index reads, reentrant state, missing files, confirmations and handler exceptions; these cases do not execute Windows Shell. Seventeen existing managed file-dialog cases, native GTK callback checks on X11 and headless Wayland, and the Wayland file-lab smoke also pass. The smoke uses source-built framework assemblies and a test-only PresentationUI dependency entry. Real Windows execution, callback-result and visual comparisons remain outstanding.

The Windows file-dialog setup passes the default extension, filter pairs and selected filter index to the Shell in WPF 11 order, releasing the temporary native strings on success or failure. On Fedora 45, 32 fake COM configuration cases pass and 15 cases requiring real Windows Shell items are skipped; 17 managed file-dialog cases and the Wayland file-lab smoke also pass. The smoke uses source-built framework assemblies and a test-only PresentationUI dependency entry. The fake tests cover empty filter fields, embedded NULs, native setter failures and a reentrant index change. Both the framework and focused fixture build with no warnings or errors. Native Shell execution, file-result handling, callback behavior and visual comparison remain to be checked on Windows.

WPF 11 open and save configuration also skips an unresolved unpaired-surrogate
custom place and uses the existing prefix of a NUL-terminated place. The RPF
Windows backend matches the fake-COM oracle, and the GTK file-place probe now
uses the same rules; focused managed cases pass on Windows and Fedora. The native
GTK file chooser has not yet been re-tested for this change. See [custom-place
evidence](../validation/FileDialogs/MixedCustomPlaces.md).

The Windows Shell folder implementation's common setup also accepts open/save models and maps their distinct Shell option flags. On Fedora 45, 25 fake COM configuration cases pass and 15 real-Shell cases are skipped; 17 file-dialog and five folder-dialog managed cases and the Wayland file-lab smoke also pass. The smoke uses source-built framework assemblies and a test-only PresentationUI dependency entry. The framework and focused fixture build with no warnings or errors. Windows Shell execution, file filters, result handling, callback behavior and visual comparison for the native file backend remain outstanding.

File-dialog filter setters now count separators without allocating an array and substring for every field, following the [WPF 11 implementation](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialog.cs). Fedora 45 runs 17 focused file-dialog cases and seven shared managed contract cases, including large-filter allocation and empty-field validation; the allocation regression fails against the previous framework. The showcase file lab passes its Wayland smoke using freshly built framework assemblies and a test-only PresentationUI dependency entry. The shared WPF 11 fixture cross-builds but has not run on Windows; native chooser behavior and visual parity are not established by these checks.

The interactive [folder ACL oracle](../validation/COHORTS.md) now also targets the exact WPF 11.0.0 reference packs and runtime, so the WPF 10.0.13 permission observation can be repeated against the required baseline. Both oracle targets cross-build on Fedora 45 with their TUnit adapters registered; WPF 11 execution requires an interactive Windows host and remains pending.

GTK and Cocoa folder acceptance now permits an existing directory without enumeration access, following a [WPF 10.0.13 probe](../validation/COHORTS.md) that accepted a folder with denied enumeration and traversal. On Fedora 45, 83 source-linked cases pass in managed and Native AOT builds; unprivileged native GTK tests pass on X11 and headless Wayland for direct and symbolic-link selections with both validation and dereference settings. The Wayland showcase accepts a mode-000 folder and reports one `FolderOk` event. A separate WPF probe rejected a sharing-locked folder; POSIX permissions and Windows sharing are distinct. Windows runtime, native AppKit and physical-input verification remain pending.

GTK and Cocoa folder acceptance now reject links whose targets become overlong during resolution, including direct `PathTooLongException` failures. Linux and macOS use different native error numbers for this condition. Sixty-six source-linked cases pass on Fedora 45 in managed and Native AOT builds, including real Linux link-target changes and simulated macOS error mapping; the existing unreadable-folder showcase smoke passes with rebuilt assemblies on headless Wayland. The overlong-target race was not reproduced in a live chooser, and Windows and native macOS behavior remain unverified.

The Cocoa folder-selection acceptance probe now rejects link targets that become cyclic or inaccessible during resolution, while preserving unrelated errors. It distinguishes the Linux and macOS symbolic-link loop error codes. On Fedora 45, 35 source-linked cases pass in managed and Native AOT builds, including a real Linux link changed into a cycle and simulated macOS error-code mapping. The platform assembly builds on Fedora; Windows and native macOS behavior remain unverified.

GTK folder acceptance rejects the selection when a selected link becomes cyclic or inaccessible between its existence check and link resolution, rather than propagating those expected filesystem errors. Other I/O errors still propagate. On Fedora 45, source-linked acceptance cases pass in managed and Native AOT builds, including a real link changed into a cycle. The race was not reproduced in a live chooser, and Windows and macOS behavior remain unverified.

The shared folder-dialog fixture now selects .NET 11 early enough for TUnit registration. It cross-builds against the exact WPF 11.0.0 reference packs, and all 13 cases pass on Fedora 45 .NET 11 release candidate against previously source-built RPF dependencies. This run does not execute WPF or RPF on Windows or exercise a native chooser; see [the fixture](../validation/COHORTS.md).

The showcase file lab accepts an initial filter index for both open and save dialogs. Its Fedora 45 headless Wayland smoke verifies that the open chooser returns index 2 and the save chooser returns index 1, and that non-numeric input reports an error and clears the prior save action without clearing the open selection. The smoke uses source-built framework assemblies with a test-only PresentationUI dependency entry. The WPF showcase cross-builds; Windows execution and visual comparison remain unverified.

GTK open/save dialogs now close after a throwing `FileOk` handler while restoring the previous names and filter index. Fedora 45 managed tests and X11 and headless Wayland GTK tests cover both dialogs; a Wayland showcase smoke checks that the failure is displayed without enabling stale actions, using source-built framework assemblies and a test-only PresentationUI dependency entry. This result is inferred from WPF's shared callback and an observed WPF 10 folder-dialog outcome; the [WPF 11 open/save oracle](../validation/COHORTS.md) cross-builds but has not run on Windows. Windows runtime behavior and visual comparison remain unverified.

The showcase file lab exposes name validation and the save write-access test, with both enabled initially. A Fedora 45 headless Wayland smoke test checks their initial and disabled configuration before exercising the chooser; the test used source-built framework assemblies with a test-only PresentationUI dependency entry. The WPF showcase cross-builds, but Windows execution and visual comparison remain unverified.

A [shared managed open/save contract fixture](../validation/COHORTS.md) covers defaults and reset, names, filters and extensions, English diagnostics, event subscribers and streams. Its six cases pass on Fedora 45 against freshly built RPF source on .NET 10.0.13 and .NET 11 release candidate; the same source cross-builds against WPF 10.0.13 and 11.0.0 reference packs. Windows execution remains pending; this fixture does not exercise native chooser or visual behavior.

The showcase file lab clears the corresponding previous read or write selection before validating a new chooser configuration. This prevents an invalid filter from leaving a stale write target enabled while preserving an unrelated open selection. English and French Fedora 45 Wayland smoke tests cover both invalid open and invalid save attempts; the Windows WPF showcase cross-builds, while Windows execution and visual comparison remain unverified.

When `CheckFileExists` rejects a missing file with a valid parent, RPF now uses WPF 11.0.0's localized file-not-found message. Fourteen Fedora 45 managed file-dialog cases and 16 focused Native AOT resource cases pass. English and French Wayland showcase tests remove a selected file after the GTK accept response, inspect and dismiss the warning, and verify that `FileOk` does not fire. GTK's earlier validation and other path errors can still differ; physical input and Windows runtime behavior remain unverified.

Save creation and overwrite confirmations now use WPF 11.0.0's localized message resources and include the selected path. Twelve Fedora 45 managed file-dialog cases and 12 focused Native AOT resource cases pass; English and French showcase smokes inspect both real GTK prompts, reject them and cancel. The resource fixture also covers French-Canadian fallback and Japanese. GTK button captions, full visual parity, physical input and Windows runtime behavior remain unverified.

File-dialog invalid-filter, invalid-filter-index and empty-file-name exceptions now use localized WPF resource strings. The neutral strings and 13 translations match WPF 10.0.13 and 11.0.0 source resources for these keys. Fedora 45 managed dialog tests and a focused Native AOT resource fixture cover English, French, French-Canadian fallback and Japanese; the file lab displays the invalid-filter message in English and French in headless Wayland smoke tests. Windows runtime and other file-dialog diagnostics remain unverified.

The showcase includes an open/save file chooser lab with filters, extension completion, multiple selection, confirmation, common item options, `FileOk` veto and explicit read/write stream actions. On Fedora 45 under headless Wayland, a synthetic GTK smoke test checks option configuration, invalid-filter feedback, open/save cancellation and acceptance, a veto followed by cancellation, displayed safe names, and that selection leaves the save target uncreated. It then reads the fixture and explicitly creates and replaces the temporary save target. RPF open/save dialogs currently use GTK even on Windows and macOS and do not apply `ForcePreviewPane`; Windows WPF showcase cross-builds do not verify those RPF paths. Windows runtime, physical input and visual comparison are unverified. This demonstration does not complete the folder-dialog inventory entry.

GTK and Cocoa now recognize the Contacts custom-place identifier using an existing `Contacts` subdirectory of the Unix user profile. Fedora 45 managed tests cover existing, missing, unavailable and relative-profile cases for both preparation paths, and a headless Wayland showcase smoke test observes the GTK shortcut. This is a Unix convention rather than Windows known-folder redirection; native AppKit and Windows runtime behavior for this change remain unverified.

The shared directory-hint resolver now discards an existence result if cancellation is observed after the lookup, including both found and missing results. On Fedora 45, 16 source-linked root-probe tests and 90 related GTK hint and Cocoa preflight tests pass in managed and Native AOT builds. The showcase's Wayland retry, multiple-selection and cancellation smokes also pass with freshly built framework and platform assemblies. The probes already suppress publication after closure; this additional boundary does not interrupt a blocked filesystem call. Windows runtime and native AppKit execution for this change remain unverified.

The showcase folder lab displays the number of `FolderOk` attempts per chooser session and can veto just the first attempt so that the user can retry. An unprivileged Fedora 45 headless Wayland smoke test verifies a veto followed by an accepted two-folder selection and an event count of two. Another accepts a mode-000 directory and checks that the event count is one. An accepted multiple-selection smoke test checks for one event. These tests use synthetic GTK responses; they do not verify physical input or Windows runtime behavior.

The shared folder existence check discards a result when cancellation is observed after the lookup. A filesystem call already in progress cannot be interrupted; native AppKit cancellation and Windows runtime behavior remain unverified.

The folder chooser showcase now offers all 17 `FileDialogCustomPlaces` presets as well as a user-entered GUID. Its Fedora 45 headless GTK smoke test checks every preset's GUID and reset behavior; the Windows WPF showcase cross-builds. This does not verify native placement for every known folder, Windows execution or visual parity.

The folder chooser showcase accepts an optional known-folder GUID alongside a literal custom place, validates the entry and clears it on reset. Four folder-demo tests and the Fedora 45 headless GTK cancellation smoke test pass; the Windows WPF showcase cross-builds. A separate isolated Fedora test verifies that the production application-data known-folder mapping and a literal place appear in GTK's native shortcut list in order on both headless Wayland and X11. Other known folders, visible labels, Windows execution and visual parity remain unverified.

The folder chooser showcase preserves nonempty whitespace-only custom-place paths rather than discarding them. Three folder-demo tests and the Fedora 45 headless GTK cancellation smoke test pass, including configuration of such a path. On both headless Wayland and X11, GTK's native shortcut list contains a real directory named with one space after resolving the relative custom place; the test does not check its visual label. The Windows WPF showcase cross-builds, but Windows execution remains unverified.

The folder chooser showcase now displays the `CommonDialog.Tag` value retained by `OpenFolderDialog.Reset` and distinguishes that retained application data and veto setting from the cleared folder name. Its Fedora 45 headless GTK cancellation and programmatic multi-selection smoke tests pass, including the reset checks; the Windows WPF showcase cross-builds but has not been run for this change. This does not complete the folder-dialog inventory entry.

Compiled `KeyBinding` entries now receive their properties individually, supporting empty or omitted commands and unmodified keys. `InputBinding.Command` accepts null, `KeyBinding` retains incomplete gestures after property changes, and command routing skips gesture evaluation for unassigned bindings, following WPF's [input binding](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/InputBinding.cs), [key binding](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/KeyBinding.cs) and [binding collection](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/InputBindingCollection.cs) implementations. Thirty-three compiler tests, 24 routed-command tests and the showcase scenario passed on Fedora 45; the prior core failed the command-clearing regression. The WPF comparison fixture and showcase cross-build, but Windows runtime, physical input, reentrant gesture mutation and visual comparison remain unverified.

The portable XAML compiler accepts unqualified and namespace-qualified command literals on supported command sources, `CommandBinding` and `KeyBinding`. It emits the additive `RPF.CompiledCommandResolver`, which uses `CommandConverter` and registers a resolved owner's public static metadata. Thirty-two compiler tests and four registered-only runtime tests passed on Fedora 45; the showcase's slider, custom command binding and key binding passed under headless Weston. The WPF showcase cross-builds. The strict Native AOT publish of `validation/CommandConverterAot` passes on Linux; the Windows runtime and Windows and macOS publications remain unverified.

`CommandConverter` resolves the public `Slider` and `ScrollBar` command members without registered reflection metadata. Twenty-four focused converter and runtime XAML tests passed on Fedora 45, including a registered-only XAML case; the new regression test fails against the prior framework. The showcase exercises a slider command through `x:Static`, and the Windows WPF comparison fixture cross-builds. The portable compiled-XAML compiler supports ordinary command-name strings for supported command sources and binding entries, subject to the limitations below. Windows runtime, visual comparison and Windows and macOS Native AOT publications remain unverified.

`RelativeSource.Self` bindings on mutable `Freezable` targets resolve to the target rather than its inheritance-context data source. Thirty-eight nonvisual binding tests and thirteen Freezable two-way tests passed on Fedora 45, including self-binding source updates and explicit write-back. The showcase switches between images through a self-bound Freezable and passed its headless gallery smoke test; its Windows WPF target cross-builds. Other nonvisual contextual selectors, Windows runtime behavior and visual comparison remain incomplete or unverified.

Compiled `ColorConvertedBitmapExtension` markup accepts a single quoted argument and decodes markup escapes in quoted and unquoted arguments. Unquoted boundary whitespace is trimmed, following WPF's markup parser; quoted whitespace is retained. The compiler rejects unescaped commas and equals signs, which WPF treats as markup delimiters; separate WPF build fixtures accepted an escaped comma and rejected both unescaped cases. `Image.Source` and `ImageBrush.ImageSource` accept nested `x:Static` members and string or `x:Type` `StaticResource` keys, including named argument forms; string resources accept WPF's `System` CLR namespace form. Keyed brushes look in their own dictionary before enclosing lexical element scopes. On Fedora 45, 218 color-bitmap and 53 static-member regression cases passed, and the gallery smoke test verified a static-member image and template brush; the Windows WPF showcase cross-builds, but Windows runtime and visual comparison remain unverified. Other markup forms and resource lookup edge cases remain incomplete or unverified.

`ColorConvertedBitmapExtension` now uses the decoder's first `BitmapFrame` as the format-conversion source, matching the published [WPF implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ColorConvertedBitmapExtension.cs). Thirty-six Fedora 45 tests cover file, package, HTTP, GIF and component-resource cases, including the source chain; the showcase's bundled profile example passed under headless Weston. The Windows showcase and shared WPF oracle cross-build, but Windows runtime and visual comparison remain unverified. Other decoding and conversion behavior remains incomplete.

`ColorConvertedBitmapExtension` uses WPF's English and thirteen published translated resources for missing image, missing profile, invalid syntax and missing `IUriContext` diagnostics; the last includes the runtime subclass name. All 52 translated strings match WPF source; 23 Fedora 45 imaging tests cover French, Czech and fallback, and the packaged showcase contains all thirteen satellite assemblies and passes its profile gallery smoke test. The shared WPF fixture cross-builds, but Windows runtime verification remains incomplete. Resource fallback and available translations depend on deployed satellite assemblies.

`CornerRadiusConverter` and `ThicknessConverter` accept culture-specific grouping in numeric components, and thickness components consisting only of a supported unit parse as zero, following the WPF [corner-radius](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/CornerRadiusConverter.cs) and [length](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/LengthConverter.cs) parsers. Thirty-three focused converter tests and the showcase scenario passed on Fedora 45. The WPF oracle includes German grouping and bare-unit examples and cross-builds, but Windows runtime and visual comparison remain unverified.

`Thickness.GetHashCode()` now combines the four sides directly, matching the [WPF implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Thickness.cs). Two hash tests and the 57-row showcase scenario passed on Fedora 45, while the Windows showcase and oracle cross-built. Windows execution and visual comparison remain unverified.

`CornerRadiusConverter` now accepts WPF numeric inputs, advertises and creates four-corner instance descriptors, and follows WPF validation for these conversions. Four focused converter tests and 15 existing geometry converter tests passed on Fedora 45; the 56-row showcase scenario passed under Weston. The WPF showcase and oracle cross-built, but Windows runtime execution and visual comparison remain unverified. The implementation follows the [WPF converter source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/CornerRadiusConverter.cs); other corner-radius behavior remains subject to parity verification.

`Thickness.ToString()` now uses invariant WPF length text, and `ThicknessConverter` parses and formats NaN lengths as `Auto`, including culture-specific separators. The behavior follows the WPF [thickness](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Thickness.cs) and [length converter](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/LengthConverter.cs) sources. Twelve converter tests and the 54-row showcase smoke scenario passed on Fedora 45; the Windows WPF showcase and oracle cross-built. Windows runtime testing and visual comparison remain unverified.

`Thickness` now declares the WPF localization category and unreadable setting, as in [WPF source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Thickness.cs). Two reflection and component-model tests passed on Fedora 45, and the showcase reports the metadata in its edge-case view; its 52-row Weston smoke check passed. The Windows showcase and WPF oracle cross-built, but Windows execution and visual comparison remain unverified.

On 19 November 2026, the `net10.0` Presentation suite built from source at `5e0e9e76` and ran as an unprivileged user on Fedora 45 under headless Weston: 16,860 passed, none failed and 72 were skipped. The skips include Windows-only cases and Linux tests requiring separate opt-in or isolation. An initial root run failed the read-only file probe because root bypasses its permissions; the unprivileged run used readable generated fixtures and a private temporary directory. This run does not establish Windows runtime coverage, physical-input behavior, visual parity or complete WPF parity.

The `net10.0` Skia suite subsequently passed all 1,166 tests without skips on Fedora 45 under unprivileged headless Weston, using the source-built framework at `8328e985` and installed DejaVu, Liberation, Noto, Adwaita, Carlito, Inter and Source Serif fonts. The RichTextBox rendering test now observes the document view inside `PART_ContentHost`, and the small-caps test uses Source Serif 4, whose `smcp` substitution was independently confirmed with HarfBuzz; Fedora's Inter 4.1 did not substitute that glyph. Earlier runs lacked required fonts or writable generated test output. This is not a current WPF screenshot comparison, Windows runtime verification or complete visual parity.

The separately opted-in native file-dialog scenario and keyboard/mouse multi-selection, Ctrl-deselection, empty-selection and cleared-name scenarios subsequently passed on Fedora 45 with native GTK on both private Xvfb/X11 and nested Weston/Wayland, with no skips. These runs reused the source-built `5e0e9e76` test assembly; nested Wayland input was server-injected. See [native dialog verification](../validation/FileDialogs/README.md) for setup and limits.

The previously skipped GTK recent-item launch cases passed on both private Xvfb/X11 and headless Weston/Wayland on Fedora 45 (six tests per backend, no skips). Seven generated binding and selector cases also passed with `RPF.ReflectionFallbackEnabled` disabled at process startup. These runs reused the source-built `5e0e9e76` `net10.0` test assembly and do not establish full trimming, Native AOT, Windows runtime or visual parity.

The showcase folder lab now exercises `OpenFolderDialog.Reset`, displaying restored options while retaining its `FolderOk` veto choice. A Fedora 45 Weston smoke test checks invalid client GUID handling and reset values, then opens and cancels a native GTK chooser; the Windows WPF showcase cross-builds, but Windows execution and visual comparison for this change remain pending. This does not complete the dialog inventory entry.

The folder lab also displays the first path and safe names after acceptance. Fedora 45 Weston smoke tests check a supplied single-folder result, native GTK cancellation, and accepted two-folder paths and safe names after programmatic GTK selection. Physical input, Windows execution and visual comparison of this display remain unverified.

The managed folder-dialog fixture now also checks all reset options and null text and custom-place assignments. All thirteen shared cases pass against a fresh RPF source build on Fedora 45, and the expanded WPF fixture cross-builds; the two new cases have not yet run on Windows. See [the managed contract fixture](../validation/COHORTS.md).

Navigation journaling saves the state of `IProvideCustomContentState` content (or the one set in `Navigating`) in the journal entry and replays it after `Navigated` when the entry is navigated to; the state type is not checked for serializability and the state stays in the entry after the replay.

The portable SDK now generates a synchronous STA process entry point while waiting for asynchronous shutdown. An executable entry-point test passes on Windows and Fedora 45; with a freshly built compiler and locally packaged framework, the Windows dashboard opened and cancelled a real Shell folder picker. This does not establish full dialog parity or verify the packaged framework against the current source.

Eleven managed `OpenFolderDialog` cases covering names, options, reset, snapshots and event behavior match WPF 11.0.0 on Windows and pass against a fresh RPF source build on Windows and Fedora 45 (using copied portable binaries and the available .NET 11 release-candidate runtime). They do not exercise a native chooser or establish complete dialog behavior; see [the focused fixture](../validation/COHORTS.md).

At `ba3e7add`, all 13 expanded managed folder-dialog cases passed against a fresh Fedora 45 source build targeting .NET 10. This run did not exercise a native chooser or Windows runtime.

GTK folder recent-item registration waits responsively for launch identity for up to 250 ms before using its fallback. A later identity attempt gets a fresh wait, while repeated acceptances during one stalled attempt do not. Controlled native X11 tests cover completion during the wait and a stalled reader; deterministic coordinator tests pass on Windows and Fedora 45. The fallback can still omit host arguments, and Wayland, macOS and full Native AOT remain unverified for this change; see [dialog limitations](file-dialogs.md).

Nested GTK recent-item acceptances retain their own deadlines across identity retries, and the coordinator rechecks the reader after registration callbacks. Portable tests cover expiry, reentry and registration failure; the nested timing cases have not yet been exercised with a native chooser.

GTK recent-item capacity flushes reserve the triggering acceptance before invoking older registrations, preventing a reentrant acceptance from overtaking it. A cancelled flush boundary no longer skips older live selections. Portable tests cover ordering, cancellation and input snapshots on Windows and Fedora 45, and the source-linked coordinator fixture passes as Linux Native AOT. A controlled Fedora X11 test seeds a full queue and accepts real outer and nested GTK choosers while exercising native registration. The 64-path pending queue remains bounded, but active reentrant calls can retain additional snapshots on their stacks; native owner-close cancellation, native Wayland and macOS, and full-framework Native AOT remain unverified.

Fedora X11 also verifies controlled cancellation of the seeded capacity boundary during native outer and nested chooser flow. GTK folder selection now composes a dialog and chooser widget so RPF applies acceptance and recent-history policy before registration, including for a synthetic stock accept response. Native X11 tests cover Select, RPF name-entry Return and GTK location-entry Return after a conflicting selection, plus synthetic activation and cancellation; private KWin Wayland tests cover rooted-tree and nested capacity behavior. A subsequent XTest file-list Return/double-click test verifies navigation before explicit Select, event veto and history, matching the observed Windows WPF and RPF-hosted Shell example. This server-injected input is not physical hardware; arbitrary input routes and owner-close boundary cancellation remain unverified. No new framework mismatch was demonstrated; see [composition verification](../validation/FileDialogs/CompositionVerification.md) and [file-list input verification](../validation/FileDialogs/FileListInputVerification.md).

Custom `ShaderEffect` cloning has an additive exact-type constructor registry; managed clone tests pass on Windows and Fedora 45, and a source-linked native registry fixture passes on both platforms. Full-framework Native AOT publication still fails in generated XAML metadata paths. See [the focused verification](../validation/ShaderEffectAot/Verification.md).

Native file-list keyboard range and select-all multi-selection now have focused X11 and nested Weston Wayland-seat verification, including exact selection, acceptance, veto, cancellation and recent-history membership. Windows WPF and RPF-hosted Shell examples return the expected two-folder selection. The nested Wayland test receives server-injected keys through its compositor host; it does not establish physical hardware or ordinary KDE-seat behavior. No new framework mismatch was found, and arbitrary input routes, native macOS and full-framework Native AOT remain unverified; see [multi-selection verification](../validation/FileDialogs/MultiselectVerification.md).

Native X11 and nested Weston Wayland file-list mouse Ctrl-click and Shift-click selection now have focused acceptance, veto, cancellation and recent-history verification. The private compositor delivers server-injected XTest host events to the native Wayland GTK pointer seat; this does not establish physical hardware or ordinary KDE-seat behavior. No production mismatch was demonstrated; other mouse gestures, native macOS and full-framework Native AOT remain unverified; see [mouse multi-selection verification](../validation/FileDialogs/MouseMultiselectVerification.md).

Ctrl-click removal of either endpoint from a proven native two-row selection now passes focused X11 and nested Weston Wayland tests, including retained-path results, veto rollback, cancellation and recent-history absence for removed items. Windows WPF/RPF examples return the expected result after keyboard Ctrl+Space removal; the Fedora example exercises synthetic Ctrl-click. Final-row tests independently prove an empty raw GTK selection while the name entry retains the last child, which explicit Select accepts; veto, cancellation and history pass on X11 and native Wayland. The Windows retained-name comparison does not independently prove the raw Shell selection was empty. No product mismatch was found. Other toggle sequences, physical hardware and full parity remain unverified; see [deselection verification](../validation/FileDialogs/DeselectionVerification.md) and [empty-selection verification](../validation/FileDialogs/EmptySelectionVerification.md).

Focused Ctrl+A/Backspace clearing after final-row deselection now has native X11 and nested Weston Wayland tests: the raw list remains empty, the entry becomes empty, and Select accepts the current directory with correct veto, cancellation and history. Windows WPF/RPF examples show the same result after keyboard Ctrl+Space and clearing, although their raw Shell selection was not independently inspected. No new framework mismatch was found; see [cleared-name verification](../validation/FileDialogs/ClearedNameVerification.md).

The portable `Calendar` and `DatePicker` now have initial default templates and are exercised together in the maintenance planner. Their focused comparisons cover basic month, year and decade presentation, selection, blackout dates, template precedence and picker interaction. This is not complete parity: calendar drag and keyboard selection, right-to-left presentation, platform theme artwork, popup lifecycle and broader accessibility behavior still require verification or implementation. See the [calendar presentation tests](../validation/COHORTS.md) and [date-picker presentation tests](../validation/COHORTS.md).

A Windows-hosted `net10.0-macos` cross-build of the presentation framework, using already-built portable dependencies, remains blocked by trimming-analysis errors in reflection-based markup and generated registrations. The media-player type collision found earlier in that build has been corrected; this does not establish macOS compilation or Native AOT support.

GTK preserves a typed folder-name intent across tested delayed startup notifications, including while acceptance validation is pending, provided the entry, folder, meaningful selection and tree intent remain unchanged. Tests cover edits, selection and navigation invalidation and the delayed startup scenario on X11 and headless Weston Wayland. A gated GTK 3 test also covers an invalid startup file followed by a later visit to the same path as a directory. Its busy-cursor and mount-wide request-count witnesses are GTK implementation-specific and do not identify individual requests. Headless Wayland has no physical input seat. Changed-hint selection precedence and native Shell timing remain unverified.

Cocoa's shared folder acceptance worker rechecks dereferenced directory targets before publishing a selection; a missing target or Unix ENOENT/ENOTDIR during link resolution invalidates the selection. Windows and Fedora managed and source-linked Native AOT tests cover this conservative behavior, but native Cocoa execution and equivalent WPF Shell race timing remain unverified. A target may still change after the recheck, and undereferenced selections retain their existing behavior.

The BAML deferred-content reader explicitly selects the System.Xaml node writer where the WPF markup writer is also in scope. The existing BAML suite passes on Windows and Fedora; this compile correction does not complete BAML behavior.

Storyboard clock snapshots retain tested explicit target references, including cloned mutable Freezable targets, and resolve tested single dependency-property path parameters. Focused tests compare these cases with Windows WPF 10.0.14 and run on Windows and Fedora 45; broader property paths, animation behavior and Native AOT remain incomplete or unverified.

A WPF 10.0.13 local-folder probe showed that opening a child after editing the folder entry replaces the edit with the child's name. GTK tests observe the same result after a native folder request on X11 and headless Wayland; they do not simulate physical input. See `validation/FolderEditNavigationOracle` for the WPF probe.

Windows folder setup samples the live default-directory hint after resolving the initial Shell item, matching WPF's order. Synthetic reentrant resolver tests cover changes in both directions; real Shell reentrancy during parsing remains unverified.

Unix folder-history files open in nonblocking mode so a FIFO without an available writer cannot indefinitely occupy a startup worker. Linux FIFO behavior is covered by isolated tests; native macOS execution remains unverified. Path lookup and regular-file I/O can still block, and nonblocking mode does not guarantee prompt completion for every filesystem or device.

GTK and Cocoa folder-history reads check for cancellation between bounded stream reads, so an abandoned partial read does not start another read. A filesystem open or read already in progress cannot be interrupted; native Cocoa behavior remains unverified.

Windows folder-dialog custom-place installation handles the `ArgumentException` family from the Shell call as WPF does, while propagating other failures. Synthetic COM tests cover an argument-exception subclass; whether the Windows Shell returns that HRESULT in practice is unverified.

Collection-view registration now discovers non-null compile-time constants in direct collection initializers, including built-in numeric and enum conversions. Generator tests and registered-only real-view tests cover representative cases on Windows and Linux, with a Windows WPF oracle and an isolated Linux Native AOT registry fixture. Runtime-supplied items and user-defined conversions still require explicit registration when reflection fallback is disabled; this does not complete the folder-dialog entry or establish full-dialog Native AOT support.

GTK open and save file-dialog custom places resolve Unix parent components on bounded workers before owner-thread installation; missing intermediates are omitted and final links are retained. X11 and headless Wayland tests exercise pending shortcut cancellation and traversal. Running filesystem calls cannot be interrupted and the worker pool is shared with folder shortcuts. X11 and headless Wayland tests cover live-list mutation, property replacement, cancellation and resolver-failure precedence during a wait; mutation can invalidate enumeration, and WPF Shell reentrancy is unverified. Windows Shell comparison remains incomplete.

GTK folder tree acceptance retains an affirmative response during slow filesystem validation and starts its bounded native-navigation wait only after a valid target is known. Controlled Windows and Linux tests cover slow, invalid, cancelled and superseded validation; native X11 and headless Wayland tests cover surrounding navigation behavior. Filesystem calls already running cannot be interrupted, and native Windows Shell timing remains unverified.

A strict Linux Native AOT folder-dialog publish from `bf4a231c2` still fails; a repeat native analysis emitted 421 analysis-error lines and produced no executable. Descriptor special-method discovery remains among the diagnostics, including provider-projected types and nonpublic method lookup that require WPF-compatible handling.

With registered descriptor convention lookup and generated known-empty registrations applied to that source snapshot,
the strict publish emitted 417 analysis-error lines and no longer reported the four special-method lookup diagnostics.
The isolated registry fixture passes under Linux Native AOT, but the full folder-dialog publish still fails and native
macOS execution remains unverified. Provider projections must be registered by exact type identity.

Attached-accessor provider inputs can now be registered for Native AOT, including generated registrations for
directly named dependency-property owners and value types. A strict Fedora publish on a `91564a5d5` source snapshot
emitted 417 analysis-error lines before this change and 415 with it applied; the two accessor-input diagnostics were
absent, but the full publish still failed. The complete attribute path and dynamic type registration remain incomplete.

Attached descriptor value-type attribute lookup now uses the same registered provider input. On a clean `e449740f5`
Fedora snapshot, strict analysis emitted 415 errors before this change and 414 after rebuilding with it; the former
attribute-input diagnostic was absent, but no dialog executable was produced. Runtime `AttributeProvider` type-name
and member resolution and full Native AOT descriptor behavior remain incomplete.

Registered-only attached attribute-provider expansion now accepts explicit exact name-to-type or known-missing
registrations, preserving runtime first-member ordering and one-level imports. A strict Linux Native AOT registry
fixture passes; dynamically supplied mappings still require registration and the full descriptor has not been
verified under Native AOT. A Fedora dialog analysis on a clean `b026a1df6` snapshot reported 414 errors before and
after this change and produced no executable.

XAML assignment-handler types can now be registered explicitly for a registered-only Native AOT path. The Linux
source-linked Native AOT fixture passes, while real-schema tests pass on Windows and Linux. A default Fedora dialog
publish still reports 414 analysis errors and produces no executable. Generated handler registration covers statically discovered schema owners and directly constructed XamlType owners with declared or inherited handler attributes; generator tests also cover runtime-forwarded attributes with competing same-name assemblies; custom-provider and dynamically selected owners still require explicit registration.

GTK forced hidden-file visibility now retains later observed shared-preference changes, including observed round trips, after a chooser toggle;
if the chooser changes last, its choice is retained. Isolated X11 and headless Wayland tests cover both orders.
Same-value writes, coalesced notifications and changes racing the final sample can remain unobservable.

GTK open and save file-dialog directory and filename hints also use filesystem-aware parent traversal, retain hint precedence and allow a new save filename. Native X11 and headless Wayland tests cover initial and default directories and absolute and relative filenames; filesystem work remains synchronous and Windows Shell comparison is incomplete.

GTK file dialogs resolve navigation roots through the filesystem and expose a supplemental tree without restricting initial folders, navigation or selection. A pending root probe presents a cancellable chooser, and its result is discarded after cancellation; an already-running filesystem call may remain blocked. X11 tests cover Escape and Return with a prefilled filename during the wait; Wayland keyboard delivery remains unverified. WPF 10.0.13 open/save probes and X11 and headless Wayland tests cover outside initial folders, navigation and selection; broader Shell namespace behavior remains incomplete.

GTK file dialogs also retain the startup keyboard guard for a Return held across root-probe completion. X11 tests cover repeat and focus transitions; unavailable event timestamps and releases outside the chooser remain limitations when reconciliation is unavailable or has not yet run.

GTK folder acceptance can complete alongside a continuously ready normal-priority GLib source, while queued X11 keyboard cancellation and a queued native Cancel callback remain effective in focused tests. Higher-priority source starvation and unread Wayland input ordering remain unverified or incomplete.

X11 and headless Wayland tests also cover cancellation and a captured chooser failure dispatched from inside the completion source's nested native iteration, including selection preservation and chooser recovery. Windows WPF probes of an unset `ClientGuid` observed the supplied default folder, or Documents without a default, after a previous acceptance in the same process and in separate processes sharing one executable and application identity; broader Shell history scope and timing remain incomplete.

Collection-view item-type inference follows WPF's interface-name matching and stops at an
`ICustomTypeProvider` item contract, while continuing past an `object` contract. Native AOT
collection metadata discovery and representative-item behavior remain incomplete.

For `ListCollectionView.AddNew`, representative items now use their runtime type or their
`ICustomTypeProvider` type without consulting a `TypeDescriptor` reflection provider. Constructor
discovery samples the projected view when filtering, sorting or grouping is active and caches the
first known type's constructor result, including a missing constructor. A Windows WPF 10.0.13 probe
and Windows and Linux tests cover provider redirection, custom types, filtering and constructor cache
behavior. Generic interface inference and Native AOT constructor discovery remain incomplete.
For synchronized views, representative selection now uses the owner-thread shadow while
source changes are queued. `CanAddNew` notifications for additions, replacements and resets are
raised before the shadow update when no item type has been cached. A Windows WPF 10.0.13 probe and
managed tests cover queued additions, removals, replacement callbacks and `AddNew` before replay;
grouped and sorted-group replacement callbacks were also checked. Nested pending drains leave an
enclosing replay batch with its owner and process only newer queued changes. A reset notification
clears newer pending changes without cancelling a detached batch; an explicit queue clear still
cancels it. Windows WPF 10.0.13 probes and managed tests cover owner and worker resets and explicit
clearing during replay. Owner notifications
run inline when no newer changes are pending, and an insertion beyond the replay shadow throws.
Windows WPF 10.0.13 probes and managed tests cover a nested `AddNewItem` followed by the queued
insert and removal, invalid insertion indexes, and edit cancellation with an unreplayed tail.
After an edit-cancellation failure, the covered unshaped removal exposes the changed shadow while
retaining its prior currency, as in the native probe. After a nested clear or refresh in a
constructor capability callback, the covered in-flight add, replace or reset continues against
the new shadow, including WPF's range failures, duplicate occurrences, source-absent items and
original replacement payload. A nested clear still discards an unprocessed queue tail. Native WPF
10.0.13 probes and managed tests cover these unshaped cases. Detachment releases the public source
reference, continues already queued changes, and ignores later source notifications; the covered
unshaped callback and detached-operation exceptions match native probes. Live item observations
also remain active after detach. WPF 10.0.13 probes and managed tests cover individual sorting,
filtering and grouping modes, queued sorting work and a queued insertion, including the different
registered and unregistered filtering results. A managed lifetime test also checks that these
retained observations do not root an abandoned detached view. Combined sorting, filtering and
grouping with a shared observed property now preserves the covered native filter transitions and
group notifications before and after detach. For transaction-free live-sorted resets, observer
retirement now follows the WPF 10.0.13 probes: callbacks see the old list with current position -1;
detachment, nested refresh, nested addition and a throwing removal preserve the tested notification
and failure states for registered and unregistered sources. Empty live resets publish the currency
cycle, and refresh retains the old current reference when an equal replacement is found. A reset
with an active edit now cancels it before the currency transition and observer retirement; native
WPF probes and managed tests cover detachment from observer removal and nested refresh or detach
from cancellation, with and without synchronization. For ungrouped live-sorted resets during an
active add, the covered removed and surviving pending-item cases retain the old list through
callbacks, track reordered source slots, and match tested nested add, remove, replace, cancellation,
detachment and observer-order transitions. Equal but distinct source items and repeated references
have focused notification tests. Native WPF throws during final live-list clearing in one repeated
reference and nested removal case; RPF's later failure state is not yet matched. Grouped pending
resets, filtered replacements, unpositioned notifications, callbacks during
source indexing or observer attachment, and nested reset during equal-item cancellation remain
unverified or incomplete. Separate property paths, notifications after a failed retirement,
silent-source, policy-change and other callback combinations need further checks.
For ungrouped live-filter-only add transactions, the pending occurrence is unobserved while an
existing duplicate reference retains its observer. A passing commit is observed; a rejected commit
remains unobserved across covered unrelated source changes until refresh or live configuration
rebuild. WPF probes and managed tests cover callback-visible commit state, removal and currency
order, changed pending values, source-index validation and the tested duplicate cases. Silent
sources, reentrant cancellation and other transaction callback combinations remain unverified.
For ungrouped live-filter-only pending resets, the tested cleared and retained source cases preserve
WPF's observer and currency ordering, including nested additions, removals, replacements and
detachment. Filtered-out observations survive the reset without rooting either the item or view;
the tested returning item reuses its observation. WPF cleans abandoned weak subscriptions after
dispatcher processing, while RPF currently removes them on the next item notification. Other
pending-reset combinations, including moves and repeated references, remain incomplete or unverified.
A separate WPF base `CollectionView` probe that detached before
replaying a queued addition terminated the probe process through an internal invariant; equivalent
base-view behavior has not been matched.
On the same Fedora folder-dialog smoke snapshot, this change removed the representative
`TypeDescriptor.GetReflectionType` diagnostic, reducing strict analysis-error lines from 361 to 360;
the Native AOT publish still failed.

For untyped collection views, representative-item property metadata now uses registered instance
descriptors when reflection fallback is disabled; representative runtime types need registration or
registered-type descriptors. Managed Windows and Linux tests cover late type
and instance providers and their removal in both discovery modes. Registered-only generic item-type
inference uses preserved interface metadata; full collection-view Native AOT support remains incomplete.
Typed collection views now use registered type descriptors in registered-only mode, preserving current
type providers without consulting an instance provider. The additive `RuntimeTypeRegistry.GetPropertiesForType`
also accepts direct .NET type registrations. Windows and Linux managed tests cover empty and populated
typed lists; focused strict Linux Native AOT tests cover type-provider changes and direct registration.
Custom runtime-type property discovery retains the exact `Type` and performs a fresh read each time.
With reflection fallback disabled, an exactly registered CLR type uses its preserved properties;
applications can instead register an uncached reader for the exact custom `Type` object through the
additive `RuntimeTypeRegistry.RegisterCustomTypeProperties` API. That reader must preserve its type's
metadata, order and failures and retain the metadata required by trimming; it is called by the additive
`GetCustomTypeProperties` API. The reader is ignored when reflection fallback is enabled. Unregistered
custom types cannot be discovered in registered-only mode. The collection-view generator registers
directly constructed sources passed to `ListCollectionView` and ordinary direct list inputs to
`CollectionViewSource.GetDefaultView`, `CollectionViewSource.Source`, `ItemsControl.ItemsSource`, `Binding.Source` and framework
`DataContext` properties. It can follow identity-preserving local initializers and aliases in ordinary blocks
when no later writes, captures or by-reference escapes are found; it does not prove collection contents are immutable. It also registers
all potentially matching generic item constructor types and directly constructed initializer items when their types can be determined. It
preserves runtime interface ordering and handles boxed nullable and numeric initializer conversions.
Other local flows, factories, `IListSource` substitutions, existing views, later insertions, unnameable types and custom type
providers may require explicit registration; item-property metadata uses separate registrations. Windows and Linux managed tests and a
source-linked strict Linux Native AOT fixture cover selected cases; the fixture uses a view stub and does
not prove end-to-end Native AOT collection views. Full collection-view Native AOT support remains incomplete.
On the same clean `cbbfcbb3c` Fedora source snapshot, a strict folder-dialog Native AOT publish
reported 365 analysis-error lines before this change and 364 after it; the instance-property
lookup's `IL2026` was absent afterward. Both publishes failed and produced no verified executable.
Adding the registered type-descriptor lookup to that same snapshot reduced the count to 362 and
removed the generic item-type `IL2026` and `IL2072` diagnostics; the publish still failed.
With the custom-type registration path applied, the same strict publish reported 361 analysis-error
lines and no longer reported the custom-type property lookup diagnostic. The full publish still failed.

The Cocoa folder tree passes snapshot cancellation through its platform directory reader,
so an abandoned scan can stop between filesystem operations. An individual blocked operating
system call and native macOS panel behavior remain outside that guarantee. Periodic tree
refreshes use separate worker slots from user-requested folder loads, including across dialogs.
The shared folder snapshot scheduler also requests cancellation when an in-progress snapshot is
invalidated, while reads that have not started use the latest visibility settings and remain current.
Cancellation is cooperative and cannot interrupt an operating-system call already in progress. GTK
tree synchronization and refresh passed on X11 and headless Weston; real Wayland keyboard input was not tested.

GTK root-tree synchronization also preserves its enclosing guard during nested selection signals,
preventing those programmatic changes from requesting navigation. A focused native regression passes
on X11 and headless Weston Wayland.

Cancelled GTK and Cocoa startup history reads skip failed-write recovery reconciliation when cancellation
is observed before the store reconciles the disk sample. An already-running read is not interrupted,
and cancellation after the reconciliation check does not roll back an earlier change. Three shared
history cancellation cases pass in the isolated strict Linux Native AOT folder-link fixture. GTK startup
and accepted-history scenarios pass on X11 and headless Weston; native Cocoa remains unverified.
GTK startup probes with no initial folder, default folder, or client identity complete without
entering the bounded worker queue, so occupied workers cannot delay that no-work result. Filesystem
and client-history probes still use the queue and can wait behind blocked operations.
GTK root-tree acceptance waits for the requested folder's native navigation and validates the
target on a worker. A newer edit, tree request, or observed selection cancels the deferred response;
an invalid target or an unreported navigation does not automatically accept the previous folder.
A wait without a native completion is discarded after ten seconds and the visible tree is
resynchronized. Immediate acceptance, failed-target recovery, and edits made during navigation
were tested with GTK on X11; the new behavior has not been verified on Wayland. X11 tests also
cover immediate tree acceptance with one or multiple preceding-folder children selected, and
controlled delayed-selection notifications before and after the folder callback. GTK cannot
distinguish a repeated unchanged selection notification from deliberate reselection of the same
still-selected row; a clear or a different selection remains a new choice. Full navigation and
native platform parity remain incomplete.

Common-dialog thread-affinity and noninteractive diagnostics use the WPF 10.0.13 neutral and
13 satellite resource translations. A Windows WPF probe confirmed wrong-thread messages in
English, French, German and Japanese; the noninteractive guard uses a synthetic portable test
because the Windows host denied creation of a noninteractive window station.
An isolated strict Linux Native AOT fixture exercises neutral and localized resource lookup;
it does not establish Native AOT support for the full dialog.

The Windows folder picker now accepts an existing COM apartment when STA initialization reports a changed mode, and
balances COM only when its own initialization succeeds. A WPF 10.0.13 probe reached configuration on an MTA; Windows
tests cover apartment initialization and the balance decision. An isolated Windows TUnit child also reaches the real
pre-display configuration path on an MTA and retains the caller's apartment after a controlled exception; actual MTA modal
presentation and callbacks remain unverified. On one Windows host, separate RPF and WPF 10.0.13 MTA probes each reached
custom-place configuration but showed no visible picker or dispatcher timer tick within 30 seconds. This observation does
not establish the Shell's behavior on other hosts or identify where either call waited.

XAML schema lookup searches all mapped CLR namespaces for an exact type name before trying the `Extension` suffix, and
does not apply that suffix fallback to array names. A Windows WPF 10.0.13 oracle and ordered-assembly TUnit tests cover
plain and generic names, generic arrays, missing names and constraint failures. Broader schema and Native AOT parity
remain incomplete. The `Member` and `Property` language aliases resolve only without generic arguments, as observed
in WPF 10.0.13; managed tests cover generic and array lookups.
Schema lookup uses registered CLR namespace manifests, registered XmlnsDefinition/XmlnsPrefix/XmlnsCompatibleWith
declarations and constructed generic and array identities when `RPF.ReflectionFallbackEnabled` is false (the build
assets set it for PublishTrimmed and PublishAot; without dynamic code it defaults to false). The separate
`RPF.XamlSchemaReflectionFallbackEnabled` switch is gone; `RPF.XamlSchemaDynamicCodeFallbackEnabled` remains, and closing
generics through MakeGenericType now also needs the general switch. The RPF registration generator registers the
declarations and a lazy manifest per mapped CLR namespace of every assembly that declares them; other CLR namespaces named
by `clr-namespace:` need `RegisterNamespace` by hand. An unregistered XAML namespace, and a CLR namespace without a
manifest, throw XamlSchemaException naming the namespace (a missing CLR-namespace manifest threw
InvalidOperationException before). See xaml-namespace-manifests.md. This does not establish Native AOT support for XAML
loading; the only Native AOT publish done is validation/XamlSchemaTypesAot (schema lookup only, linux-x64). `RPF.XamlSchemaTypeRegistry.RegisterNamespace` requires a complete immutable manifest for each searched assembly
namespace, including forwarded types and names that shadow later mappings; omitted types are treated as absent.
`RPF.XamlSchemaTypeRegistration<T>.Register()` registers a closed type, its nested generic arguments and intermediate
array shapes. Nongeneric array names use a directly manifested array identity or the registered shapes when dynamic
construction is disabled; the `Register(Type)` overload accepts a supplied rank-one non-vector identity. Creating such a
type dynamically is a separate Native AOT limitation. Missing manifests or constructed identities throw in registered-only
mode (missing manifests as XamlSchemaException, missing constructed identities as InvalidOperationException), which can differ from WPF's generic constraint errors. When dynamic fallback is disabled at module initialization,
the runtime registration generator discovers closed generic and array identities directly named by `typeof`, including
identity casts to `System.Type`, in calls to
the framework `XamlSchemaContext.GetXamlType(Type)` overload, including overrides and conditional calls, and in the two
Type-based `XamlType` constructors and direct base initializers. Indirect types, runtime XAML and lookups before
initialization still require explicit registration; changing the switch later does not backfill generated entries.
Namespace manifests remain explicit and must be complete. The ArrayExtension allocation
registry is separate. Focused managed Windows
and Linux tests cover ordered mappings and registered type identities, including forwarded types. A source-project fixture
also exercises registered lookup under strict Linux Native AOT; runtime-loaded forwarding and runtime switch changes are
tested only on managed runtimes. On the same Fedora integrated source snapshot, setting both schema switches to false
at publish time removed seven schema analysis-error lines from the strict folder-dialog smoke build (359 to 352); the
publish still failed, and complete namespace manifests and runtime behavior for that application are not established.
On a subsequent comparison on that integrated snapshot with later schema generator changes overlaid, additionally
disabling the XamlValueConverter reflection fallback removed its constructor `IL2072` line (352 to 351), while instead
disabling value serializer reflection removed two discovery `IL2026` lines but raised the count to 447, including 73
`IL2111` lines attributed to a generated serializer initializer. All publishes failed; registration completeness and
runtime behavior remain unverified. The [smoke fixture notes](../validation/FileDialogs/AotSmoke/README.md) describe
the configurations.
Broader schema and application AOT behavior remain incomplete.

`XamlValueConverter<T>` supports opt-in registered constructor metadata through `XamlValueConverterRegistry`. The separate
`RPF.XamlValueConverterReflectionFallbackEnabled` switch defaults to true. When disabled at module initialization, the
generator registers converter types directly named with `typeof` in descriptor constructors and base initializers; indirect
or cast type expressions, dynamically bound calls, unnameable types, runtime XAML and use before the generated initializer
may require explicit registration. Enabling registered-only mode after module initialization does not backfill generated registrations. Enum
conversion retains its target-type special case. Managed tests cover selected construction and failure paths. The
source-project descriptor fixture passes seven selected tests under strict Linux Native AOT, including enum conversion and
reentrant type lookup. The public `XamlType.UnderlyingType` getter no longer promises metadata preservation that its
constructors and virtual lookup cannot guarantee, matching WPF's unannotated getter. Reflection consumers still need
appropriate metadata. A separate strict Linux Native AOT fixture tests generated registration with a source-linked registry
and stand-in descriptor. A folder-dialog smoke publish with both array and converter reflection fallbacks disabled still
fails analysis, including schema reflection requirements; its 362 error lines are not directly comparable to the earlier
349-line snapshot because the configuration and generator had changed. Packaged System.Xaml support and complete Native
AOT behavior remain incomplete.

The default-switch strict Linux folder-dialog smoke publish at `a05a93c78` failed with 364 analysis-error lines and no
executable. Of these, 274 are `IL3050` diagnostics attributed to generated registration initialization and
`Enum.GetValues(Type)`; schema and collection-view reflection paths also remain. Managed build caches were retained, but
the smoke target forced native analysis to rerun. This count is not directly comparable to the opt-in snapshots above.

For Unix dialog owners without an input lease, fallback restoration preserves application local and current `IsEnabled`
writes that replace the fallback current value. WPF 10.0.13 and GTK X11/Wayland folder callback probes cover a direct
local disabled write; managed tests cover current writes, nesting, coercion, reentrancy, exceptions and bindings. The
fallback still changes the visible enabled state while open and cannot guarantee arbitrary host input queues.

In a Windows WPF 10.0.13 probe, selecting two alphabetically displayed folders in reverse returned them in displayed
order, and clearing a single selection retained its name. The GTK X11 and headless Wayland native tests cover those corresponding cases;
other sorting and selection transitions remain unverified.

GTK recent-folder entries whose URIs contain escapes now receive per-item launch commands that encode the fixed
arguments and URI as data for a fixed POSIX shell script. This avoids the separate GTK bookmark and GIO percent
expansions that previously corrupted such URIs. The script uses a file supplied by GIO when present and otherwise the
recorded URI. Ordinary unescaped URIs retain the prior command; scripts over 64 KiB are split into bounded shell arguments
and reassembled at launch. Scripts over 512 KiB fall back to that prior command and can still corrupt escaped URIs; an
operating system's aggregate argument and environment limit can also prevent a large launch. The registered executable
for encoded entries is `/bin/sh`, which may affect third-party consumers that inspect executable identity. The prefix's
existing safety checks and fallback still apply.
The encoded path also handles percent signs in effective launch arguments when the item URI has no escapes. A Fedora
native regression checks direct GTK and GIO consumers, including an unsafe-prefix fallback. Extremely large encoded
scripts still fall back to the older command, so their percent handling remains incomplete.
Safe ASCII data now stays compact in the shell format string, so a 20,002-character fixed argument can retain an escaped
folder URI without reaching that size fallback. Fedora 45 X11 and headless Wayland passed the direct GTK and GIO launch checks,
including an argument beginning with `-n`. Four headless Wayland showcase accessibility acceptance and veto cases also
passed with recent-item recording enabled; they used synthetic input and did not exercise a long launch argument. Larger
scripts above 512 KiB still use the earlier fallback. The Windows WPF showcase and probe cross-built; Windows runtime and visual
comparison remain unverified.

The same launcher now keeps validated Unicode literal in the shell format and applies its limit to UTF-8 bytes. Thirteen
focused GTK/GIO cases passed on Fedora 45 X11 and headless Wayland, including a 20,000-character Japanese argument with a
supplementary character and an over-limit Unicode fallback. Four headless Wayland showcase acceptance and veto cases also
passed with recent history enabled, using synthetic input; they did not exercise a long argument. Larger scripts still retain
the earlier fallback behavior above 512 KiB. Windows runtime and visual comparison remain unverified.

Fifteen focused GTK/GIO cases passed on Fedora 45 X11 and headless Wayland, including a chunked command with a
60,000-character argument and escaped metacharacters, supplied and recorded folder URIs, and supplementary characters
at chunk boundaries. Four headless Wayland showcase accessibility acceptance and veto cases passed with recent history
enabled, using synthetic input; they did not exercise the chunked path. The checked large command did not exceed the
host's aggregate process argument limit; Windows runtime and visual comparison remain unverified.

On Fedora 45, ten focused GTK/GIO cases passed in managed and strict source-linked Native AOT builds, including direct
GTK command execution, GIO with and without a supplied file, an alternate supplied file, quoted and empty arguments,
and shell metacharacters. The showcase's headless Wayland folder lab recorded distinct commands for two selected folders
under a path containing spaces, Unicode and a percent sign. Four English and French accessibility acceptance and veto
cases also recorded escaped entries with both bridges active. These showcase runs used source-built presentation
assemblies, a test-only dependency adjustment and synthetic input; that earlier accessibility probe kept the dispatcher
alive for three seconds after selection. A subsequent shutdown-flush change and its immediate-shutdown verification are
described above. Real desktop activation, Windows runtime and visual parity remain unverified. The Windows WPF showcase
cross-built.

`ArrayExtension` has an opt-in registered element-type factory for Native AOT. It retains the normal WPF conversion
path by default; with the separate dynamic-code fallback switch disabled, each exact element type must be registered.
The generator discovers selected direct C# constructors and type assignments; indirect values and runtime XAML still need
explicit registration. Focused strict Linux Native AOT source-project fixtures cover selected arrays and failures. Arbitrary
runtime XAML, the guarded System.Xaml package and full folder-dialog Native AOT support remain incomplete.
In a temporary folder-dialog smoke configuration with the array fallback disabled, strict Linux Native AOT analysis
reported 349 error lines versus 350 in the same prior snapshot; the `ArrayExtension` diagnostic was absent. The smoke
publish still failed and did not verify array registrations or application behavior.
Repeating that opt-in analysis with generated array registrations reported the same 349 error lines; full application
Native AOT remains blocked.

The Windows folder-dialog acceptance callback now queries the callback dialog for `IOleWindow` before resolving
selection, as WPF does, and ignores `GetWindow`'s preserved HRESULT. It resolves results from the callback dialog's
`IFileOpenDialog` interface, falling back to `IFileDialog.GetResult` when that interface is unavailable, and acquires all
multi-select items before reading their parsing names. Synthetic COM tests cover these paths; uncommon Shell failure
timing and complete native dialog parity remain unverified.

The Windows callback snapshots the prior folder names after the window query and before retrieving Shell results. A
failed result read or a `FolderOk` veto restores that snapshot even if result retrieval reenters and changes `FolderName`;
an accepted selection remains published. Synthetic reentrant COM tests cover the ordering, but real Shell reentry has
not been observed.

Value serializer attribute discovery has an opt-in registration path that preserves explicitly registered value-type
metadata and serializer constructors. A focused source-project fixture passes on Windows and under strict Linux Native
AOT for selected type, string, property and changing-provider cases. Unregistered types require explicit registration;
the existing default discovery path, runtime XAML, full dialog AOT and standalone package guard remain unchanged.

With the analyzer installed, the generator registers directly attributed value types and serializers named by `typeof`
or resolvable assembly-qualified strings on genuine source serializer attributes when the serializer-specific switch is disabled at module initialization.
Direct type-based `GetSerializerFor(typeof(T))` calls also register the exact type and, for named types, statically visible
type-valued and supported string-valued serializer attributes on its base and public-interface hierarchy. Direct calls also register statically declared
converter-bearing value types, using WindowsBase lifecycle registration when available or a standalone System.Xaml typed
callback otherwise. Provider changes, retry and reentry have focused coverage. Other string-named serializers, dynamic providers,
indirect calls and runtime XAML can need separate registration. Enum serializer registrations are generated only when
dynamic code is supported; strict Native AOT enum discovery remains unsupported and reports `RPFAOT003`. The guarded
standalone System.Xaml package does not ship the analyzer. The external enum fixture verifies that a custom converter
actually round-trips a distinctive value on the dynamic-code path; the strict Native AOT path still reports the missing
registration. Broad TypeDescriptor metadata retention also roots inherited enum methods that require dynamic code, so
replacing a direct call to `Enum.GetValues` alone does not resolve the folder-dialog publish errors.

Unix folder-tree stream identity checks retry interrupted Linux and Darwin metadata reads and check cancellation between
attempts. Portable retry tests and Linux directory-identity tests cover the managed policy; injected Linux `statx`
interruptions exercise both stream and path retries in managed and strict Native AOT fixtures.
Native Darwin interruption and timing remain unverified.
Entry classification and directory iteration also retry interrupted native reads, including Darwin Finder metadata,
with cancellation between attempts. Windows and Linux portable tests cover the retry policy; Linux strict Native AOT
fault injection covers directory and link metadata, link-target and identity rechecks, and directory iteration.
Native Darwin calls and timing remain unverified.
GTK and Cocoa root and custom-place filesystem hints use the prefix before an embedded NUL, matching the string passed
to the Windows Shell for nonempty filesystem prefixes; text after the NUL is not validated as a Unix path. Windows Shell
can resolve an empty prefix as a Shell item, which the Unix filesystem-based hints still do not reproduce.

The runtime registration generator discovers direct C# `typeof(T)` assignments to the real
`StaticExtension.MemberType` property and registers exact owner metadata when reflection fallback is disabled at module
initialization. It leaves indirect values and runtime XAML to explicit registration and diagnoses unnameable references.
Generator tests and a standalone source-project Linux Native AOT fixture cover selected cases; standalone packaged
System.Xaml still lacks the analyzer and rejects trimmed and Native AOT publishing under its ownership guard.

Static extension lookup now observes the explicit type's `FullName` callback at WPF's lookup point, retaining the selected type and member if the callback mutates the extension. Windows WPF 10.0.13 probes and Windows and Linux managed tests cover callback ordering, failure and missing-member diagnostics.

Static extension lookup now follows WPF's per-type field pass followed by its per-type property pass, including inherited public properties with private getters and hiding write-only properties. A Windows WPF 10.0.13 probe and Windows and Linux tests cover selected cases. Registered-only lookup uses explicitly preserved public member metadata from the standalone System.Xaml registry; WindowsBase property registrations also populate it. A focused Linux Native AOT fixture passes for selected static and enum cases. A clean strict Linux folder-dialog publish reports 350 analysis errors, down from 354, with the four static-member reflection diagnostics removed; it still fails, and arbitrary XAML and the complete dialog remain unverified under Native AOT.

Value serializer type-converter discovery uses registered type and property descriptor APIs when reflection fallback is disabled. Custom property descriptors must implement the registered converter override to customize that path; ordinary reflection-enabled discovery retains the WPF converter override. RPF converter registrations restore a replacement provider's registration before XAML lookup; types registered directly with TypeDescriptor remain supported without an RPF registration. Registered instance lookup now registers the selected instance provider rather than only the type provider. Concurrent lookups can still call a replacement provider's registration callback simultaneously; same-thread reentry is guarded but cross-thread registration is not serialized. Windows and Linux managed tests cover registered converters, provider changes and failures, and a focused Linux Native AOT fixture covers provider registration and retry. An earlier strict Fedora folder-dialog Native AOT publish reported 354 analysis errors, down from 356 before the type-converter change; serializer attribute discovery and construction remain unverified for Native AOT.

Windows folder-dialog configuration and GTK and Cocoa folder-dialog custom-place capture check the custom-places count before enumeration, as WPF does, including for caller-provided lists. Unix capture and resolution still differ in timing from the Windows Shell.

Binding path parsing retains WPF direct steps and leading-dot property names instead of rejecting consecutive separators. A Windows WPF 10.0.13 probe and managed tests cover missing owners and a populated collection with a dot followed by a slash; other XML-specific path semantics remain incomplete.

The runtime registration generator now includes the underlying enum, converter-bearing or parseable type of a nullable field or property, including types defined in another assembly. A focused registered-only conversion fixture passes on Windows and under Linux Native AOT; the existing full-application Native AOT and enum-registration diagnostics remain unresolved.

Native AOT pass of 11 December 2026 (Linux; net11.0 analyzers, net10.0 publish; Windows and macOS were not run): the trim, Native AOT and single-file analyzers report no finding in any of the 44 projects that ship an assembly and build on Linux. `RPF.Wpf.Compatibility` had 9 (`IL2026`, `IL2075`, `IL3000`); it now carries `RequiresUnreferencedCode` and `RequiresAssemblyFiles` on its four public entry points and `RequiresUnreferencedCode` on its load context, without a suppression, and imports `build/NativeAotAnalysis.props`. The themed controls fixture (`validation/ThemedControlsAot`) failed one of its 54 cases, `CalendarGetsItsThemeTemplate` (`Type 'System.Windows.Controls.Calendar' needs RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))`): the day and period buttons of `CalendarItem` bound their style by the CLR name of a `Calendar` property, and now bind it through the dependency property (`new Binding { Path = new(Calendar.CalendarDayButtonStyleProperty), Source = Owner }`), as `DatePickerTextBox` does; the fixture passes 54 of 54. Its publish still reports 450 `IL3050` (all `Enum.GetValues(Type)` from the `RuntimeTypeRegistration<TEnum>.RegisterConverter()` calls that the registration generator writes, which reach `TypeDescriptionProvider.RegisterType<TEnum>()` of the .NET 10 base class library) and 27 `IL2026` (the opt-in reflection fallbacks of the XAML schema, collection view, binding list filter and value serializer registries, whose switches default to on); both are recorded in [the analysis](native-aot-analysis.md) and are owner decisions. The strict fixture `tests/RPF.Aot.Smoke` fails its publish on net10.0 and net11.0 with 218 `IL3050` of the same generated enum registrations (PresentationCore 170, WindowsBase 39, UIAutomationProvider 9). No Native AOT support is claimed.

Native AOT findings pass of 2026-12-11 (Linux, linux-x64, net10.0 and net11.0 publish): the themed controls fixture
(`validation/ThemedControlsAot`, net10.0) now publishes with no warning of any kind (before: 450 `IL3050` and 27 `IL2026`) and
passes all 54 cases, and the strict fixture `tests/RPF.Aot.Smoke` (`IlcTreatWarningsAsErrors`) now publishes on net10.0 (ILC 10.0.15)
and net11.0 (ILC 11.0.0) and its published executable passes 15 of 15. The `IL3050` came from the enum registrations that the
generator wrote (`RuntimeTypeRegistration<TEnum>.RegisterConverter()` reaching `Enum.GetValues(Type)` through the .NET base class
library `TypeDescriptor.RegisterType<TEnum>()`): the generator now writes `RuntimeEnumRegistration<TEnum>.Register(static () => new TEnum[] { ... })`
with a typed value table (new public `RuntimeEnumRegistration<TEnum>` in `RPF.WindowsBase`, additive, documented in
`docs/native-aot-type-registration.md`), the base class library supplies the converter, standard values and `[Flags]` handling of an
unregistered enum, and `DataGridEnumValuesRegistry` reads the same table. A second source of `IL3050` that only the strict fixture showed (13 lines, from
value types that declare a nested enum such as `Matrix.MatrixTypes`, or derive from `DependencyObject`/`Freezable`, passed to the
`DynamicallyAccessedMembers(All)` parameter of the value serializer registry) is fixed in the generator by recording such types through an
attribute reader like `System.Type`. The 27 `IL2026` came from the opt-in reflection fallbacks of the XAML schema, collection view,
shader effect and value serializer registries: under Native AOT (`RuntimeFeature.IsDynamicCodeSupported` false) each fallback switch now
defaults to off and `build/RPF.RuntimeRegistration.targets` plus `Directory.Build.targets` substitute the 13 switches with `false` at
publish time when `PublishAot` is true, so the guarded code is removed; ordinary .NET keeps every fallback on; no new suppression was added.
The XAML compiler launcher (`src/RPF.Xaml.Compiler/Compiler.cs`) now calls the generated `RunPortable()` entry directly when dynamic
code is not supported instead of `WpfCompatibilityHost.LaunchAsync`. The per-project analyzer pass is recorded in
`docs/native-aot-analysis.md`. Windows and macOS were not run, and no output was compared with real WPF.

An isolated Fedora Native AOT probe confirmed that .NET 10's `TypeDescriptor.RegisterType<TEnum>()` alone emits `IL3050` for `Enum.GetValues(Type)`. An intrinsic enum lookup avoided that diagnostic and preserved several converter and forwarding-provider cases, but did not call a custom provider's generic registration hook and failed when that hook was required. RPF retains the registration callback behavior; the probe does not establish a provider-compatible workaround for the full application.

Dependency-property registration no longer constructs an unused value-type default when metadata already supplies one. WPF 10.0.13 and RPF tests cover normal, attached and read-only registration with side-effecting and throwing struct constructors, as well as construction for unspecified defaults. Full dependency-property and Native AOT parity remain incomplete.

Dependency-property descriptors cache reset and serialization convention-method lookups independently, including missing
methods, and publish successful lookups before invocation. A failed nonpublic-method lookup is retried. Windows WPF
10.0.13 probes and managed tests cover attached-owner provider changes and missing methods. Convention selection uses
the provider-projected Boolean and DependencyObject reflection types; their shared caches survive unrelated refreshes
and reset on a dependency-object type refresh, while an existing descriptor retains its selected methods. Probes and
managed tests cover projected types, reentrant Boolean lookup and refresh. Direct descriptors now defer provider
enumeration until a delegated member is used, allowing a provider to reenter descriptor lookup; unresolved and resolved
shells follow the tested WPF refresh behavior, and a hidden property falls back to the CLR descriptor. Registered-only
property discovery uses registered provider metadata. If the provider hides the property while reflection fallback is
disabled, applications must call `RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(componentType, propertyName,
factory)` with a factory for an appropriate CLR descriptor. Factories may run repeatedly or concurrently, and replacing
one affects later unresolved wrappers. Normal mode uses WPF's reflection-based fallback. Special-method discovery and
the full descriptor pipeline remain incomplete under Native AOT. With .NET's separate
`System.ComponentModel.TypeDescriptor.RequireRegisteredTypes` switch enabled at startup, the provider registers
`DependencyObject` through its existing parent before .NET's provider refresh. Focused managed tests cover the derived
registration and a forwarding parent provider on Windows and Linux. Custom parents must forward registration; registered
extended descriptors and full strict-mode Native AOT behavior remain incomplete or unverified.

Registered-only dependency-property descriptor classification now uses explicit CLR-wrapper property metadata for
the exact target or owner `Type`. Missing metadata throws and can be registered with
`RuntimeTypeRegistry.RegisterPropertyLookup(type)` before retrying, while a registered missing wrapper is treated as
absent. The normal reflection-enabled path retains WPF's property lookup overload. Focused Windows and Linux managed
tests cover direct and foreign classification, retries and custom `Type` identity; a Linux Native AOT fixture tests
the lookup helper alone. Registered-only attached accessor discovery now enumerates the exact owner reflection type
returned by its provider. The generator retains public methods on nameable discovered dependency-property field owners,
and converter registration also retains its original type. `RegisterPublicMethodLookup` remains necessary for projected,
inaccessible, open, indirect or otherwise undiscovered owner types, including owners reached by global scans. An
owner supplied separately from its identity field may also require explicit registration. Module initializer ordering
is unspecified, so callers that discover accessors from an earlier initializer must ensure registration first.
Descriptor attributes, browsability and the complete descriptor pipeline remain incomplete under Native AOT.
Descriptor classification and attached-property caches use WPF's `Type` operator equality, including its direction
for custom projected types. Windows WPF 10.0.13 probes cover runtime types, equivalent type delegators and asymmetric
type equality; managed regression tests cover those cache identities.
Attached lookups by dependency property and by their native component descriptor now share the same public wrapper,
matching Windows WPF 10.0.13 probes in either lookup order. Type and instance refreshes replace the current wrapper;
previously retained component descriptors can be wrapped again independently and old wrappers remain usable. Tests
also cover pass-through provider changes; arbitrary custom providers and concurrent first lookup remain unverified.

Text range string formatting now obtains its current converter through the registered path when reflection fallback is
disabled. Text splitting uses registered public parameterless constructors for exact runtime types. Built-in types and
discoverable concrete source-declared or directly constructed run and span subtypes are registered without construction;
other exact custom types require `TextElementSplitTypeRegistry.Register(typeof(T))`. Open, inaccessible, alias-only,
reflection-, XAML- or plugin-supplied types may require explicit registration, and initializer ordering remains
unspecified. Reflection-enabled behavior retains the original converter and Activator paths. Focused tests cover provider
replacement, generated custom run and span splits, and a source-linked Native AOT constructor fixture; full Native AOT
text editing and enum converter registration remain incomplete.

Dependency-property registration accepts nonempty whitespace names and validates the name, owner type and property type in WPF's order. WPF 10.0.13 and RPF tests cover all four registration families, including null and empty names and simultaneous null type arguments.

An experimental generated registry for value-type defaults could not safely replace the existing constructor annotations: a consumer module initializer can register a property before the generated initializer runs, and indirect `Type` values can be validly supplied without appearing as direct `typeof` arguments. RPF retains the annotated `Activator.CreateInstance(Type)` path for those cases; strict Native AOT diagnostics rooted through the registration API remain unresolved.

The dependency-object component-model provider forwards explicit `TypeDescriptor` registrations and preserves direct dependency-property descriptors in registered property queries. When reflection fallback is enabled, registered instance queries also discover the attached descriptors in the ordinary extended view, including under .NET's strict registration switch. Windows and Linux managed tests cover type and instance queries after a provider is removed, as well as a forwarding type provider and a subsequently added instance provider. Custom providers must explicitly forward registration; the .NET provider base method is a no-op. Registered-only attached-property discovery still requires preserved owner and target metadata and is not implemented; other custom provider combinations and the full Native AOT folder-dialog publish remain incomplete or unverified.

The internal dependency-property descriptor adapter now matches the .NET trim annotations on its converter, child-property and editor overrides. The public WPF descriptor retains WPF 10.0.13's unannotated override metadata, with narrowly scoped `IL2046` suppressions for that contract; these suppressions do not make those operations trim-safe. A clean Fedora strict folder-dialog publish before the change reported 382 analysis errors, including six `IL2046` errors; the subsequent publish reported 376 and no `IL2046`, but still failed and did not establish Native AOT support.

Collection-view sort and grouping property paths now use registered instance property descriptors when reflection fallback is disabled, retaining current type and instance providers. Framework-created group nodes are registered at lookup time, and application item and nested property types must be registered or provide registered-type descriptors. `PropertyGroupDescription` still turns noncritical property lookup failures into its unset result; its non-list indexer path remains reflection-dependent. Managed tests exercise nested item sorting, grouping and sorted insertion, and a focused Native AOT fixture checks descriptor providers; full collection-view Native AOT behavior remains unverified. An exploratory Fedora strict folder smoke publish on an older source snapshot with these files applied still failed on other analysis errors and did not report the changed property lookup methods; a clean current-source publish remains necessary.

Owner-qualified property-path conversion resolves registered dependency-property names before CLR properties, including fieldless, added-owner and inherited identities; unrelated public identifier fields are not used as registrations. Registered-only CLR fallback uses preserved public-property metadata, and each visited owner needs an initializer registration, including ordinary CLR owners. Conversion uses the WPF singleton placeholder for single and overloaded indexed CLR properties, including its observable reflection and standalone binding behavior; Windows WPF 10.0.13 and RPF tests cover representative cases. Binding supports CLR default and named indexers, IList and arrays, invariant argument matching, typed path parameters, two-way writes, Item[] notifications, and collection-view currency, and retains original converter arguments and drill policy when public path normalization changes their text. WPF 10.0.13, Windows and Linux tests cover selected cases. DataRowView indexers convert matching string names and ordinals to column or relation descriptors, preserving the selected property name in shared paths and supporting named notifications and two-way writes. Reflection-enabled lookup retains instance providers; registered-only lookup uses the DataView schema and does not preserve custom TypeDescriptor providers. Dynamic indexer fallback now uses rank-specific DLR call sites after CLR and IList lookup on runtimes supporting dynamic code. Typed keys work with registered-only metadata; untyped keys can fail in that mode if the object converter was cached before registration, because .NET does not register an already-cached object descriptor. Arbitrary dynamic providers remain unavailable under Native AOT. Dynamic getter and setter failures now retain WPF invocation wrappers, including critical exceptions. For the tested visual OneWay and TwoWay bindings, critical initial getter failures retain the active expression and source subscriptions, silently expose the target metadata default, retain binding-group membership, and cache recovery reads until target invalidation; tests cover dynamic indexers, notifying CLR properties, typed fallbacks and selected target-edit reentrancy. Explicit null fallback on a nonnullable target retains the getter failure and defers its null-reference failure until invalidation. In the tested visual paths, fallback conversion is deferred to invalidation and preserves WPF notification and expression-identity behavior for nested target edits, invalidations, binding replacement, and converter failures. For covered visual CLR leaf paths, RPF prepares and caches direction-aware default converters before the getter, retaining the binding if converter setup fails. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected cases. The default list-source converter selects IListSource before general interface conversion, retrieves its list, and returns null for reverse conversion; selected managed cases are covered on Windows and Linux. For covered visual whole-source bindings with empty or dot paths, converter selection uses the root runtime type and is retained across null contexts, source changes and setup failure; explicit target-null values are applied before default conversion. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected replacement and reentrant cases. For covered object-declared source and target paths, the default converter lazily uses the non-object type converter without capability queries, passes compatible values through and retains the converter per dispatcher. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected conversions, failures and reverse exception validation. For covered selected default source, target and object converters, the binding supplies a reusable descriptor context with target base-URI access and isolated nested conversions; Windows WPF 10.0.13 probes and Windows and Linux tests cover selected forward, reverse, failure and reentrant cases. For covered visual bindings, incompatible results from an application converter trigger WPF-style declared-type then runtime-type converter selection, with target URI context and shared forward/reverse caching. Tests cover setup failure, reentrant detachment, formatting and selected nullable CLR and DataRowView updates. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected cases. Covered binding transfers recognize SQL-null values, map reverse updates to the declared SQL null or nullable DataRowView column, and apply target-null replacements before formatting and raw source validation. Built-in SQL nulls use direct Native AOT-compatible C#; custom INullable types require registered public-field and public-property metadata when reflection fallback is disabled. Windows WPF 10.0.13 probes, Windows and Linux tests, and a focused Linux Native AOT helper fixture cover selected cases. Covered ordinary and priority bindings convert and cache target-null replacements per expression before source activation, using the target converter with invariant culture; reverse proposals compare against the converted value. Windows WPF 10.0.13 probes and managed tests cover selected conversions and reentrant updates. Covered MultiBinding parent and child replacements are converted separately against the target property before their source activation, reused on later transfers, and normalized before reverse conversion; SQL and DataRowView child nulls use the source null representation. Windows WPF 10.0.13 probes and managed tests cover selected cases. Compiled bindings, additional MultiBinding lifecycle, validation, reentrancy and failure paths, other SQL and DataRowView cases, dynamic fallback conversions and other converter-context paths remain incomplete or unverified. Other direct-source, explicit-converter, object-typed, nonvisual, priority and additional reentrant converter-setup paths remain incomplete or unverified. OneWayToSource now skips the initial leaf getter, writes the activation fallback or metadata default, supports explicit target refresh, and handles current-item changes and nonvisual targets in the covered cases. Windows WPF 10.0.13 probes and managed tests cover selected path, priority, reentrant target and currency behavior. Clearing a source-only TextBox binding in its initial setter leaves the expression detached and the target at its metadata default. For the covered visual OneWayToSource case, a critical initial source setter failure retains the active binding and silently exposes the metadata default; UpdateTarget caches a source read, and InvalidateProperty publishes the cache without writing it back to the source. Tests cover clearing, recovery, and reentrant target edits. WPF uses direct setter exception propagation for ordinary non-notifying named CLR properties and reflection wrappers for notifying sources and explicit PropertyInfo paths; RPF matches these covered cases. Nonvisual and template failure paths, priority and additional getter and setter reentrancy cases remain incomplete or unverified. Other DataRowView and dynamic indexer edge cases, multidimensional-array failure details, mutable parameter and reentrancy edge cases, and complete binding indexer parity remain incomplete or unverified. Context-free property-path lookup searches loaded presentation namespace mappings in order, including application mappings, and checks exact names before extension-suffixed names. Registered-only lookup uses assembly-scoped, case-sensitive retained runtime names, with separate owner, property and converter registrations still required. Generated registrations cover closed types and delegates in mapped namespaces when their assembly initializer runs; full type-name syntax and converter Native AOT support remain incomplete. A focused Linux Native AOT fixture exercises the name index and namespace resolver, not the complete property-path or binding pipeline.

Binding's current-item decision and named CLR property resolution use `RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))` in registered-only mode, keeping CLR lookup separate from instance and type descriptors. Converter registration also registers this metadata. Registered-only non-collection sources bypass the currency probe. Collection, view, binding source, target and nested-owner runtime types that are not discovered need explicit registration; otherwise lookup reports a registration error. Normal reflection fallback remains available. Managed binding tests and a focused Native AOT metadata fixture cover selected paths; full binding Native AOT behavior remains unverified. A strict Fedora folder-dialog publish on a clean snapshot based on `77307015f` emitted 352 trim or AOT analysis error lines versus 353 before these changes, and no longer reported `ResolveNamedProperty`. A clean strict publish at `8644b5c33` also failed with 352 analysis-error lines; it did not reach named-target binding lookup.

The runtime registration generator discovers types directly constructed for C# `Binding.Source` and framework `DataContext` assignments, their declared generic collection or array element types, directly constructed initializer items where the conversion preserves identity, and directly constructed receivers of RPF named-target binding calls and direct constructions in local-variable initializers used as those receivers. Nullable values register their boxed underlying type. It checks that each generated global type name resolves to the intended runtime type and reports inaccessible, shadowed or unnameable constructions instead of emitting invalid code or registering a different type. Owner and converter registrations similarly check their generated-file type identity, normalize `dynamic`, and diagnose unnameable aliases or collisions at a consumer declaration; extern-only types still need explicit registration. Values supplied indirectly, XAML sources, collection-view normalization, binding targets not directly constructed at a named-binding call or its local initializer, values assigned after local initialization, runtime-derived or intermediate types and collections that transform inserted values still require discovery or explicit registration. Registered-only named-target and nonvisual dependency-property lookup use preserved public properties and static fields, including inherited fields. Generator tests and a focused Linux Native AOT fixture cover selected registration paths; they do not prove full binding or framework Native AOT support. A Fedora strict folder-smoke publish still failed with 351 analysis-error lines, down from 352 in the earlier baseline, and no longer reported the dependency-property field lookup.

The generator treats `dynamic` as its public `object` runtime identity when determining whether a constructed collection can expose non-public dictionary add methods. This avoids registering an unrelated key converter for a publicly visible collection while retaining that discovery for non-public constructed types; Windows and Linux generator tests cover the distinction.

Selection and display member-path CLR lookup uses the registered public-property metadata in registered-only mode, while retaining RPF's existing dictionary and CLR lookup behavior. Each runtime type encountered on a CLR path must be registered; the full WPF binding property-path semantics and automatic registration of arbitrary item types remain incomplete.

A clean Fedora Native AOT folder-smoke publish at `161e182d5` failed with 353 emitted trim and AOT error lines. An incremental retry produced an executable without repeating those diagnostics, and that executable passed the isolated GTK veto-and-accept smoke test; the clean-build failure and unverified paths remain. This baseline predates the dynamic visibility correction.

The strict folder-smoke fixture now invalidates its generated native object before each strict AOT compilation, so a failed analysis cannot be skipped by an incremental retry. Two consecutive Fedora publishes with this safeguard reran analysis and failed with the same 353 error lines; the safeguard does not address those errors or remove old published executables.

With .NET's `System.ComponentModel.TypeDescriptor.RequireRegisteredTypes` switch enabled, RPF's previous type-level provider check caused ordinary registered instance-property lookup to fail. Instance-based provider checks avoid that initial failure in the focused test and the managed collection-view test. On Windows .NET 10.0.13 and Linux Native AOT .NET 10.0.14, adding and removing a type provider can still cause the framework's registered instance-property API to throw from its extended descriptor; grouping can turn that failure into an unset key. In the [.NET 10 delegating provider](https://github.com/dotnet/runtime/blob/v10.0.13/src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/DelegatingTypeDescriptionProvider.cs), registered extended-descriptor lookup is not forwarded to the underlying provider. The full provider replacement scenario therefore remains unverified in strict mode, and no type-only fallback is used to bypass instance or extender behavior.

The XAML writer distinguishes binding markup from other extensions that set their own target. WPF 10.0.13 reassigns an extension's returned raw value and rejects a returned installed binding expression, while direct binding markup remains live; the RPF writer follows those observed cases. Its binding identity check uses a typed contract on registered-only paths, but dependency-property resolution and other XAML reflection still prevent a complete Native AOT claim.

Dictionary-key conversion now uses WPF's registered converter lookup when reflection fallback is disabled, retaining current type providers and invariant culture. Standalone System.Xaml schemas use .NET's registered `TypeDescriptor` lookup in that mode. The registration generator discovers eligible key types in reachable generic dictionary declarations, inherited dictionary interfaces, and enumerable custom Add methods; dynamically supplied or otherwise undiscovered types still require explicit registration. Discovery follows collection precedence for single generic dictionary interfaces and collection-only types, avoiding unrelated Add overload registrations; ambiguous dictionary shapes may still register extra candidates. Standalone provider registration and full writer Native AOT behavior remain incomplete or unverified. Windows and Linux managed writer tests and a focused Linux Native AOT converter fixture pass; the full folder-dialog publish still fails.

A Windows WPF 10.0.13 probe and the RPF Shell test both showed a sharing-violation alert before `FolderOk` for an exclusively opened folder with `ValidateNames` true or false. This observation is limited to the tested directory-handle conflict; Unix access-denial and other validation behavior remain unverified.

When `FolderOk` throws, WPF 10.0.13's COM sink returns success, the native picker completes, and the previously exposed folder names are restored. RPF follows this observed result on its Windows and Unix folder-dialog paths; WPF history side effects and native Cocoa behavior remain unverified.

Cocoa's supplemental root tree filters Darwin `UF_HIDDEN` and Finder `kIsInvisible` metadata when hidden items are disabled, using the entry's own flags for symbolic links and descriptor-relative metadata when available. It reads the panel's reported hidden-file setting when the root is attached and refreshes loaded folders when that setting changes, rejecting snapshots taken under the previous setting. Unsupported Finder attributes are treated as absent; the path-based fallback remains subject to replacement races. Portable tests, including Finder parsing and simulated metadata races in a Linux Native AOT fixture, and macOS cross-compilation pass, but native macOS visibility changes and full hidden-item parity remain unverified.

Cocoa owned item dialogs now use a nesting-aware native user-close guard and managed input-suppression lease without changing the owner's managed enabled state. Ownerless folder panels and validation alerts request an AppKit modal abort on dispatcher shutdown, waiting until the target is current if a nested modal is active. A panel work slice skips accessory updates if its dispatcher shuts down during that slice. The linked modal pump passes focused strict Linux Native AOT tests with simulated modal state; this does not test AppKit or the complete dialog. AppKit's `windowShouldClose` does not guard programmatic `close` or necessarily application termination; native macOS behavior, other native input, and ownerless modality remain unverified.

The RPF-specific `PresentationRuntime.PumpNativeModalDispatcher` also has a cancellation-token overload, used by
Cocoa modal panels and validation alerts to stop starting dispatcher operations after owner closure. Windows and Linux
dispatcher tests cover cancellation before and during a slice and subsequent execution of queued work; the macOS
platform target cross-compiles, but native modal timing remains unverified.

An additional RPF-specific checkpoint overload checks captured native callback failures before each dispatcher
operation in the ownerless Cocoa panel. Windows and Linux managed tests cover interruption, modal abort and later
execution of queued work; macOS platform targets cross-compile, but AppKit behavior and full dialog Native AOT
remain unverified.
The Cocoa places callback guard also preserves the first captured exception if a nested callback fails and its
outer callback subsequently throws. Windows and Linux managed tests cover this reentrant guard behavior; native
AppKit callback reentrancy remains unverified.

Cocoa sheet admission and startup waits now also reject a dispatcher whose shutdown notification is in progress,
using the RPF-specific `PresentationRuntime.IsDispatcherStopping` state. A started sheet is hidden once even when
native startup completes synchronously and then fails; incomplete sheets are cancelled before hiding. Windows and
Linux managed tests cover shutdown-handler reentry, cancellation and synchronous completion, while focused Linux
Native AOT tests cover the cleanup state. Native AppKit startup and cleanup remain unverified.

Cocoa sheet work now checks completion, owner closure and dispatcher shutdown between managed and native pump calls,
and before accessory delivery; captured callback failures are checked at each boundary. Windows managed and Linux strict
Native AOT tests exercise these transitions, and the macOS platform target cross-compiles. A thread-local scope also
checks sheet completion, owner closure, shutdown and callback failures before each native event, including drains
entered indirectly through application window polling. Nested dialog scopes temporarily replace and then restore the
outer condition. The guard applies at the event and dispatcher-frame depth where it was installed, allowing an
independent nested loop to process events before the outer drain resumes. The RPF-specific
`PresentationRuntime.DispatcherFrameDepth` exposes that nesting to native hosts. Portable tests cover stopping within
a simulated event batch, nested loops and scope restoration; native AppKit event ordering and an event already being
dispatched remain unverified.

Cocoa processes at most 64 queued AppKit events per pump call so continuous native input cannot by itself prevent a return to managed dialog checks. Individual event handlers can still take arbitrarily long, and event ordering, input floods, popup modality and modifier-state reconciliation require native macOS verification.

Cocoa's per-window modifier tracking currently toggles the remembered key on each `flagsChanged` event. A transition delivered to a dialog or another window can leave that state stale; managed keyboard modifiers can also remain stale across deactivation. A fix needs ordered focus-boundary reconciliation for individual left and right keys and native macOS tests. Sampling current key state for each queued event can instead misclassify rapid transitions because the current state may already have advanced.

GTK recent-folder registration starts at most one background process-identity read at a time while choosers open, retries an unsuccessful read on a later chooser, bounds the proc snapshot to 64 KiB, and recognizes conservative apphost, Native AOT and `dotnet` launch forms. A relative assembly operand with matching lexical suffix is replaced by the runtime-reported absolute entry path, relying on the expected host and unchanged process arguments; symlink identity cannot be established from that evidence alone. When available, the registered command preserves the executable and host arguments and excludes ordinary application arguments. A Native AOT executable launched with a clean relative entry matching the process path is recorded by its absolute process path; this relies on unchanged native and managed arguments and lexical matching, which cannot prove symlink identity; replay also changes the original argument zero to the absolute process path. Unknown hosts, ambiguous or changed arguments, unavailable proc data, or discovery still pending at the bounded acceptance deadline use a program-name fallback; host switches with relative paths are not reconstructed. GTK bookmark attributes normalize tabs and line breaks, so unrepresentable command or application names are rejected before registration: an unsafe prepared prefix uses the fallback, and if the necessary fallback or application name is also unsafe no recent entry is written. Valid Unicode remains supported. Encoded per-item commands no longer switch to the older `%u` format at 512 KiB, which could corrupt escaped URIs or fixed arguments. A source-linked Fedora GTK/GIO test verifies a larger multi-argument command through direct and GIO launch paths; Linux still limits individual arguments and the total arguments plus environment, and script reconstruction can be expensive for very large inputs. Production reachability of this size and desktop-specific activation remain unverified. Seventeen source-linked tests passed on Fedora 45 X11 and headless Wayland; the headless run emitted a GDK seat critical also observed with the unchanged baseline. The same tests passed under nested Weston with a virtual seat and fatal GTK criticals enabled; X keyboard-map and cursor warnings appeared, and physical input was not tested. Windows passed six managed tests and skipped 11 Linux-native cases. macOS, full product package integration and visual parity were not checked.

Isolated Linux X11 chooser tests verify the recorded absolute assembly path after a working-directory change for both `dotnet` and `dotnet exec`, with the original relative operand checked from proc and test-runner arguments excluded. One earlier parallel Xvfb run terminated with a segmentation fault; isolated retries passed, and the cause of that crash is unconfirmed. Fedora's `xvfb-run -a` scans display locks nonatomically, so these checks are run sequentially; its atomic display mode failed to start in this WSL environment.

An isolated GTK/GIO launch harness exercises these two stages and the command builder using a private bookmark file and a test-owned executable. Native tests cover literal percent and quoted arguments, and demonstrate that deferring the URI placeholder to GIO preserves an encoded local path when the launcher supplies a `GFile`. A launch without a supplied file has different behavior. A separate isolated chooser test reads RPF's persisted command; launching that real process from the recorded item and complete parity for both consumers remain unverified.

Isolated GTK X11 and headless Wayland tests also select a folder already present in the recent database with
`AddToRecent` disabled and with `FolderOk` vetoed. Its persisted bookmark, including application
metadata, remains unchanged in both cases. Other native input routes and concurrent external
history updates remain unverified.

In isolated GTK X11 and headless Wayland tests, emitting row activation on the chooser's file
list navigates into a child without closing the dialog or raising `FolderOk`; Select then accepts
that child once. Physical keyboard and pointer input, navigation history and native WPF behavior
for this path remain unverified.

GTK's supplemental root tree reads literal names from each directory's `.hidden` file when hidden items are disabled, watches policy changes, and periodically rechecks directories with a policy, including a dangling symlink discovered after an unsuccessful open, to catch changes to external targets. The tree can refresh sooner than GTK's native chooser, whose list retained its previous contents after an in-place policy edit in Linux X11 and Wayland tests. The Linux reader classifies an `O_PATH` descriptor before reopening a regular file through procfs; it assumes the process descriptor directory is trusted. When procfs is unavailable, it falls back to a pathname open, rejects a changed device/inode before reading, and declines the read when identity cannot be verified. The pathname open can still race replacement and invoke a special device before the type is rechecked. Reads of regular filesystem objects can still block. It uses `fstat` as a fallback when `statx` is unavailable on x64 and Arm64; other architectures require `statx`. Best-effort enumeration after a failed strict snapshot does not apply the policy. Full GTK hidden-item parity remains incomplete.

The GTK root tree also periodically rescans loaded directories without visible links, covering changes that filesystem watchers can miss, such as remote updates on network filesystems. It queues a bounded number per event-pump tick through the existing watch and identity checks. Linux X11 and headless Weston Wayland tests change an injected snapshot without a watcher event and observe the refreshed tree. An X11 test also observes server-side directory creation and deletion on a loopback SSHFS mount; on the pre-refresh implementation it stalled after creation. Blocked workers can delay refresh, and other network filesystems and remote hosts remain unverified.

GTK snapshot enumeration and watch preparation use separate bounded foreground and periodic lanes. Queued periodic work can be promoted, and an already-running snapshot remains exclusive for its path within that dialog. A running periodic watch check can be superseded when its installed watcher has a previously accepted stable identity bracket; the watcher and unrelated descendant watches stay active. Unconfirmed watch checks still have to finish before dependent foreground scans, and two blocked workers can exhaust either lane. Successful watch preparation no longer cancels a pending foreground snapshot retry. Windows and Linux scheduler tests cover saturation, promotion, watch continuity, stale results and cancellation; native X11 and headless Weston Wayland tests exercise foreground expansion during periodic work and watch-versus-snapshot retry ordering. Periodic rebinds on filesystems without identity support retain background priority, while foreground requests survive watch retirement; native X11 and headless Weston tests exercise the fallback, parent-watch recovery and replacement deduplication for an in-flight foreground read. Real stalled network filesystems and full Native AOT behavior have not been tested.

GTK file and folder dialogs now hide the accepted chooser and persist client history on bounded workers while pumping the dispatcher. Writes for the same client retain acceptance order, including across nested file and folder dialogs; owner closure abandons the wait, and an already-running write can still complete afterward. A successful outer completion restores its post-callback selection after a nested use of the same dialog instance. Managed tests cover result finalization and the shared queue; isolated Linux X11 and headless Weston tests exercise blocked writes, nested choosers and owner closure, and the broader X11 dialog suite passes. Two blocked writers can still delay other commits, GTK recent-item calls remain on the UI thread, and native WPF history timing and full Native AOT behavior remain unverified.

Cocoa uses the same successful-selection completion rule around its accepted-history wait. The additive RPF host bridge `PresentationRuntime.CompleteFolderDialogSelection` captures the post-callback selection and restores it only after a successful commit, allowing a nested use of the same dialog to return its own result. Portable tests cover multi-selection ordering, a committed owner close, failures and custom-service behavior; custom folder-dialog services opt in explicitly. Native macOS reentrancy and full Native AOT behavior remain unverified.

GTK recent-folder registration uses the prepared launch prefix when available and otherwise quotes the GLib program-name fallback; a fallback that is not executable through `PATH` can still produce an unusable command. It waits for pending identity within the bounded modal loop and registers once before returning, avoiding a later rewrite that would change the application's registration count reported by [GTK](https://docs.gtk.org/gtk3/method.RecentInfo.get_application_info.html). Fedora GTK 3.24.52 and GIO 2.90.1 probes using `gtk_recent_info_create_app_info` observed corrupted percent-encoded URI arguments, malformed commands for a URI containing an apostrophe, and, when a URI list was supplied, an additional decoded argument. A per-folder command with its executable and concrete URI quoted and percent signs escaped for both expansion stages launched correctly in one GIO probe, but exposed doubled percent signs through `gtk_recent_info_get_application_info`. These probes do not establish how every desktop recent-items interface activates entries. A complete fix needs an application activation contract and must account for the different placeholder expansion performed by bookmark and GIO consumers.

GTK folder acceptance captures chooser state on its owner thread and performs selected-path checks and link resolution on a dedicated bounded worker queue while the modal loop remains responsive. Queued work is cancelled on disposal, a dequeued read checks disposal before path capture, and results are discarded when the chooser state changes; two permanently blocked workers can still delay later acceptance. The acceptance worker has focused Linux Native AOT test coverage. Native X11 and KWin Wayland tests cover cancellation, edits, navigation and repeated submission while workers are occupied, plus a queued higher-priority Cancel and a repeating idle source when a result becomes ready. Completion uses a GLib idle source, so continuously ready higher-priority sources can delay it, and a real stalled filesystem has not been tested. Cocoa captures its panel selection and detached entry state after the native panel ends, validates paths and resolves links on two bounded workers while pumping dispatcher and AppKit events, and retries when the captured native or managed state changes. Queued work is removed on closure, and running work checks cancellation between filesystem calls; two stalled workers can delay later validation, in-flight calls cannot be interrupted, and native Cocoa timing and modality remain unverified. Cocoa also invokes `FolderOk` after ordering out its panel, so a veto reopens it instead of leaving the native modal session active. [AppKit's URL validation delegate](https://developer.apple.com/documentation/appkit/nsopensavepaneldelegate/panel%28_%3Avalidate%3A%29) is called once per selected item, so preserving one complete-selection callback and the custom name entry requires further design and native macOS verification.

GTK acceptance treats missing-path and non-directory errors from selected-link resolution as an invalid selection
when the path changes after the existence check; other I/O failures still propagate. Focused Windows managed and
Linux Native AOT tests cover the worker, including a removed Unix link target. Native chooser recovery after that
specific race and the equivalent Windows Shell race remain unverified.
When dereferencing is enabled, the GTK acceptance worker also rechecks resolved directories: a link removed after
the first existence check can otherwise be returned unchanged by the resolver. A Linux Native AOT test removes
the link at that boundary. The later check narrows the race but cannot make filesystem validation atomic.
Isolated Linux X11 and headless Weston Wayland chooser tests also dismiss a missing-path error and successfully
submit a valid folder, observing no `FolderOk` before the alert and exactly one on retry. They exercise the shared
invalid-selection recovery path, not the link-disappearance race itself.

WPF 10.0.13 resolves the default directory, initial directory and custom places in `PrepareDialog` before calling
the native dialog's `Show`; see the [pinned WPF source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/CommonItemDialog.cs).
GTK validates the current folder name after initial hints and root preparation and before custom places, retaining reentrant entry edits; Windows Shell behavior for malformed UTF-16 is not established; GTK starts custom-place preparation only after successful initial hints and stops between custom-place collection callbacks when the dialog closes or dispatcher shutdown begins, and skips folder startup when opened during shutdown even if an initial hint is blocked; GTK nested waits also stop before completion callbacks during shutdown admission, verified on X11 and headless Wayland; the root probe now completes between initial hints and custom places while a cancellable chooser pumps the dispatcher, GTK resolves and installs each place before advancing its owner-thread enumerator; Cocoa likewise resolves each descriptor before advancing its owner-thread enumerator, and portable tests verify that owner closure abandons a blocked lookup without advancing; its native places accessory is created afterward; GTK and Cocoa now resolve default and initial hints in that order, while retaining initial, remembered and default
selection precedence. Portable Windows and Linux tests and a focused Linux Native AOT fixture cover preparation,
failure ordering and cancellation; native GTK X11 and headless Wayland tests confirm that a valid initial folder wins
over a valid default. Shell-specific path error mapping remains different. GTK presents a
cancellation-only chooser while its worker waits. Allowing selection before a blocked probe completes would change
the WPF preparation ordering and needs a compatibility design covering stale navigation and late failures.

GTK's typed-name resolver now checks for disposal between names and between its two Unix parent-path lookups; link resolution also checks between inspection and target lookup. A lookup already blocked in the filesystem cannot be interrupted, and disposal can race the next check.

GTK acceptance completion rechecks the entry revision after reading native state and leaves a replacement probe installed by a nested response untouched. Initial acceptance capture tracks response generations so a nested response or disposal supersedes an older capture, and cancel or disposal cancels pending validation. The first native selection read is retried up to three times when callbacks change the entry revision; continued changes leave the chooser open for another attempt. Final chooser reads do not queue validation after a revision change, and exceptions from a stale revision do not dismiss the chooser. The resolver records its folder, entry text and original selection, and the session checks them against subsequent reads, allowing the cleared-selection forms caused by navigation reconciliation; it also checks state again after reading names during capture and completion. Before reconciliation clears an older selection, it checks that the response is current and that the folder and selection have not changed during the entry update; a synchronously reported fresh selection is left intact for a later attempt. During a clear, a later nonempty selection notification is reflected after GTK has reported an empty selection, and nested clear guards restore their previous state. A different selection still visible after the clear supersedes the older capture, while a stable entry edit remains usable when GTK reports no different selection. Linux X11 tests use a synthetic stale navigation snapshot to exercise real clear-time callbacks in both edit/selection orders and also exercise a clear initiated by an entry edit. During programmatic entry updates, RPF uses a separate GTK buffer with the same character limit to identify the expected truncated text; different text from later changed handlers or a coalesced earlier notification is retained as an edit. Portable acceptance tests and isolated Linux X11 native tests cover these cases. Edits ending at the same expected text cannot be distinguished by value. During a native clear, a scoped GLib emission hook observes the empty or current-folder fallback before ordinary selection handlers and filters notifications to the active chooser; its state is released by GLib after hook removal. Fedora X11 and headless Wayland tests cover earlier-connected handlers selecting a replacement, both edit/selection orders, and an unrelated second chooser emitting a signal during the clear. Earlier emission hooks or class handlers that change state before RPF observes it, unavailable hooks, selections lost before the native clear returns, delayed or partial multiselection notifications, asynchronously applied selections, changes between individual native reads and delayed navigation reconciliation remain incomplete or unverified.

GTK now preserves a newer folder-name edit when a notification repeats the last local selection from a previous folder, in any order and with matching occurrence counts, and the chooser is recognizably browsing, including after an intermediate folder without a selection. A current direct-child selection, different selection, search mode, recent mode, or an unrecognized GTK layout keeps the prior notification behavior. Isolated GTK tests inject the delayed selection and exercise fresh child and search controls. The naturally occurring event ordering and corresponding WPF behavior remain unverified; partial, previously unobserved or older selections can still overwrite an edit. Mode recognition uses GTK template children and falls back to the previous behavior when they are unavailable. [GTK 3's chooser implementation](https://github.com/GNOME/gtk/blob/gtk-3-24/gtk/gtkfilechooserwidget.c) reports no current folder in recent mode, while search mode can select results elsewhere, so a blanket direct-child filter remains inappropriate.

GTK root and initial-directory discovery, GTK custom places, and Cocoa preflight also check cancellation between directory-resolution stages. GTK selected-link resolution checks again before both optional spelling-preservation lookups. Cocoa checks again after a known-folder lookup before starting its filesystem lookup. The current filesystem call remains non-interruptible, and cancellation can race a check; native Cocoa behavior remains unverified.

A clean strict Fedora Native AOT folder-dialog smoke publish from `a2e28b960` failed with 356 emitted analysis diagnostics (353 distinct), including 277 `IL3050` and 30 `IL2111` lines, and produced no executable. The [smoke fixture](../validation/FileDialogs/AotSmoke/README.md) records the toolchain and limitations. Generated registrations and dynamic XAML and dependency-property descriptor paths still need fixes; the earlier incremental executable does not establish full Native AOT compatibility.

Applying the registered default property-path name lookup to the same archive removed its three emitted `ResolveType` `IL2026` diagnostics; the strict publish still failed with 353 emitted diagnostics (352 distinct) and no executable. These results cover the comparison snapshot only.

A strict Fedora Native AOT reanalysis of an `e5bb25d22` source archive failed with 365 emitted analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines, and produced no executable. A synchronized `cc7c54e1c` snapshot retaining managed caches failed forced native reanalysis with 361 emitted analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines; no new executable was verified. Framework element factories offer [constructor registration](../validation/FrameworkElementFactoryTypeRegistryAot/README.md) for registered-only applications; the generator discovers direct C# `typeof` factory types, while runtime-resolved types still require registration. Factory-created Grid row and column definitions are added to their corresponding collections, while ordinary visual children continue through the panel child path. Factory parents with children require `IAddChild` during sealing and are rechecked at construction; `ItemsControl` implements that contract and declares `Items` as its XAML content property. Compiled XAML supports ordered, normalized text and string items for its known items-control types, including inherited xml:space and neighboring TrimSurroundingWhitespace metadata; application-defined item-control content still follows the existing markup-interface path, and broader compiled XAML whitespace parity remains incomplete. A focused Linux Native AOT fixture verifies the inherited attribute metadata check, but does not establish end-to-end application AOT support. XAML dictionary-entry CLR fallback supports [registered public property metadata](../validation/XamlDictionaryEntryAot/README.md) when its reflection switch is disabled at publish time; ordinary reflection remains the default. A strict Fedora folder-dialog publish on a snapshot based on 98e62a882 with task files overlaid and managed caches retained, with that switch disabled, still failed with 358 emitted analysis-error lines and no verified executable; the earlier two ReadDictionaryEntry IL2075 diagnostics were absent, but other reader reflection diagnostics remain. Full template and folder-dialog AOT support remains incomplete. The [smoke fixture](../validation/FileDialogs/AotSmoke/README.md) records the scope and toolchain.

An isolated GTK X11 test controls launch-identity discovery across folder acceptance. Completion during the bounded
modal wait is reflected in the persisted command; a reader still blocked at the deadline uses a fallback that is not
rewritten later and can omit the managed entry assembly and host options. Registration happens before modal return.

GTK restores the current hidden-file preference before hiding or destroying a chooser forced visible by
`ShowHiddenItems`, for folder, open-file and save dialogs. An isolated X11 test covers file-dialog cancellation,
acceptance and an external preference change; a concurrent change between the settings read and restoration remains
possible, and restoration requires the GTK settings schema. The X11 test also checks returned hidden file names after
acceptance and per-client history, including a veto followed by retry for an open dialog.
When a mapped chooser changes hidden visibility, RPF leaves its final choice for GTK to persist rather than restoring
the original preference. X11 and headless Wayland tests cover a chooser action in folder, open and save choosers,
changing the folder choice twice, and an unchanged visibility notification. Concurrent external settings and chooser
changes remain subject to ordering limitations; physical keyboard and pointer input were not exercised.

Linked GTK acceptance-session tests on Windows and Linux cover a new response, cancellation and disposal during
committed tree-navigation replay. Only the replacement response publishes a result in the tested callback sequence.
These tests use simulated chooser callbacks and do not verify native GTK event ordering.

A WPF 10.0.13 desktop probe found that a local root created after the dialog appears does not become its
navigation root, while a preexisting root does. GTK consumes a missing initial probe result only once;
its asynchronous sampling can still occur after the WPF configuration point. See the
[root appearance oracle](../validation/COHORTS.md) for the observed scope.

XAML serialization-method lookup has an opt-in registered-only path for public and nonpublic methods; see
[the focused fixture](../validation/XamlShouldSerializeAot/README.md). Direct and stable-local default-schema reader
roots and their property and collection initializer chains, including existing collection members, receive limited generated registrations; other cases need manual registration. This does not establish complete XAML or
folder-dialog Native AOT support.
Dictionary-entry metadata generation also recognizes stable local default-schema reader roots and dictionaries in
their property and collection initializer chains; other runtime-selected and nested dictionaries still need explicit registration.
Read-only XAML collection Add-method lookup has an opt-in registered path; see the
[focused fixture](../validation/XamlCollectionMethodAot/README.md). Limited reader-root collection types receive
generated registration; other cases remain manual. This does not establish complete XAML or folder-dialog Native AOT support.
XAML collection schema classification and method discovery also have an opt-in registered-only path;
limited reader roots, declared properties and closed collection interfaces receive generated registrations;
runtime-selected and other unsupported types still require manual registration. See the
[schema fixture](../validation/XamlCollectionSchemaAot/README.md) for its scope and limitations.
XAML writer dependency-property field lookup has an opt-in registered-only path for exact runtime and
attachable owners; see the [field fixture](../validation/XamlDependencyPropertyFieldAot/README.md).
Direct `GetXamlType(typeof(T))` calls and constructed or stable-local reference-type writer roots generate registrations
for nameable types; runtime-selected owners and other uses require manual registration. Full XAML and
folder-dialog Native AOT support remain incomplete.
XAML schema constructor, property, event and attachable-method enumeration has an opt-in registered-only
path. Limited reader roots, nested initializers, direct schema lookups and constructed writer roots receive
generated exact-type registration; see the [member fixture](../validation/XamlSchemaMemberAot/README.md).
The same registration supports reader constructor-argument and protected-root property enumeration, schema
invoker construction, authorized writer constructor lookup and XML writer positional-argument lookup.
The folder-dialog [AOT smoke fixture](../validation/FileDialogs/AotSmoke/README.md) provides an opt-in combined
registered-only configuration; a clean Fedora publish with those switches still failed analysis.

Cocoa's shared folder-history cache retains an uncontended storage observation for a later read outage. Overlapping
reads and reads crossing a local write do not replace the fallback; cancelled reads do not update it. A read that
overlaps a local accepted write returns the local directory, while other overlapping reads can still return their
own samples. A later uncontended read can observe an external update. Managed and focused Native AOT tests cover
these cases, while native macOS dialog persistence remains unverified.
Cocoa folder-name state and the shared selection formatter now handle repeated trailing separators when comparing
folders, recognizing children and displaying names. Windows and Linux tests cover selected path spellings; native
macOS notification and selection behavior remains unverified.
GTK folder-name and acceptance state also recognize equivalent folder spellings with repeated trailing separators,
without changing exact selection snapshot comparisons. A Linux X11 chooser test injects the equivalent spelling into
managed state to exercise the real callback; native Wayland and macOS dialog behavior for this case remain unverified.
The shared folder-name state currently accepts a Unix directory that exists but cannot be enumerated by the process.
A non-root Linux X11 chooser test also accepts a typed mode-000 folder for both `ValidateNames` settings. A WPF 10.0.13
native oracle accepted a prefilled folder whose ACL denied enumeration and traversal, for both settings, and observed
the selected folder in `FolderOk`. These are specific observations; Unix permissions and Windows ACLs are not identical,
and other access failures and native Wayland and macOS panel behavior for this case remain unverified.

For Cocoa `OpenFolderDialog.AddToRecent`, the native registration mechanism and its
observable behavior remain open. Apple's [`NSDocumentController` recent-document
API](https://developer.apple.com/documentation/appkit/nsdocumentcontroller/notenewrecentdocumenturl%28_%3A%29)
describes an application's Open Recent menu and requires non-document applications
to handle open requests; this alone does not establish equivalence to WPF's Shell
recent-folder behavior. Folder entries, cancellation, vetoes, multiple selections,
and interaction with existing application recent items still need native macOS
verification before choosing or claiming an implementation.

### Microsoft.Win32
- `Microsoft.Win32.OpenFolderDialog` (class) - 10 members (partial: derived CommonDialog implementations permit dispatcher shutdown during or before presentation as in WPF, while built-in Unix item dialogs still require a live dispatcher; CommonDialog centers legacy hook windows on the owner monitor on Windows and permits same-instance nested presentation as observed in WPF 10.0.13, preserves nested managed-owner scopes, leaves the managed owner enabled state unchanged in the CommonDialog base as observed in WPF while Unix hosts with an input-modal lease suppress owner input without changing that state even without a native close lease; hosts without an input lease still temporarily change it, and native close protection remains a separate capability; built-in Wayland and Cocoa hosts discard native input packets while disabled and cancel active managed pointer gestures, and the built-in Wayland host ignores compositor close requests dispatched during a native item-dialog lease while allowing programmatic close; ownerless Cocoa panels use an application-modal loop with bounded dispatcher pumping, while native modality, Cocoa titlebar, popup, and final event-pump behavior remain unverified or incomplete, and checks the WPF noninteractive-process guard after the permission hook and before owner resolution, with real noninteractive Windows verification pending; Windows Shell path parsing ignores only missing-file and missing-path HRESULTs and propagates other failures using WPF mappings, requests IShellItem2, resolves known-folder custom places via the same fixed-length filesystem-path lookup as WPF, reuses the resolved initial Shell item for default and initial folder setters when no default was specified, and applies name and title before options as in WPF, native show results follow HRESULT success semantics, failed event unsubscription propagates its HRESULT while releasing the local COM sink, folder-changing callbacks return the WPF E_NOTIMPL result, ownerless dialogs use the active HWND, the application parking HWND during Application.Run, or a temporary hidden owner, with Windows tests covering parking reuse across threads and its exit lifetime; the parking window handles tested application activation and session-ending messages, while broader native delivery and callback failure behavior remain unverified, and explicit owners require a nonzero HWND from an open host whether visible or hidden; WindowInteropHelper can prepare a hidden Windows HWND and apply or update its native owner, while full source and ownership parity remain incomplete; GTK supports Wayland transient parenting when xdg-foreign-v2 is available, with a compositor trace confirming the unique active owner on Sway; GTK owner closure cancels chooser frames with tested folder-callback outcomes on Wayland and a foreign X11 host; GTK close requests defer chooser destruction until managed cleanup, verified through GTK on X11 and headless Weston Wayland but not with compositor-originated requests; GTK modal loops and Wayland parent-export waits ignore dispatcher exit-frame requests while remaining shutdown-aware, with isolated X11 and headless Weston Wayland chooser tests, a Wayland nested confirmation test, and simulated export tests; Cocoa sheet frames also ignore exit-frame requests while stopping on dispatcher shutdown, with portable completion, cancellation and shutdown tests; native Wayland parent-export and native Cocoa sheet behavior for these requests remain unverified; GTK modal loops propagate captured callback failures after frame cleanup even when dispatcher errors are handled, with isolated X11 and Wayland recovery tests; GTK modal loops retain the first response and stop starting new native iterations after the frame ends; GTK can parent to a custom X11 host exposing a live XID and matching display, while the built-in Linux window backend remains Wayland-only and native Wayland parenting without xdg-foreign remains incomplete; GTK and Cocoa leave a root-only folder dialog's initial location to the native chooser, consistent with a fresh-client WPF probe; GTK adds a separate expandable tree for an existing representable RootDirectory, synchronizes its selection with representable chooser navigation, refreshes expanded folders using filesystem watches, and does not restrict navigation; checks watched directory identities for parent and link-target replacement with a periodic fallback, skips cyclic links without blocking sibling rows, monitors symbolic-link entry changes, and periodically rescans loaded directories containing visible links for external target changes, inserts new rows with a forward sibling scan, and uses separate process-wide foreground and periodic lanes of two workers each for directory snapshots across dialog lifetimes, cancels queued work on disposal or subtree removal and cooperatively stops running Linux directory and .hidden policy scans between setup operations, reads and link classification calls, discarding incomplete snapshots; a filesystem call already blocked must still return before cancellation can take effect; tracks in-flight invalidation without retaining forgotten path history, accepts snapshots invalidated only before their read starts, checks Linux directory stream identity before and after enumeration with descriptor-relative classification where supported, falls back to path-based classification when identity is unsupported, and schedules queued work even when delivery fails; two indefinitely blocked workers in a lane can still delay that lane, and a foreground request for an already-running path waits for that read, while watcher setup publishes only current reservations without holding the monitor lock across filesystem setup, watcher retirement detaches immediately and runs cleanup on a separate bounded worker lane with X11 and Wayland blocked-cleanup tests, and watcher errors queue recovery before cleanup, watch setup and identity brackets now use a separate bounded worker lane with per-path retirement tokens and snapshot ordering, but indefinitely blocked watch workers or parent identity checks can delay preparation and snapshots, folder-tree roots resolve symbolic-link parent traversal before checking existence on separate bounded workers, with delayed attachment and blocked cancellation tested on X11 and Wayland, while folder initial, remembered and default hints resolve on a separate bounded worker lane with dispatcher pumping; when initial-folder or custom-place resolution is pending, GTK presents the chooser with navigation and acceptance disabled and Cancel available, restoring the prior sensitivity after preparation; an isolated X11 XTest Escape key press and release also cancels while the initial-folder worker remains blocked; the same synthetic key input passes through a private nested Weston Wayland seat, while physical keyboard input remains unverified; GTK setters and custom-place shortcut installation remain synchronous, custom-place resolution and existence checks use a separate bounded worker lane with focused Linux Native AOT verification; GTK and Cocoa custom places resolve Unix parent components through the filesystem, preserve final links and reject missing intermediates, with Linux managed, GTK and focused Native AOT tests but native Cocoa behavior and replacement races unverified, and blocked workers can delay presentation or discovery, indefinitely blocked cleanup can retain resources, GTK model-update latency, replacement races, initial missing-root Shell behavior, root hint replacement races, WPF refresh timing, selection behavior, Shell placement and ordering remain unverified or incomplete; the portable GTK directory reader detects visible symbolic links including dangling links for periodic target refresh, with non-Linux GTK runtime behavior unverified; GTK respects its existing hidden-file preference when ShowHiddenItems is false and refreshes loaded root-tree folders when chooser visibility changes; before a forced-hidden folder chooser is hidden or destroyed, it restores the latest readable GTK preference so the forced setting does not normally persist, while GTK still writes on unmap and a concurrent external preference change can race that write; GTK and Cocoa resolve typed Unix parent components and initial, remembered and default folder hints through the filesystem before lexical normalization, preserving final links for DereferenceLinks, with Linux managed, focused Native AOT and native GTK tests but native Cocoa and replacement races unverified; GTK and Cocoa capture DereferenceLinks for each presentation and resolve selected directory links with trailing separators and relative targets beneath linked ancestors without changing non-link spelling; focused Linux Native AOT and GTK X11/Wayland tests pass, while native Cocoa and filesystem replacement races remain unverified, with GTK veto and retry coverage but native Cocoa and interactive Windows shortcut timing unverified; GTK displays the prefix before NUL in an initial folder name, and Cocoa uses that prefix for its name state and entry; a Windows WPF 10.0.13 Shell probe also selected an existing prefix folder, and both Unix backends ignore invalid UTF-16 after the terminator in the initial name and explicit initial/default directory hints while still validating the used prefix; WPF probes opened existing prefix directories for both directory options; Cocoa native behavior remains unverified; GTK accepts existing relative directory hints as a documented Unix convenience, normalizes them before combining filenames, and supports selected directory links and rejects selected or used input paths that cannot round-trip as .NET UTF-8 paths; non-Windows ownerless dialogs can select a managed host reporting active state; Wayland seat changes retire stale input and clipboard devices and bind an available replacement; detaching a focused surface clears keyboard state, keyboard focus can disambiguate active owners for one advertised seat, with isolated Weston verification of managed modal ownership; concurrent multi-seat input and independent native transient-parent verification for ambiguous owners remain incomplete; Cocoa captures dialog options, then prepares folder hints and history, resolves the root with cancellation between filesystem operations, validates the folder name and finally enumerates and resolves custom places one at a time before panel presentation, pumps managed and AppKit events while waiting, and abandons delivery on owner closure or shutdown; empty requests without a history client bypass saturated workers, while blocked workers, synchronous process-directory capture and AppKit operations can still delay progress; accepted client-history writes run on a separate two-worker queue while the dispatcher and AppKit events are pumped, preserving enqueue order per client and permitting another client to progress during one stalled write; queued writes are removable on closure, but two blocked clients delay later commits, pending work is not capacity-bounded, and an already-running write can persist after closure; native Cocoa behavior remains unverified; history disk I/O no longer holds the store reconciliation lock, writes are serialized per client, and per-client in-flight versions prevent stale reads changing newer recovery state, and native macOS timing and interaction remain unverified; Cocoa composes a separate rooted outline tree with its folder-name and places accessory, uses bounded background snapshots and periodic refresh, and follows lexical chooser navigation without restricting it; the Unix snapshot reader decodes raw directory names strictly, skips malformed UTF-8, and rejects a stream whose device/inode no longer matches its path; supported identity lookups also classify entries relative to the open descriptor and check parent and link-entry identity around link resolution; unsupported identity lookups retain path-based fallback, while per-entry and post-check races and Darwin runtime remain unverified; relative roots use the process directory captured before startup event pumping, root parent components are resolved through the filesystem on bounded workers, and existing roots are attached on the panel dispatcher, while probe timing and native AppKit interaction, resizing, lifetime, filesystem and AOT behavior remain unverified; Cocoa composes a folder-name entry with its custom-places accessory, retains selected children when a transient current-folder report is observed, reconciles an unreported folder change and direct-child selection at acceptance, remembers newer valid selections for retry, preserves edits made after navigation, recognizes existing external initial native selections as possible resolved alias targets before their notification, preserving initial current-folder and child multi-selections in either alias mode, and recognizes a known preceding-folder selection as stale when AppKit alias resolution is disabled; a deliberate reselection of the same old path is indistinguishable, mixed selections retain unambiguous new direct children while ambiguous external paths keep the prior behavior, resolved aliases retain the prior behavior, and native macOS ordering remains unverified; Cocoa orders out completed panels before validation or FolderOk callbacks, rejects malformed UTF-16 in used folder paths, and has managed link normalization; Cocoa captures custom-places callback failures and its panel pump stops the managed frame and rethrows accessory failures after cleanup, with native failure timing unverified; Cocoa observes committed managed owner closure to stop panel frames, retries and history updates, and uses a native modal timer to pump bounded dispatcher work and abort validation alerts after owner closure, with portable tests but native sheet dismissal, alert cancellation, nested picker modality and notification timing unverified; GTK and Cocoa persist accepted folder locations for the client captured when the dialog opens, with conservative recovery after storage failures; full Shell state and persistence timing remain incomplete; GTK X11 verifies that a throwing FolderOk callback restores previous names and permits another chooser; GTK folder-name entry preserves edits and direct-child selections across simulated delayed folder callbacks, and reconciles known navigation at acceptance with veto-and-retry tests on X11 and Wayland, and follows selected-child, quoted multi-name, and sibling-navigation behavior observed in WPF, and accepted-only recent registration is implemented, with isolated X11 and headless Wayland persistence tests after a delayed dispatcher and remaining name-entry and persistence limitations; Linux X11 has a focused Native AOT chooser smoke test that passed on an earlier revision, but a clean strict publish at 48e06104f fails with registration and additional reflection diagnostics and produces no executable; KeyTime and RepeatBehavior number and duration converter paths and Duration instance formatting now use registered types, FigureLength uses the WPF Type-based converter attribute, property-path indexer conversion uses registered converters, key, modifier and mouse-action value serializers and ParserContext XML whitespace conversion use current registered converters, but registered converter lookup restores type registration when provider removal exposes an unregistered provider, handles same-thread provider reentry and permits retry after registration failure, with Windows managed and Linux Native AOT fixture coverage; enum-registration and other AOT diagnostics remain; GTK open and save file initial hints use a cancellable bounded worker with Windows and Linux portable tests, Linux Native AOT fixture tests, and X11 and headless Wayland chooser tests; GTK setters remain synchronous, running shortcut lookups cannot be interrupted, shared worker exhaustion and mutation during enumeration remain risks, an intermittent GTK image assertion and Windows Shell comparison remain unresolved; file-dialog per-dialog recent-history control, Windows-style navigation tree, and other GTK option and ownership parity remain; Cocoa does not implement AddToRecent, GTK and Cocoa do not apply ValidateNames to folder acceptance; a Windows WPF probe rejected nonexistent folders and invalid Windows names for both settings, while other Shell validation behavior remains unverified, and Cocoa option parity and native macOS verification remain)

### System.Windows

Application-pack image and profile loading now uses the resource assembly shared with `Application.ResourceAssembly`.
Its setter follows WPF's published entry-assembly and single-assignment rules. Ten focused Fedora 45 cases passed,
including a simulated host-supplied assembly, unqualified resources and explicit component resources; the showcase
image gallery also passed on headless Wayland. A native Fedora 45 host with no managed entry assembly verified the
public resource-assembly setter, unqualified image and profile lookup, and named-component lookup without an assigned
resource assembly. The Windows WPF oracle and showcase cross-built; Windows runtime behavior and visual parity remain
unverified. See [the hosted-resource validation](../validation/COHORTS.md).

Tested `FrameworkElement` size changes publish the retained clip before deferred, coalesced actual-size notifications. RPF uses weak dispatcher queue entries so abandoned detached elements can be collected; WPF retains a strong pending chain. Windows RPF execution and other layout notification cases remain unverified.

An internal BGRA bitmap profile-pair primitive batches Windows MSCMS conversion and preserves alpha. On the tested Windows x64 WPF 10.0.13 host it matches nine profile pairs over 4,913 RGB samples each; the result may depend on the Windows color-management configuration, so the stored grid references are opt-in with RPF_WPF_ICC_GRID_REFERENCE=1. The managed RGB matrix/TRC path works cross-platform but is approximate: one tested wide-gamut channel differs from WPF by 22 byte values. ColorConvertedBitmap uses this primitive for Bgra32 and Pbgra32 output and accepts raw snapshots or host-decoded 8-bit RGB and RGBA PNGs; other encoded source formats, destination formats, embedded-profile handling, bitmap profile metadata and full color-conversion parity remain incomplete.

The managed RGB matrix profile path accepts ICC v2 and v4 parametric curves, including a genuine v4 sRGB profile checked against Windows color management. The fallback standard profile now contains the required copyright tag and v2 sampled tone curves; Windows color management accepts it. An internal profile-pair transform preserves wide-gamut values through the ICC connection space and has been checked against selected LittleCMS samples. This approximation is not yet connected to bitmap conversion or established as WPF-equivalent; bitmap conversion and LUT profiles remain incomplete.

Bitmap snapshots retain native raw pixels through cloning while providing straight-alpha BGRA for rendering and PNG export. The WPF `BitmapSource.Create`, `Format`, `Palette` and `CopyPixels` APIs support raw Bgra32, Pbgra32, Bgr32, Bgr24, Rgb24, BlackWhite, Gray2/4/8 and Indexed1/2/4/8 snapshots; other creation formats and most native-format access for encoded images remain unsupported. Default decoding of uncompressed 24-bit BITMAPINFOHEADER BMPs without a color table, with complete padded rows and supported dimensions, exposes WPF-style Bgr32 pixels while retaining the encoded bytes; BitmapImage PreservePixelFormat exposes Bgr24 for that BMP variant; other headers and formats remain incomplete. CreateOptions retains its tested dependency-property coercion and clone behavior, but DelayCreation, IgnoreColorProfile and IgnoreImageCache semantics are incomplete. Conversion eagerly allocates BGRA pixels in addition to native storage, which increases memory use for packed images. Shared WPF 10.0.13 and portable tests cover representative strides, array offsets, validation, unusual DPI, cross-thread frozen cloning and byte-preserving crops. Packed grayscale tests compare all sample levels, padded rows and cropping against WPF; indexed tests cover palette ownership, scRGB quantization, aligned and unaligned crops, and unmanaged buffers; unused low bits in an unaligned crop are not compared because WPF's values vary. Pbgra32 rendering uses native premultiplied pixels; straight-alpha export matches the observed Windows x64 WIC fixed-point and binary-alpha block behavior, which may vary with processor features or architecture. WPF conversion and Skia rendering tests cover representative colors and missing palette entries. Both Skia image and image-brush paths consume raw snapshots. PNG export quantizes representable DPI; HTML, XAML package and RTF cases round-trip, and a simulated clipboard transport receives PNG bytes. PNG color-profile metadata and color conversion integration remain incomplete.

The Skia bitmap decoder preserves tested BMP and PNG pixels-per-meter resolution, GIF pixel-aspect resolution, and JPEG JFIF/EXIF density as observed in WPF 10.0.13, including zero density and tested metadata ordering and malformed EXIF cases. For complete GIF images in the supported bounded LZW subset, the first image rectangle and Indexed8 local or global palette are retained, including tested transparency, interlacing and dictionary growth; direct BGRA decoding, rendering and PNG export use that rectangle. The additive RPF host interface `IImageFrameDecoder` returns frozen raw GIF image snapshots in order, with tested WPF palette-transparency carryover; this path accepts end-of-input after a complete image or extension block without a trailer, and tested partial image data retains complete sub-blocks while leaving missing pixels at index zero. Truncated extensions, invalid LZW data and other malformed inputs remain incomplete. It limits the frame count to 4096 and aggregate pixels to 67,108,864, which can still retain roughly 320 MiB of indexed and BGRA snapshots plus temporary allocations. First-image decoding falls back to Skia for unsupported or malformed data. BitmapDecoder and BitmapFrame expose partial stream, absolute-file and pack URI factories with frozen decoded frames. Registered package parts and generated application resource paths, including case variation, are compared with WPF. Encoded input is limited to 32 MiB, cache options use snapshots, and HTTP decoder downloads, including a redirect, publish tested frame, clone and decoder notifications on the owning dispatcher; HTTPS, HTTP response caching (CacheOnly currently always misses), additional delayed-decoding cases, source lifetime, metadata, in-place writing and other WPF frame and decoder behavior remain incomplete or unverified. HTTP DelayCreation now retains downloaded bytes until a decoder is requested, including tested placeholder, clone, frozen-frame and invalid-data cases; bitmap conversion remains incomplete. BitmapSource exposes download state and event subscriptions with WPF-style unique handlers and Freezable checks. HTTP BitmapImage downloads use a placeholder and dispatcher notifications, including progress, failure, completion and pending clones; tested converted bitmap chains refresh after completion. Explicit DelayCreation defers tested file, stream and HTTP reads until pixel access, including frozen sources and captured XPS origins; other delayed creation, stream lifetime and cloning cases remain incomplete or unverified. HTTPS, download caching and broader streaming and failure behavior remain incomplete or unverified.
JPEG frames expose tested EXIF IFD1 embedded JPEG thumbnails as frozen Bgr24 snapshots at 96 DPI; the JPEG decoder-level thumbnail remains null. Tests cover both TIFF byte orders, absent and malformed thumbnail pointers, an ignored JFIF RGB thumbnail, first usable thumbnail selection across EXIF segments, tested TIFF compression values and duplicate thumbnail tag selection including zero and out-of-range offsets and lengths. OnLoad validates tested thumbnail directory bounds, TIFF field types and counts, ordered missing-field cases, duplicate offsets and unsigned offset-plus-length overflow across EXIF segments; tested OnDemand cases retain their observed thumbnail behavior. The additive host interface IImageContainerOnLoadValidator supplies this validation. Nested TIFF type-13 directories receive bounded OnLoad validation for tested pointers, counts, duplicate compression and child/grandchild truncation; cyclic metadata is bounded but WPF cycle behavior is unverified. Other EXIF field types, metadata combinations, deferred cases and JPEG pixel-decoding differences remain incomplete or unverified.

The Skia host decodes tested single-entry ICO PNG and 1/4/8/16/24/32-bit DIB frames as straight Bgra32 at 96 DPI, including tested alpha and AND-mask behavior. Uncompressed 16-bit RGB555 frames use a managed decoder and expose Bgr565 thumbnails; raw Bgr565 bitmap creation and conversion are also supported. It enumerates tested multi-entry RGBA8 PNG icons when entries are all square or all single-row and directory dimensions match the payload, and equal-sized, equal-depth uncompressed 1/4/8/16/24/32-bit DIB icons in those shapes. Uniform ties with matching directory metadata use the WPF-observed gap ordering; other PNG ties with four or more entries and unimplemented multi-entry orders are rejected. Frame thumbnails are decoded lazily in their tested native pixel formats through the additive `IImageFrameThumbnailDecoder` host interface. Indexed thumbnails use tested quantized nearest-palette mapping with opaque lookup alpha; other DIB headers and compression, additional mask cases, malformed-file parity and format-specific decoder types remain incomplete. ICO decoding limits input to 32 MiB, entry count to 4096, aggregate pixels to 67,108,864 and aggregate encoded frame work to 64 MiB.

- `System.Windows.Application` (class) - 0 members (partial: `SessionEnding` is raised for WM_QUERYENDSESSION on Windows, for `applicationShouldTerminate:` on macOS (Logoff, or Shutdown after NSWorkspaceWillPowerOffNotification; Command-Q is reported as Logoff), for the login manager (PrepareForShutdown with a delay inhibitor) and the GNOME session manager (QueryEndSession, EndSession, EndSessionResponse) on Linux through the additive `PresentationRuntime.SessionEndingBackend`, and for SIGHUP and SIGTERM on Unix desktops (awaiting verification: the Linux transport runs against a private bus with fakes only, the macOS delegate is not compiled or run, the Windows path is not run on Windows; KDE has no query that a client can answer, and the login manager does not wait for an answer, so a handler cannot cancel a shutdown there); `StartupUri`, `LoadComponent(Uri)` and `LoadComponent(object, Uri)` use the compiled root registry that the XAML compiler fills in the generated `InitializeComponent` of the application (a `Window` is shown, any other root such as a `Page` is hosted in a `NavigationWindow`); embedded BAML needs `RPF.Baml` as the root loader, a root class needs a public parameterless constructor for the generated registration, a referenced library registers its own roots through `RPF.Presentation.CompiledRoots.Register`, and the compiler emits `PageFunction<T>` roots for `x:TypeArguments` (awaiting verification: compiled and run on Linux only); see [navigation](navigation.md))
- `System.Windows.ColorConvertedBitmapExtension` (class) - 0 members (partial: space-delimited markup, URI-context validation, local-file loading, the FormatConvertedBitmap intermediate and Bgra32 profile conversion work through direct use and runtime XAML. Registered package image and profile parts support absolute and relative pack URIs through direct use and runtime XAML, with XPS origin containment for bitmap URIs including external files. Entry-assembly content and generated resources and referenced-assembly generated resources resolve through tested `;component` paths, including version qualifiers and weak-name tokens; strong-name mismatch behavior, resource-manager cache collisions and additional URI forms remain incomplete or unverified. File and registered package profiles now match tested WPF empty, malformed, truncated and trailing-byte behavior; application content and resources use the same reader. ColorContext checks that the ICC tag table fits within the declared profile length, while preserving WPF acceptance of the tested invalid tag payload ranges; broader profile validation remains incomplete or unverified. HTTP color-profile loading supports synchronous snapshots, redirects and tested error and ICC-length behavior; HTTP images load asynchronously and update the tested conversion chain. Trusted loopback HTTPS profile snapshots, redirects and the extension conversion chain pass on Fedora 45. A trusted loopback HTTPS image also completes the extension conversion chain; BitmapImage HTTPS downloads and redirects pass alongside the HTTP cases in nine focused Fedora 45 tests. The Windows WPF oracle cross-builds but has not run on Windows; other TLS configurations, broader streaming and failure behavior remain unverified. The WPF FileFormatException fallback handles structurally identified four-channel CMYK lut16 profiles; other profile mismatches and strict Native AOT remain incomplete or unverified. Color conversion now covers RGB lookup table and matrix profiles through the Bgra32 intermediate; GRAY and CMYK source or destination profiles raise the FileFormatException fallback, which returns the intermediate bitmap, for every such profile rather than only structurally identified CMYK lut16 profiles. The remaining limitations are those of ColorConvertedBitmap. Profiles also load from pack://siteoforigin:,,,/ (a file beside the application; missing file raises FileNotFoundException). Component identity matching mirrors WPF's SafeSecurityHelper.GetLoadedAssembly and RPF has no resource-manager cache, so the cache collisions of WPF's ResourceContainer cannot occur. Images and profiles also load from pack://siteoforigin:,,,/ and from ftp: (anonymous and credentials, EPSV and PASV, protocol errors, connect failure; Net/FtpDownload.cs), and the XAML compiler emits the extension for compiled XAML (awaiting verification: Windows comparison of the FTP and siteoforigin errors; tested on Linux only). Strong-name mismatch exception types are those of Assembly.Load and are checked only for the cases in BitmapComponentAssemblyContractTests (Windows run pending). Still open: strict Native AOT and other TLS configurations (unverified).)
- `System.Windows.DragDrop` (class) - 0 members (partial: drag and drop inside the process works on every platform and with other applications on Wayland; on macOS the content view is an `NSDraggingDestination` that feeds the native drop pipeline and `DoDragDrop` starts an `NSDraggingSession`, compiled against the macOS reference with the conversions tested on Linux and never run on a Mac (AppKit owns the cursor and the drag image, so a cursor set in `GiveFeedback` is ignored, and a session cannot be stopped from the source); on Windows the drop target (`RegisterDragDrop` on every top-level window) and the drag source (system `DoDragDrop` over a hand-written `IDataObject`/`IEnumFORMATETC`/`IDropSource`, with `QueryContinueDrag`, `GiveFeedback` and the standard cursors) are written as Native AOT COM objects for `CF_UNICODETEXT`, `CF_TEXT`, `CF_OEMTEXT`, `CF_HDROP`, `CF_DIB`, `CF_DIBV5`, `CF_BITMAP`, `HTML Format`, `Rich Text Format`, `Xaml` and registered names over `TYMED_HGLOBAL`, `TYMED_ISTREAM` and `TYMED_GDI`, compiled for Windows with the layouts, mappings and COM objects tested on Linux through their own function tables and never run on Windows (verification only: a run against Explorer and another application); the Windows OLE clipboard (`OleSetClipboard` with delayed rendering, `OleFlushClipboard`, `OleIsCurrentClipboard`, `OleGetClipboard`, retries of any failed `HRESULT` 10 times after the first attempt, 100 ms apart, as upstream retries `OleSetClipboard`, `OleGetClipboard` and `OleFlushClipboard`, Win32 clipboard fallback off a single-threaded apartment), the shell drag image (`IDragSourceHelper` on the source, `IDropTargetHelper` on each window), `FileGroupDescriptorW` with `FileContents` by index as `TYMED_ISTREAM` and `TYMED_HGLOBAL`, `Shell IDList Array`, `CF_ENHMETAFILE`, `CF_METAFILEPICT`, `CF_DIBV5` with straight alpha, and `BitmapSource` values for dropped bitmaps are written for Windows and compiled; serialized .NET objects use the persistent object format of upstream (the identifier `FD9EA796-3B13-4370-A679-56106BB288FB` followed by MS-NRBF records, and JSON data as the class `System.Private.Windows.JsonData` of the library `System.Private.Windows.VirtualJson`) with `SetDataAsJson`, `TryGetData<T>` with and without a resolver, the `BinaryFormatter` switch checks (`System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization`, `Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization`) and upstream's exception types and messages; the reader and writer are reflection free (generic tables, no `MakeGenericType`, JSON through `JsonSerializerOptions.Default` metadata) for primitives, `string`, `decimal`, `DateTime`, `TimeSpan`, `nint`, `nuint`, arrays and `List<T>` of primitives and strings, `ArrayList`, `Hashtable`, `NotSupportedException`, `Point`, `PointF`, `Size`, `SizeF`, `Rectangle` and `RectangleF`; `IDataObject::SetData` on the managed data object stores a format only for the drag helper formats or after the shell drag image was set and otherwise returns `E_NOTIMPL`, and the managed `SetData` members of the wrapper of a native drop (`NativeDropDataObject`) hand text (UTF-8), byte arrays, readable streams, integers and `DragDropEffects` (32-bit) to the data object of the source through `INativeDropData.SetData` (`OleDropData.SetData` writes global memory with `IDataObject::SetData` on Windows; the default has no write path), which is how a target reports an optimized move; other values are not forwarded and a source that refuses leaves the drag unchanged; the WPF 11 data object is implemented by System.Private.Windows.Core, whose source was not available, so what upstream does for these calls is not confirmed; streams are saved to global memory from position 0 as upstream does; the layouts, mappings, delivery through the function tables and the order of the helper and clipboard calls are tested on Linux with replaced services (awaiting verification: nothing ran on Windows; a run against Explorer, another application and the real clipboard is open; on macOS no part of this has an API to use and the drag image record is stripped there; lazy rendering, unsupported types and `SetData` forwarding are written for Windows and compiled there, tested on Linux through the function tables and fakes, with no run on Windows with Explorer or another application and none on macOS where the drag backend is untouched). Tests: ManagedDataObjectRenderTests (Platform.Windows.Tests), NativeDropDataObjectForwardingTests (Platform.Tests), DataObjectSerializedObjectsTests (Presentation.Tests). Streams and `FileContents` are rendered lazily on Windows (`DragRecordRenderers`, `ManagedDataObject.Render`): the data object holds a renderer and reads the stream when the target asks for the format, once per request and from position 0 (other backends read it when the drag starts). Objects that are not one of the supported types, including `ISerializable` objects that need `BinaryFormatter`, are placed in the drag as a placeholder record and raise `NotSupportedException` (`0x80131515` at the COM boundary) when a target asks for them, as upstream does for unsupported types. A JSON entry is read as `object` through a type resolver (`TryGetData<T>` with a resolver; pinned by `JsonDataIsReadAsObjectThroughAResolver`); an untyped read stays refused, which is not confirmed against upstream. Not implemented and not verifiable: `Color` and `BinaryFormatter` payloads (no `BinaryFormatter` package: a class that only `BinaryFormatter` reads raises the upstream switch message when the switches are off and `NotSupportedException` when they are on), media other than global memory in `SetData` (refused with `DV_E_TYMED`), and a check of the medium types per format against upstream; the WPF 11 source available for comparison only forwards its NRBF serialization to System.Private.Windows.Core (no `Color` entry at the WPF level; `BinaryFormatter` only through an unsupported opt-in package and two switches) and the Core code of `IComDataObject.SetData` was not available, so whether WPF 11 supports these cases cannot be decided from source. A dropped bitmap is a `BitmapSource` on every platform. Additive RPF features: the reserved drag data record `RPF.DragImage`, the record names `FileContents#N`, the host encoding of MetaFilePict, the Win32 clipboard fallback where WPF throws `ThreadStateException`, the internal `DragRecordRenderers` seam and the default interface member `INativeDragDropBackend.BeginDrag` with renderers (backends that do not render lazily read the stream when the drag starts), and the public bridge `RPF.Presentation.DataObjectSerialization` (`TryEncode`, `TryDecode`, `IsUnsupported` and `Encode`) that the platform backends use for serialized objects (see [clipboard formats](clipboard-formats.md)). See [macOS host](macos-host.md) and [drag and drop](drag-and-drop.md))
- `System.Windows.MessageBox` (class) - 0 members (partial: macOS shows an NSAlert, implemented but not run on macOS; on macOS `RightAlign` aligns the message and the informative text to the right and `RtlReading` sets the right-to-left writing direction of both, `DefaultDesktopOnly` and `ServiceNotification` are documented no-ops, the option plan is tested on Linux and the NSAlert text code is not compiled or run here and does not mirror the buttons or the icon for right-to-left (awaiting verification: needs a macOS host))
- `System.Windows.SystemFonts` (class) - 0 members (partial: the six fonts follow the platform: the Windows non-client metrics and icon title font, the GNOME, KDE and GTK font settings on Linux resolved to an installed family, Helvetica Neue at the AppKit sizes on macOS; the default font of controls follows a later change of the message font (the root of a window takes it when shown and when a refresh finds a font changed); the Windows and macOS sources are compiled and their mapping is tested, not run there. See [system parameters](system-parameters.md))
- `System.Windows.SystemParameters` (class) - 0 members (partial: the screens, the work area, the pointer, wheel, drag, key repeat and caret settings, the menu delay and the animation switches follow the platform and raise `StaticPropertyChanged`; a refresh reports a change only when a value a consumer sees changed, and an unchanged Linux desktop costs five file system calls per second and no reads or allocations; the cursor, icon and small icon sizes follow GNOME (`cursor-size`), KDE (`kcminputrc`, `kdeglobals` `DesktopIcons` and `SmallIcons`) and GTK (`gtk-cursor-theme-size`, `gtk-icon-sizes`) on Linux and `GetSystemMetrics` on Windows, and the constants stay when the desktop holds no value (tested on Linux with fakes; the KDE `DesktopIcons` size approximates `SM_CXICON`; the Windows mapping is compiled and mapping-tested, not run there); the window frame, scroll bar, caption button and menu bar metrics stay constant because no desktop interface holds them (they come from the theme drawing, which RPF does not read); Linux screens come from Wayland only: a removed output leaves the screens (the next one becomes primary), the `zxdg_output_v1` logical position and size replace the mode-over-integer-scale values, a group of output changes raises one notification, and a window reads the preferred fractional scale (`wp_fractional_scale_v1`) and raises a notification when it changes, tested against a scripted compositor on Linux; a window renders at the fractional scale when the compositor also has `wp_viewporter` (buffer at the logical size times the scale rounded half away from zero, viewport destination of the logical size, buffer scale 1; pointer, touch, DPI, popups and subsurfaces use the fraction, the integer scale is the fallback), tested against a scripted compositor on Linux, awaiting verification: never run against a compositor that announces a fractional scale; the Windows and macOS sources are compiled and their mapping is tested, not run there)
- `System.Windows.Window` (class) - 0 members (partial: on macOS `MinWidth`, `MaxWidth`, `MinHeight` and `MaxHeight` reach `NSWindow.MinSize` and `MaxSize`, a chromeless resizable window gets the resizable style mask and the host follows the pointer for `WindowChrome.ResizeBorderThickness` edges, compiled against the macOS reference with the geometry and style rules tested on Linux and never run on a Mac; `Icon` reaches a Wayland compositor only when it offers `xdg_toplevel_icon_v1`; `ThemeMode` switches reach controls that already exist (tested on Linux), a switch walks with a key filter as the WPF `TreeWalkHelper` does (an element that reads no resource keeps what it resolved) and the application keeps the Fluent dictionary of each mode, scheme and accent colour it built, so a switch back merges the same instance and builds nothing (refresh counts tested on Linux; the filter covers elements without style, resource reference or refresh observer, and the `TreeWalkHelper` flags that are not about resources are not ported as a walk because RPF propagates them through the property engine); the backdrop and the dark title bar reach the host through `IWindowBackdropHost`: Windows sets `DWMWA_SYSTEMBACKDROP_TYPE`, extends the glass and sets `DWMWA_USE_IMMERSIVE_DARK_MODE` by build number as WPF does (tested through a fake DWM table, awaiting verification: never run on Windows), macOS adds an `NSVisualEffectView` below the content view and sets the dark aqua appearance (compiled against the macOS reference assembly and never run on a Mac; the material mapping is tested on Linux), Wayland blurs through the KDE blur protocol when the compositor has it (tested against a scripted compositor) and has no dark title bar; a window with a backdrop or extended glass clears its frame to transparent and presents with alpha on Windows, macOS and Wayland, and clears to `SystemColors.WindowColor` otherwise, as the background colour of the composition target does in WPF (`Window.Background` paints on top, so an opaque background still hides the backdrop; tested on Linux through a fake backend, the Windows and macOS paths are compiled and never run); on Windows the system menu items follow the window state and `WS_MINIMIZEBOX`, `WS_MAXIMIZEBOX` and `WS_THICKFRAME` on `WM_SIZE`, `WM_WINDOWPOSCHANGED` and when the frame is applied, and a right click on the caption opens the system menu (`_UpdateSystemMenu` and `_HandleNCRButtonUp` of `WindowChromeWorker`; the decision table is tested on Linux, the calls go through `IWindowsSystemMenuApi` with a fake and were never run on Windows). See [theme mode](theme-mode.md))

### System.Windows.Annotations
- `System.Windows.Annotations.AnnotationDocumentPaginator` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.AnnotationHelper` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.AnnotationResource` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.AnnotationService` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.Annotation` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.ContentLocatorGroup` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.ContentLocatorPart` (class) - 0 members (verification only: implemented as a port of WPF and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.ContentLocator` (class) - 0 members (verification only: `StartsWith` matches overlapping character ranges and locator groups merge as in WPF; tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)
- `System.Windows.Annotations.TextAnchor` (class) - 0 members (verification only: holds the text segments of an anchor and trims and merges them as in WPF; it and the internal `FixedTextAnchor` of fixed documents are served through the internal `IAnchorRange`; tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/annotations.md)

### System.Windows.Annotations.Storage
- `System.Windows.Annotations.Storage.XmlStreamStore` (class) - 0 members (verification only: a port of the store of WPF that keeps the loaded document, writes changed annotations back in place and answers locator queries with the XPath query of WPF, tested on Linux; not compared with stores written by WPF on Windows. See docs/annotations.md)

### System.Windows.Automation.Peers
Peers compared with the WPF 11.0.0 source (run on Linux only, see docs/automation-peers.md): ButtonBase, MenuItem, ProgressBar, ScrollViewer, Window, ComboBox, FrameworkElement, StatusBar, TextBlock, FlowDocumentPageViewer, Document, Slider and the DataGrid header and cell peers; selector peers raise the selection events. Open in code: the raisers that need MenuBase, Popup, TextBox and DataGrid control code (menu opened and closed, tool tip opened and closed, text box value and read-only changes, data grid cell value changes), live region and notification events, RangeBase and scroll property changes; window bounds are relative to the window, not to the screen.

- `System.Windows.Automation.Peers.DataGridAutomationPeer` (class) - 0 members (awaiting verification: the Scroll pattern comes from the scroll viewer of the grid template, `ItemsControlAutomationPeer` looks for that viewer between the items panel and the control as WPF does, and the peers of cells that column virtualization did not realize offer `VirtualizedItemPattern` (`Realize` scrolls the cell into view) and the row peer offers `ItemContainerPattern.FindItemByProperty`; code complete, run on Linux only; the peers are not compared on Windows or macOS. See [data grid](datagrid.md))
- `System.Windows.Automation.Peers.DocumentAutomationPeer` (class) - 0 members (awaiting verification: page geometry, text changed events and ActiveTextPositionChanged ranges are implemented, and the word unit of the text pattern uses `TextEditorWordBreaker` (the port of the WPF word breaker) for flow and fixed text; verified on Linux only. See docs/automation-text-pattern.md)
- `System.Windows.Automation.Peers.DocumentViewerAutomationPeer` (class) - 0 members (verification only: Scroll pattern through the scroll viewer of the template; not compared on Windows or macOS)
- `System.Windows.Automation.Peers.GroupItemAutomationPeer` (class) - 0 members (verification only: ExpandCollapse through the expander of the group template; not compared on Windows or macOS)
- `System.Windows.Automation.Peers.PasswordBoxAutomationPeer` (class) - 0 members (verification only: rectangles, RangeFromPoint, visible range of the mask and ScrollIntoView (a range that is in view is left alone, otherwise the mask scrolls to it independently of the caret until the caret or the password changes), and IValueProvider.Value returns an empty string as in WPF; not compared on Windows or macOS)

### System.Windows.Baml2006

### System.Windows.Controls
- `System.Windows.Controls.DataGrid` (class) - 0 members (awaiting verification: columns, rows, selection, editing, sorting, grouping, row details, `CanUserAddRows` with the new item row, column header drag reordering with the frozen column boundary, the row validation rules and the row validation error template work; the horizontal scroll model (shared offset of headers and cells, frozen columns that stay in place, star columns against the viewport, `HorizontalScrollBarVisibility`, `ScrollIntoView(item, column)` and keyboard navigation that reveal cells, right-to-left), column virtualization (`EnableColumnVirtualization`, `VirtualizationMode`, realized columns plus the frozen columns and the current cell), the row commit through the item binding group (`ItemBindingGroup` copied to every row with `SharesProposedValues` true, a cell commit that only validates, a row commit that writes every proposal, `IEditableObject` begin, cancel and end, Escape restoring every cell) and `NewItemMargin` for grouped grids are implemented; code complete, tests run on Linux only, not compared with WPF on Windows or macOS. A column move or hide keeps the realized cells and an edit in progress (DataGridColumnReorderTests.MovingAColumnKeepsTheRealizedCellsAndAnEditInProgress, HidingAColumnKeepsTheCellsOfTheOtherColumns), and `NewItemMargin` is compared with the pixel offset of the first row (DataGridScrollTests.NewItemMarginIsThePixelOffsetOfTheFirstRowInTheScrollViewer); these are verification only (Windows and macOS comparison). See [data grid](datagrid.md))
- `System.Windows.Controls.GridViewColumnHeader` (class) - 0 members (awaiting verification: gripper resizing with Escape to cancel, double click for automatic width, the automatic width states of WPF, dragging a header to reorder with the floating header and the indicator when `GridView.AllowsColumnReorder` is true, the precedence of the view and column header style, template, selector, string format, context menu and tooltip, the gripper cursors `split.cur` and `splitopen.cur` (embedded resources), the focus of the last acted on list box item after a header press, the mouse-outside check on click, the synchronised horizontal scrolling of header and rows (tested) and the automation peers follow WPF, verified on Linux; the floating header of a column reorder is an instance of the type of the dragged header (`Activator` while reflection discovery is on, with WPF's exception and message for a type without a parameterless constructor); with `RPF.ReflectionFallbackEnabled` false the header type is registered with the additive `RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(MyHeader))` and an unregistered type gets a plain `GridViewColumnHeader` with the default style key of the dragged header; there is no generator registration yet (see docs/gridview-headers.md); awaiting verification: Windows and macOS execution, no Native AOT application was run)
- `System.Windows.Controls.InkPresenter` (class) - 0 members (awaiting verification: ran on Linux only; the high contrast change notification from the Windows system palette was not run on Windows. `MeasureOverride`, `ArrangeOverride`, `GetLayoutClip`, `AttachVisuals` and `DetachVisuals` with their drawing attributes, highlighter layering, incremental stroke updates and high contrast follow WPF. See [ink and stylus](ink-and-stylus.md))
- `System.Windows.Controls.InkCanvas` (class) - 0 members (awaiting verification: the OnPropertyChanged override, the gesture flow of GestureOnly and InkAndGesture and the gesture recognizer are written for all three systems and have run on Linux only. The recognizer is the Tablet PC recognizer of Windows (mshwgst.dll, loaded from the registry path, called through function pointers, results read from the alternate list or the lattice) where the component is installed, and a managed template recognizer elsewhere (docs/ink-gestures.md). Not run: the Windows native path (compiled for Windows targets and covered on Linux only through a fake of the library interface), the managed recognizer against ink of people, and the semicircle and curlicue shapes, which were not compared with the Windows recognizer. OnPropertyChanged sees a change inside a transform that is not replaced and drops the kept pen cursor at once; synthetic pen tests on Windows and Linux confirm the next wet-ink segment and final stroke use the updated transform. Deviations that stay: the managed recognizer has no stroke timing and is not the Windows recognizer; the DynamicRenderer draws on the application thread; the pen and eraser cursors are 32 bit cursor files that only the Windows backend applies. The XAML copy saves a wrapper InkCanvas with XamlWriter.Save as WPF does (awaiting verification: Windows clipboard comparison))
- `System.Windows.Controls.PasswordBox` (class) - 0 members (verification only: select all, caret movement, selection building, delete and paste run through command bindings, copy and cut are disabled as in WPF, and a password is one word up to 64 characters as in WPF; tested on Linux, not compared with WPF on Windows or macOS)
- `System.Windows.Controls.PrintDialog` (class) - 0 members (awaiting verification: the default print queue and print ticket, the printable area, `PrintVisual` and `PrintDocument` work as in WPF against the print system. `ShowDialog` goes through a chain of backends: the `IPrintDialogService` a host installs in `PresentationRuntime.PrintDialogService` (macOS installs one that shows `NSPrintPanel` on an `NSPrintInfo` built from the queue and the ticket and maps printer, copies, collation, page range, selection, orientation and paper size back), then on Windows `PrintDlgExW` as upstream `Win32PrintDialog` does (page ranges, `MinPage`/`MaxPage`, `UserPageRangeEnabled`, `SelectedPagesEnabled`, `CurrentPageEnabled`; the queue and the ticket come from the returned DEVMODE through `PrintTicketConverter`), then the dialog RPF builds from its own controls. That dialog has a Properties page built from the print capabilities of the printer (paper size, orientation, two-sided printing, color, quality, pages per sheet). Limits: `NSPrintPanel` has no current-page option and keeps duplex, color and quality in private settings, so these stay as the ticket has them; the RPF dispatcher does not run while the macOS panel is open. The Windows and macOS code is compiled and tested through fakes on Linux, and has not run on Windows or macOS.)
- `System.Windows.Controls.RichTextBox` (class) - 0 members (partial: the movement, selection, deletion, undo, clipboard (copy and cut raise DataObject.SettingData and Copying, paste raises DataObject.Pasting and reads XAML package, XAML, RTF, HTML (an RPF addition) and text in that order, continuing with the next format when one cannot be read, and tolerates foreign HTML; the Windows and macOS clipboard backends carry file lists and images and are compiled and unit tested for their encoders but were not run there; OemText and Locale are left to the operating system, SetDataAsJson values stay in the process and the OLE data object of Windows is not used), bold, italic, underline, subscript, superscript, font size, alignment, list (bullets, numbering), indentation, line break, overtype (Insert) and page commands run through command bindings, and command sources enable and disable with the control; lists, indentation, Tab, Shift+Tab, Enter in a list item and in an empty list item, and Backspace at the start of a list item change the block tree in one undo unit as WPF does (RPF also merges a new list with a neighbour of the same marker style); font size steps change each run on its own; subscript and superscript set Typography.Variants, and the typography properties of a run (including the subs, sups and ordn variants) reach the shaper as OpenType features; text whose font substitutes script glyphs (the shaped width differs with the feature) keeps its size and is not lowered, and text whose font has none, or a measurer that is no ITextRunShaper, uses the RPF fallback of two thirds of the size with subscript lowered; SelectionTextBrush is applied once it is set (not with its default value); AutoWordSelection, IsInactiveSelectionHighlightEnabled, IsReadOnlyCaretVisible, SelectionBrush, SelectionOpacity and CaretBrush are read; table commands (InsertTable, InsertRows, InsertColumns, DeleteRows, DeleteColumns, MergeCells, SplitCell) are registered with the WPF gestures (Ctrl+Alt+Shift+T, R, C, D, M, S) and run as one undo unit each; CopyFormat and PasteFormat are registered and disabled as in WPF; a selection across cells selects whole cells (drawn as cell highlights; Delete clears them, typing replaces the first cell, Enter does nothing, Tab collapses) and copy writes the cells as a table in XAML and RTF (the HTML writer writes tables with rows, cells, colspan, rowspan, borders and padding in CSS order and lists as ul and ol, and the strict HTML reader reads them back; typing, paste, Delete, Backspace and Enter inside cells and list items edit in place and keep the table and the list; the caret rests at the end of a paragraph, at the end of a list item and cell, and in front of a line break, as a stop of its own next to the start of the next paragraph (the editor offsets always differed there, because the paragraph break takes two characters; `RichTextBox.CaretPosition`, the selection endpoints the editor creates and `GetPositionFromPoint` now resolve such an offset with `TextPointer.FromCaretOffset`, which keeps the offset instead of searching forward into the next paragraph), so Left, Right, Home, End, Up, Down, Shift+Right, Shift+Left, Enter, typing, Delete (joins the next paragraph) and Backspace (joins the previous one) work across the boundary of paragraphs, list items and cells (RichTextBoxParagraphBoundaryCaretTests, Linux only); Delete at the end of the last paragraph of a cell and Backspace at the start of the first one move the caret to the neighbouring cell instead of deleting, and drop an empty paragraph in front of or behind a table, as `TextEditorTyping.HandleDeleteWhenStructuralBoundaryIsCrossed` does; a flow direction change splits the lists it crosses, changing a touched top-level item with its sublists as a whole; Ctrl+Shift+R removes list markers; bullets, numbering and indentation work in cells, floaters and figures; the selected text brush applies inside a cell range; not implemented: vertical SplitCell (as in WPF); the drag of the border between two columns resizes them as `TextRangeEditTables.TableBorderHitTest`, `StartColumnResize` and `TableColumnResizeInfo` do (one pixel of sensitivity, `Cursors.SizeWE`, a drag line, limits by the widths of the two columns or the free width for the last column, every column becomes a fixed column, an undo and redo unit for the whole drag, right to left tables mirrored, the innermost table wins); RPF differences, recorded in docs/text-editing-commands.md: it works without `TextEditor.IsTableEditingEnabled` (false by default in WPF), only when enabled and not read-only, a click without a move changes nothing, and undo restores the widths from before the drag where the undo unit of WPF keeps the columns fixed (awaiting verification: only run on Linux); a copy of a partial range that starts or ends inside a table or list keeps the table, rows, cells, list and items that the range touches in HTML, RTF, XAML and the XAML package (TextRangeSerialization common ancestor rule), and pasting such a copy, or a block container, into the middle of a paragraph keeps the blocks between the two halves of the paragraph (a fragment with a whole floater or figure keeps it, as `FlowDocument.AddFragments` copies a block that lies wholly in the range as one element and the XAML reader and writer know `Floater`, and a line break element pastes as a line break (awaiting verification: only run on Linux; HTML reads a written floater back as a figure); the structural merge of a fragment into a paragraph (`FlowDocument.TryMergeFragment`) is also taken when the document holds floaters or figures (the segment scan keeps the text of an anchored block apart from the paragraph that holds it, so the host paragraph is split around the anchor, before or after it) and when both ends of the replaced range are inside the text of one floater or figure (the floater then holds the fragment's blocks) (awaiting verification: only run on Linux); a range with only one end inside a floater or figure is widened to the whole block first (`TextRangeBase.NormalizeAnchoredBlockBoundaries`), a range whose ends are in different parents (a list item and a paragraph, a cell and a paragraph, a section and a paragraph) is emptied as a deletion empties it and the fragment goes into the position that is left (`TextRangeSerialization.PasteXml`), and formatted content without lists or tables pasted into a document that has lists, tables or sections splits and joins only the paragraphs at the ends of the range, where it rebuilt the whole document as flat paragraphs before and lost those blocks (awaiting verification: only run on Linux); floaters in HTML and RTF are not read or written by WPF either and are no open item); a copy of a range with a `BlockUIContainer` does not fail in XAML, HTML or RTF, and the XAML package round trips a container with an image (awaiting verification: only run on Linux); open: the caret does not carry a `LogicalDirection` of its own (the pointers of `CaretPosition` have forward gravity; the editor offsets keep the two stops apart, but a boundary with equal offsets, such as the one behind a `BlockUIContainer`, still has one stop); Delete and Backspace across a `BlockUIContainer` boundary (`IsBlockUIContainerBoundaryCrossed`) are not special-cased; `TextRange.Text = ""` on a range that holds only a `LineBreak` does not remove the line break, so Delete in front of a line break leaves it (a TextRange replacement gap found here, not changed); the cost of one join is the existing edit path, about 5.6 ms at 100 paragraphs and about 30 to 34 ms at 400 (document clones for undo, snapshot and plain text rebuilds), not profiled; verified on Linux only; awaiting verification: Windows and macOS runs)
- `System.Windows.Controls.SpellCheck` (class) - 0 members (awaiting verification: the settings, the attached properties and the checking work; text controls check with the Windows spell checking service on Windows (ISpellCheckerFactory, ISpellChecker, IEnumSpellingError, ISpellingError and IUserDictionariesRegistrar called through COM function pointers; custom dictionaries registered as temporary UTF-16 .dic files and unregistered on removal), with NSSpellChecker on macOS (a spell document per control; custom dictionary words held in it with setIgnoredWords, not learnWord:), and with a managed Hunspell engine on Linux and for languages the platform speller cannot check, using dictionaries the platform provides on Linux (hunspell and myspell directories) and macOS (Spelling directories) or the application supplies through RPF.Text.SpellCheckDictionaries; Hunspell BREAK, COMPOUNDRULE (also with suffixes on its last part), PHONE and n-gram suggestions, the compound flags (COMPOUNDFLAG/BEGIN/MIDDLE/END, PERMIT/FORBID, ROOT, WORDMAX, FORCEUCASE), CHECKCOMPOUND*, two-level affixes, CIRCUMFIX, NEEDAFFIX and COMPLEXPREFIXES are implemented; the Windows and macOS spellers are built on Linux (the macOS sources compile-checked against the macOS reference assembly) and covered by tests against fake services on Linux only and have not run on Windows or macOS, so their runtime behaviour, the corrective-action mapping against the real service and the retry handling upstream puts around COM calls (not ported) are unverified; the PHONE table matcher is a port of the Aspell phonetic algorithm compared line by line with the phonet.cxx of Hunspell but not against Hunspell output, and the BREAK break-point limit, the compound, affix and n-gram rules (written from the hunspell(5) manual and its examples, with RPF's own n-gram scoring) were not compared with the Hunspell sources or output; COMPOUNDSYLLABLE (which counts the vowels of the written text), COMPOUNDMORESUFFIXES and FULLSTRIP are implemented, while SYLLABLENUM, MAXCPDSUGS and compound word suggestions are not (no Hunspell sources to port from); Hunspell ICONV and OCONV handle tested conversion rules, while encoding-dependent pattern ordering, malformed tables and broader dictionaries remain unverified; MAP has bounded related-character suggestion support, while complex tables and ranking remain unverified; TextBox squiggles on placed bidirectional and justified lines have focused Fedora geometry coverage, while Windows visual comparison and broader shaping remain unverified. The platform spellers are installed through the additive `PresentationRuntime.SpellCheckBackendFactory` (`ISpellCheckBackendFactory`); see [spell check](spell-check.md))
- `System.Windows.Controls.StickyNoteControl` (class) - 0 members (partial: works as the annotation component of text and ink sticky notes in flow document viewers and over the pages of fixed documents in a `DocumentViewer`: author, anchor with brackets, placement by the anchor point, dragging by the title thumb, resizing, iconify and expand, delete and ink commands, two way coupling of the ink editing mode and its menu, text and ink saved in the annotation and shown again, z-order levels and activation among notes, focus, bringing the note into view, and the refusal of an annotation that holds both ink and text data (`ArgumentException`); the paste restrictions of the text note (RTF converted to XAML, images refused) apply to drops and to a clipboard paste, which raises `DataObject.PastingEvent`; verified on Linux only)
- `System.Windows.Controls.TextBox` (class) - 0 members (verification only: the editing commands, overtype with the Insert key, page commands that scroll and the selection text brush on lines that mix text directions are implemented and tested on Linux, nothing is open in code; not compared with WPF on Windows or macOS. See docs/text-editing-commands.md)

### System.Windows.Controls.Primitives
- `System.Windows.Controls.Primitives.Popup` (class) - 0 members (partial: placement follows the ordered point-combination search of WPF for every `PlacementMode` (five interest points, scoring by visible area, nudge rules for opaque and transparent popups, `DropOpposite` inherited through parent popups, right-to-left mirroring, offsets counted twice for Custom as in WPF), and an open popup is placed again when its child grows; the platform supplies `SystemParameters.MenuDropAlignment`, the monitor and work area of the target (`IPopupWindowHost.TryGetMonitor`: Windows, macOS and Wayland code compiled, run only through a fake host on Linux), and the cursor size of Mouse placement; the size is restricted as `RestrictSize` does, the position is rounded to pixels, the child render transform, the root transform and `TreatMousePlacementAsBottom` are applied (see docs/popup-placement.md; awaiting verification: Windows and macOS execution of the monitor and cursor lookups; the Wayland lookup is not reached because Wayland places in the owner's client space); `PopupAnimation` Fade, Slide and Scroll animate the opening of a transparent popup; it is coerced to None while `AllowsTransparency` is false, and again when that changes; closing a transparent Fade popup fades the surface from 1 to 0 over 150 ms and hides it when the fade ends, Slide and Scroll close at once as in WPF; deviation: `Closed` is raised when the popup closes, at the start of the fade, and not after it, because MenuItem, ContextMenu, ComboBox, DatePicker and ToolTip of RPF take their state from it; a popup with `StaysOpen` false takes sub tree mouse capture on its surface, closes on a press or release of the left or right button outside it and when the capture moves out of it, and nested popups hand the capture back, as in WPF (see docs/mouse-capture.md); a popup with `StaysOpen` false stays open while a drag and drop is in progress and takes its capture again when it ends, `ComboBox` takes the sub tree capture itself before it opens its drop-down and closes on a press on itself or when the capture moves outside it, and a press in another window dismisses a popup through the capture path only on the Windows host, which is the only one with native mouse capture (Linux and macOS report no capture loss, so the press based dismissal stays there; `NotifyWindowDeactivated` stays as the counterpart of `HandleDeactivateApp`); the Windows capture path compiles but has not run (awaiting verification: Windows and macOS execution); verified on Linux only)

### System.Windows.Data

- `System.Windows.Data.BindingOperations` (class) - 0 members (partial: on a target that is not a `FrameworkElement` a `Binding` (`DataContext`, `ElementName`, `RelativeSource` Self, TemplatedParent, PreviousData and FindAncestor), a `MultiBinding` and a `PriorityBinding` resolve through the mentor of the inheritance context and follow its changes; `TwoWay` and `OneWayToSource` are accepted on a plain `DependencyObject`; a `Visual3D` takes its inheritance context from its parent, so its bindings and those of its `Model3D`, `Material` and `Transform3D` sub-objects resolve; `FindAncestor` from a non-element target starts at its inheritance context as WPF does; a data grid column has no inheritance context, as in WPF (`DataGridColumn` is a plain `DependencyObject`), so a binding on it that needs the data context stays inactive and one with a `Source` works; a `FindAncestor` search that starts at an element continues through the inheritance context after the last parent, so an element in the content of a `VisualBrush` finds the ancestors of the brush owner, and the binding re-resolves when the inheritance context changes; awaiting verification: Windows and macOS have not run these tests. See docs/binding-inspection.md)
- `System.Windows.Data.MultiBinding` (class) - 0 members (awaiting verification: a multi-binding takes part in binding groups: its children answer `BindingGroup.GetValue` and `TryGetValue`, `SharesProposedValues` keeps their proposals, an unnamed multi-binding joins the implicit group of its data context, decided per child in order with the direction of each child, its validation rules run at the raw, converted, updated and committed steps, and `BindingGroup.BindingExpressions` lists it; `ValidatesOnExceptions` (and an `ExceptionValidationRule`), `NotifyOnValidationError`, `NotifyOnTargetUpdated`, `NotifyOnSourceUpdated` and `UpdateSourceExceptionFilter` are read as in WPF, the children are validated at each step, and `ValidationError` and `HasValidationError` include the children; the children observe `INotifyDataErrorInfo` (`ValidatesOnNotifyDataErrors`), an explicit `DataErrorValidationRule` or `NotifyDataErrorValidationRule` on the multi-binding behaves as in WPF, and child and converter failures are traced with the WPF codes; the multi-binding and its children report `Status` (`Active` once attached, a sticky `UpdateTargetError` when no `FallbackValue` exists, `UpdateSourceError` after a failed reverse conversion or child setter, reset at the next update, `PathError` on a child), a child converter that returns `DoNothing` keeps the previous child value, and without a converter the `StringFormat` applies to a string target only while any other target transfers nothing and traces code 28; the implicit group decision considers a `PreviousData` child (the context element is the previous sibling; the child stays ungrouped while the sibling is unknown and is decided again when the child reports), `RuleInError` of a child `DataErrorValidationRule` answers the explicit instance, the trace text carries the WPF suffix (BindingExpression:Path=...; DataItem=...; target element is ...; target property is ...), and a child keeps its converted value, its converter running on its own source change or refresh (awaiting verification: Windows and macOS); the children are `BindingExpression` instances (a child mode of `BindingExpression` hands the transfer, update, validation and disposal to the internal `MultiBindingExpression.MultiBindingChild` role); `BindingExpressionBase.RootBindingExpression` of a child is the multi-binding (awaiting verification: Windows and macOS); a child costs about 460 B and attaching 8 or 32 children is 8 to 10 percent slower than with the former child type (net10.0 and net11.0, Linux; since the perf3 change the children of a `BindingValueObserver` hold one slot array for their path segments, which allocates 12 to 14 percent less). See docs/binding-inspection.md and docs/binding-validation.md)

### System.Windows.Documents
- `System.Windows.Documents.Block` (class) - 0 members (verification only: margin, padding, border, line height, line stacking, alignment, flow direction, page and column breaks, `ClearFloaters` and `IsHyphenationEnabled` are laid out in `RichTextBox` and in pages and tested on Linux; not compared with WPF on Windows or macOS. See docs/flow-document-layout.md)
- `System.Windows.Documents.BlockUIContainer` (class) - 0 members (partial: the element holds its child; in `RichTextBox` and the viewers that use it the child is measured at the width of the block, placed at its desired size and drawn with the block box model; a block container is one embedded object position (U+FFFC) in the text of the document: in the segments and text offsets, in the symbol snapshot, in layout (a glyph with the area of the element, so GetCharacterRect gives the element area), in range copies and in deleting and typing around it (deleting the range removes the container; text typed in front of it or after a trailing container goes into a new paragraph), and the page that is built last holds the element, as UIElementParaClient.ValidateVisual removes the element island from its old parent in WPF too (awaiting verification: only run on Linux); the text of a range (`TextRange.Text`) holds a space for the object and a paragraph break after it, and none for a container without an element, as `TextRangeBase.GetTextInternal` writes it (FlowBlockContainerPlainTextTests; run on Linux only; the editor text offsets and `GetCharacterRect` count one position for the object, so the length of `TextRange.Text` is no longer the editor offset after a container). The positions of `TextPointer` count three symbols for a container, start, object and end (`GetOffsetToPosition`, `GetPositionAtOffset`, `GetPointerContext`: FlowBlockContainerTextTests.AContainerCountsThreeSymbolsInTextPointerOffsets), and the position in front of the object and the one behind it are insertion positions, as `TextPointerBase.IsAtSpecialCaretStop` makes them in WPF (`IsAtInsertionPosition`, `GetInsertionPosition` from the outer edges moves into the container in the direction of the container, `GetNextInsertionPosition` stops in front of and behind the object; a container without an element has the one position between its start and end). In `RichTextBox` the right and left arrows move the caret onto the container (in front of its object), and Shift+Right or Shift+Left over the object selects exactly the object (`Selection.Start` and `Selection.End` are the two insertion positions inside the container; `TextRange.Text` is a space) and Delete then removes the container; text appended to a document that ends with a container goes into a new paragraph after it (FlowBlockContainerTextTests; Linux only). Open (a decision): the editor text offsets (UTF-16, the projection of `RichTextBox`) keep one position for the object and none for the start and end symbols, as for the symbols of a table or a list; changing the text of the editor to the object and a paragraph break (three positions, as `TextRange.Text` has) would change `FlowDocument.GetSegments`, the glyph and layout mapping of `RichTextBox`, the edit code around containers (`TextRangeEditParagraphs`, `TextEditorLists`, `TextEditorTables`, fragments and anchored blocks), the symbol snapshot projection and every offset stored in tests, and was not done; the caret behind the object and the caret at the start of the next block therefore share one editor offset, so the arrow keys have one stop there where WPF has two. A BlockUIContainer inside a floater or figure shows its real element in RichTextBox and on the pages of the paginator, also for documents with inline UI containers, which keep one editor per column (awaiting verification: only run on Linux))
- `System.Windows.Documents.DocumentReference` (class) - 0 members (partial: inline attachment, registered package-backed FixedDocument parts, filesystem XAML and BAML files, HTTP(S) XAML and BAML sources and application-resource sources (pack://application:,,,/Assembly;component/Path, compiled BAML first and loose XAML second, through the RPF.Presentation.ICompiledRootLoader that RPF.Baml.BamlComponentLoader implements) load through the restrictive XAML reader or the BAML reader with WPF's content type selection and exception types; unsupported loose-stream diagnostics, URI context, logical ownership and the application inheritance boundary are implemented; restrictive parsing blocks MediaElement and WebBrowser by default with the WPF navigation-type switch allowing opt-out (WPF 11.0.0 sources have neither the block nor the null return of the 10.0.13 page loader: compare on Windows); HTTP requests carry the default user agent, the cookies and the default credentials as WPF's WpfWebRequestHelper does: on Windows the urlmon user agent, the WinINet cookie store (InternetGetCookieEx and InternetSetCookieEx with P3P evaluation) and the default credentials for hosts of the local machine, intranet and trusted zones (IInternetSecurityManager.MapUrlToZone, after the literal and resolved private address checks); on Linux and macOS a managed user agent, a managed cookie container and no default credentials (awaiting verification: the Windows calls compile but were not run); WPF 11.0.0 has no filesystem link cycle detection, so none is needed; HTML/XBAP conversion, Windows runtime and HTTPS runtime remain unverified)
- `System.Windows.Documents.Figure` (class) - 0 members (partial: figures are anchored in their paragraph, laid out with their blocks, margin, border and padding, and text flows around them; `Width` and `Height` as pixels, auto and shares of the content, column or page, `HorizontalAnchor` (page, content and column, left, center and right), `HorizontalOffset`, `VerticalOffset` and `WrapDirection` work, and the content is part of the text of the document; `CanDelayPlacement` moves a figure that does not fit its column to the top of the next column or page while the text goes on, and a figure that cannot be delayed stays with its anchor. The vertical anchors `PageTop`, `PageCenter`, `PageBottom`, `ContentTop`, `ContentCenter` and `ContentBottom` place the figure at the maximum of the top of its anchor line and its aligned position in the page or content area of the band that holds the anchor, and a figure that does not fit moves to the next band when it can be delayed (awaiting verification: only run on Linux; the top margin of the page is not drawn above a page anchored figure, so the aligned top is never above the band). A figure on a page with several columns is a page level obstacle (awaiting verification: only run on Linux): the paginator records the column of every figure (`FlowFigureHints`), page and content anchors refer to the whole page and content area (shifted by the columns before the figure's column), the column views of such a document are clipped to the page and not to their column so a figure wider than its column is drawn in full, and the text of the columns the figure reaches into flows around it at the same height (`WrapDirection` Left, Right and Both) through exclusions seeded into the single column layout (`FlowExclusion.IsGhost`); a figure that reaches back into an earlier column is placed below the text that column holds. Open: `WrapDirection` None (or a part with less than 20 pixels of room beside it) for the part of a figure in a later column (such text starts at the top of the column and the figure overlaps it, because the planner starts a column at its first line and so skips the blank area that the figure leaves); a figure whose own width leaves no room beside it pushes its anchor line to the next column and is then placed as before (its column is not reached back into: the layout alternates between two sets of hints and settles on the one without moves); hit testing and selection on the part of a figure over a neighbouring column; a figure is not split across pages (PTS clips it too); re-paginating after an edit is about 2.4 to 2.6 times slower than before the figure columns (the up to three figure passes share one clone of the document since the perf3 change, which made it 34 to 45 percent faster, but each pass still lays out the whole document; Linux, net10.0 and net11.0). See docs/flow-document-layout.md)
- `System.Windows.Documents.FixedDocument` (class) - 0 members (partial: inline page ownership, synchronous and asynchronous pagination, opaque page-boundary positions, navigation to a numbered page or a named element including fragment navigation of a hosting navigator, and the WPF child and text messages are implemented; the pages expose the text of their Glyphs elements and images in the reading order that FixedSOMPageConstructor infers (runs, blocks, tables and groups; ruling lines from Path elements separate blocks and form tables whose cells are read cell by cell and row by row, nested tables included; an Image or a Path with an ImageBrush is a block of its own and one embedded object, a space, in the text; a Glyphs element is split at a wide space that a vertical ruling line crosses; left to right in markup order and right to left from the right; the flow text gives a run its trailing space as FixedTextBuilder.IsNonContiguous decides), and DocumentViewer selects it with the mouse (capture, double click for a word, triple click for a paragraph, Shift+click) and with the keyboard (the EditingCommands Select* commands by character, word, line, paragraph and document), copies it, selects all and finds it with the find tool bar, drawing the selection with a highlight adorner; the RubberbandSelector service (Alt+click mode, rectangle, text and image copy) is implemented, and the document peer of DocumentViewer exposes the UI Automation text pattern with ranges (units Character, Format, Word, Line, Paragraph, Page and Document, move, compare, find, select, text attributes (culture, font name, size, weight, italic, foreground colour, flow direction and the flow element defaults) with FindAttribute, one bounding rectangle for each line cut to the visible part of the pages, range from point, visible ranges) and has no children as in WPF; the DocumentStructure part of a package is validated when the document is initialized and the StoryFragments part of each page orders and divides the page text as FixedDSBuilder does; the text of a page has a flow view of Paragraph, List, ListItem, Table, TableRowGroup, TableRow, TableCell, Section and InlineUIContainer with Image elements; Copy writes text, XAML package, XAML, RTF and HTML with tables and images; a FigureStructure is a Figure, an image that is not a bitmap is copied as an empty inline container as in WPF, text runs and images inside a path with NavigateUri (and leftover paths) become hyperlinks of the copy, and pages that are not in a package have no structure part as in WPF; every page has a text view (position from point, rectangle from position, line range, Contains, IsValid, Validate, caret unit boundaries and next caret unit, tight bounding geometry; ITextView.Updated is never raised by WPF text views and is not provided) that the viewer and the text pattern use, and selecting by character moves by caret units (awaiting verification: managed code run on Linux only); the page text is in the WPF flow order (`FixedFlowMap`, `FlowNode`, `FixedPageStructure`, `FixedLineResult`, `FixedTextBuilder` and `FixedSomElement` are ported; flow nodes are Start, Run, Object and End per flow element and text run, virtual until a page is read; awaiting verification: Linux only); the text object model is ported on the internal `ITextContainer`, `ITextPointer` and `ITextView` interfaces: `FixedTextContainer` implements `ITextContainer`, the `FixedElement` tree has the Section, Paragraph, Run, Hyperlink, Table, List, Figure and InlineUIContainer element types, `FlowPosition` and `FixedTextPointer` walk it (GetPointerContext, GetElementType, GetAdjacentElement, MoveToNextContextPosition, MoveToElementEdge, GetTextInRun, offsets, frozen and mutable positions, gravity), `FixedTextView` and `FixedTextContainerView` implement `ITextView`, the fixed to flow mapping (`FixedPosition`, `FlowPosition`, `MappingGetFixedSomElement`) and `FixedPageStructure.FindSnapToLine` with line layout boxes exist, the inline Run, Hyperlink and InlineUIContainer scopes are modelled, runs of equal rich properties are one Run node with a place for each text run, `StaticTextPointer` and the static members exist, and the picture of an image has the size of its `FixedSomImage` rectangle (awaiting verification: managed code run on Linux only; `FixedTextOmTests`); open in code: `FixedSOMPageConstructor` and `FixedDSBuilder` do not drive a `FlowModelBuilder` (RPF builds the same structure through `FixedTextFlow`), the insertion positions of the text schema are ported (`TextSchema`, `TextPointerBase`; `ITextPointer.IsAtInsertionPosition`, `MoveToInsertionPosition`, `GetInsertionPosition`, `GetFormatNormalizedPosition`, `MoveToNextInsertionPosition`, `GetNextInsertionPosition`), `FixedTextRange` is two frozen `ITextPointer` positions of the container and the selection, find, annotations, rich copy, text pattern and viewer hold them (the places `FixedTextPosition` and `FixedTextSpan` remain an internal layer for measuring and geometry), the viewer and automation of a sequence still use the single `FixedTextContainer`, and `GetBackspaceCaretUnitPosition` throws `NotSupportedException` (WPF throws `NotImplementedException`, which the analyzers forbid); `FixedTextContainer` page count and page lookup allocate nothing per query, while each `Glyphs` element of a page read copies its full font file, which dominates the allocation of reading a page (measured, not changed); a leftover hyperlink (a path with NavigateUri that no run or image matched) is copied when the range passes the end of the text of its page or reaches the end of the flow (Select All and a selection to the end of the document, FixedTextRange.IncludesFlowEnd), not when the selection ends at the last character, as in WPF, and a destination of any scheme (ftp, pack, file, ...) is written to the XAML, RTF and HTML of a copy as WPF writes it, while the readers of those formats still accept only relative, http, https and mailto destinations (awaiting verification: managed code run on Linux only). See docs/fixed-document-text.md)
- `System.Windows.Documents.FixedDocumentSequence` (class) - 0 members (partial: inline document ownership, pagination, opaque object and page-boundary positions, notifications, cancellation, navigation to a numbered page or a named element, References change handling (the global page range of an appended reference, ApplicationException for a reference without a document), the PrintTicket attached property and public package opening (XpsDocument.GetFixedDocumentSequence with documents and pages loading through the validating loader) are implemented; its text is served to DocumentViewer by the same reading-order model as FixedDocument, selection, find, rubber band selector and UI Automation text pattern with text attributes, with the same structure parts, flow view, rich copy and page text views and the same open items as FixedDocument; `DocumentSequenceTextContainer`, `DocumentSequenceTextPointer`, `DocumentSequenceTextView`, `ChildDocumentBlock` and `NullTextContainer` are ported as internal types (the pages of the paginator answer a `DocumentSequenceTextView`, the sequence answers its container); the viewer, the selection, find and automation still use one `FixedTextContainer` and one `FixedFlowMap` for a sequence, with pages numbered across its documents; the pointers of the sequence container have the text-schema insertion positions (`DocumentSequenceTextPointer.MoveToNextInsertionPosition` crosses from one document into the next) (awaiting verification: run on Linux only))
- `System.Windows.Documents.FixedPage` (class) - 0 members (partial: child ownership, layout, page properties and attached property attributes, URI context, NavigateUri navigation through the pseudo-hyperlink handlers of Path, Canvas, Glyphs and FixedPage, GetLinkUri with start-part resolution, the element lookup of IFixedNavigate, the WPF child and text messages, FixedNode paths with CreateFixedNode, GetElement and GetGlyphsElement, the highlight adorner that OnVisualParentChanged adds and its rubber band rectangle, and the XPS document mode (XpsValidatingLoader.DocumentMode and the SkipAllNext inheritance behavior of pages created in that mode, which nothing asserts, as in WPF 11.0.0) are implemented and tested; the page structure of FixedSOMPageConstructor (text blocks, groups, ruling lines, tables, images and the splitting of Glyphs) is implemented as an RPF model; the page structure also comes from its StoryFragments part (FigureStructure gives a Figure; a page that is not in a package has none) and the flow elements of tables, images and hyperlinks are produced from it or from the detected tables, images and paths with NavigateUri (awaiting verification: run on Linux only); `FixedPageStructure`, `FixedFlowMap`, `FlowNode` and `FixedLineResult` are ported for the flow order (see FixedDocument); `FixedPageStructure.FindSnapToLine`, the fixed to flow mapping, the `FixedElement` tree and `FixedTextPointer` over an internal `ITextContainer` are ported (awaiting verification: managed code run on Linux only); open in code: the PTS-based `FixedSOMPageConstructor` and the `FixedDocument` open items)
- `System.Windows.Documents.Floater` (class) - 0 members (partial: floaters are anchored in their paragraph, laid out with their blocks, margin, border and padding, `Width` (an automatic width shrinks to the content) and `HorizontalAlignment` (left, right, center and stretch) work, text of the following lines and paragraphs flows beside them and `Block.ClearFloaters` clears them; the content is part of the text of the document. (awaiting verification: a floater that does not fit what is left of a page continues on the next page; the break falls at a line boundary of its content and the rest of its lines are shown by the next band, and `GetPageNumber` follows the text of the floater; only run on Linux). (awaiting verification: a floater that does not fit what is left of a column continues in the next column as a piece of its own. The planner cuts it at the last line boundary that leaves the bottom edge of the piece (margin, border, padding) in the column and records the cut (`FlowFloaterBreak`, counted from the start of the content of the floater, so it survives edits before it); the next layout makes one box for each piece (`FlowBlockBox`, `IsContinuation`) with its own width (the widest line of the piece for an automatic width, the width of the floater otherwise), its own edges, its own place (right aligned pieces are flush right, the first piece stays at its anchor line, the others start at the top of their column) and its own area that text flows around; the planner measures the pieces of a floater as one floater, so cuts settle in at most three repeated layouts that start at the first block holding a floater with other cuts, and a pagination that starts from the cuts of an earlier one gives the pages of a full pagination (`FlowFloaterPieceTests`, `FlowIncrementalPaginationTests`: 16 of 16, `FlowSplitTests`, `FlowFloaterTests`; Linux only). Known differences from `FloaterParagraph.FormatFloaterContentFinite`: the width of an automatic width piece is the extent of its glyphs (the right padding and border of a paragraph inside the floater do not count); `ClearFloaters` clears below the last piece; a floater whose first line does not fit what is left of its column makes the column taller instead of moving to the next column as a whole; floaters with tables, block containers, figures or other floaters inside, and every floater of a document with inline user interface elements, are laid out in one piece as before, and when the cuts do not settle in three repeats the floaters are laid out in one piece. Not compared with WPF output on Windows or macOS.) Open: text flows on the wider side of a centered floater (a decision, the native engine is not in the sources). See docs/flow-document-layout.md and docs/performance-measurements.md (floater2)
- `System.Windows.Documents.FlowDocument` (class) - 0 members (partial: content, text properties, lists, tables, floaters and figures, copies and pagination into pages work; the paginator honours `PageWidth`, `PageHeight`, the minimum and maximum page sizes, `PagePadding` (automatic sides are one line), `ColumnWidth`, `ColumnGap`, `IsColumnWidthFlexible`, `ColumnRuleWidth` and `ColumnRuleBrush`, with columns filled one after the other; `IsHyphenationEnabled`, `IsOptimalParagraphEnabled` (pattern hyphenation with patterns the application registers in `RPF.Text.HyphenationPatterns`, total-fit paragraphs) and `Language` apply in `RichTextBox` and in pages; `FlowDocumentPageViewer` and the page modes of `FlowDocumentReader` give the paginator their size divided by the zoom, page again in the background when the size, the zoom or the document changes, and keep the content that was on the page visible; `FlowDocumentScrollViewer` uses `PagePadding` and the page width, not the column properties, as WPF does. `TextOptions.TextFormattingMode`, the `NumberSubstitution` properties and `Language` set on `FlowDocumentScrollViewer`, `FlowDocumentPageViewer` or `FlowDocumentReader` reach the text of the document and of its pages, and a change repaginates (the paginator copies the values the document inherits from its viewer onto its layout copy and compares them in its page key). `RichTextBox` sets the `PagePadding` of its document to five pixels left and right (awaiting verification: only run on Linux; the layout of `RichTextBox` does not use it). The first page of a view is requested with `GetPageAsync` while a dispatcher frame runs (`DocumentPageView.UseAsynchronousGetPage`, DocumentPageViewFirstPageTests), and the columns of all pages show one shared layout of the document (one layout per pagination), but a document with inline UI containers keeps one editor per column. `ComputePageCountAsync` and `GetPageAsync` lay the document out in slices of 20 ms at background priority, and the slices stop between the children of sections, lists and list items (a stack of frames replaces the recursion; FlowPaginationSliceTests.ASectionIsLaidOutInSlices and AListIsLaidOutInSlices) (awaiting verification: only run on Linux). Incremental repagination (awaiting verification: only run on Linux): after an edit the paginator compares the new copy of the document with the copy of the last pagination block by block (`FlowCloneMatcher`), continues the layout builder from the checkpoint before the first changed top level block (the blocks, glyphs and chunks before it are copied with the elements of the new copy) and resumes the cut into columns from the first column whose decision read a unit of the changed blocks (`FlowPaginationPlanner.Trace`); `FlowDocumentPaginator.FirstChangedPage` is the first page that was cut again, and the pages are the same as those of a full pagination (`FlowIncrementalPaginationTests` compares both after random edits of random documents, in one and two columns). Open: the longest stall of a slice is not bounded (a single paragraph or table, creating the layout copy and the final cut into columns run in one piece); incremental repagination falls back to a full pagination for documents with figures, `BlockUIContainer` or `InlineUIContainer`, with a page context with hints, and after a change of page size, columns, padding, measurer or scale; the pagination model (units, obstacles) is rebuilt for the whole layout, O(glyphs), though nothing is laid out; an edit inside one very large top level block lays out the whole block again; `PagesChanged` still reports every page as changed; comparison with WPF on Windows and macOS. See docs/flow-document-layout.md and docs/performance-pass-3.md)
- `System.Windows.Documents.FrameworkRichTextComposition` (class) - 0 members (awaiting verification: position accessors preserve identity for matching public text pointers; RichTextBox shows the composition, raises the composition events in WPF order with the composition and result ranges, treats a composition as one undo unit and draws the clause lines of the WPF composition adorner; the Wayland zwp_text_input_v3, Windows IMM32, Windows Text Services Framework text store (off by default, switch RPF.Platform.UseTextServicesFramework, with the display attributes of the clauses) and macOS NSTextInputClient backends feed it; the Windows code is compiled on Linux and tested against fakes, the macOS code that reads the input source back is not compiled here (no macOS workload), and neither was run against a real input method or text service; open: composition text takes the formatting of typed text, X11 input methods, the TSF colours and the dash and squiggle line styles, a keyboard or menu entry for TSF reconversion, and the TSF configuration function of text services that are not IME layouts; see [input method composition](ime-composition.md))
- `System.Windows.Documents.FrameworkTextComposition` (class) - 0 members (awaiting verification: cached offsets, position transitions, completion requests and offset ranges are implemented, TextBox and RichTextBox show the composition and draw the clause lines of the WPF composition adorner from the Wayland zwp_text_input_v3, Windows IMM32, the off-by-default Windows Text Services Framework text store and macOS NSTextInputClient backends, and dead keys and the Alt-numpad entry go through TextCompositionManager; the Windows backends are compiled on Linux and tested against fakes, the macOS read-back is not compiled here (no macOS workload), nothing was run against a real input method or text service, and the Alt-numpad entry and WM_DEADCHAR were never run on Windows; open: X11 input methods, the TSF colours and the dash and squiggle line styles, and a keyboard or menu entry for TSF reconversion; see [input method composition](ime-composition.md))
- `System.Windows.Documents.List` (class) - 0 members (partial: list item paragraphs, including nested lists, participate in document text and layout; editor snapshots clone lists and their explicit marker and item properties. Marker property validation and layout metadata follow the WPF source, as documented in [verification](../validation/COHORTS.md); list items share Block layout property identities, documented in [list item verification](../validation/COHORTS.md). Explicit horizontal box insets and vertical border and padding apply to nonempty list content, as described in [inset verification](../validation/COHORTS.md). The flow layout (docs/flow-document-layout.md) lays lists out as boxes: margin, border and padding of the list and its items, numbered, lettered and roman markers and symbol markers (drawn as shapes) for every `TextMarkerStyle` from `StartIndex` with `MarkerOffset`, nesting and right-to-left lists, and the automatic padding of a list with markers (whole lines from the widest marker; a list without markers gets the same automatic indent, as in WPF). Markers are not text, so they cannot be selected or hit tested. List editing follows TextEditorLists and TextRangeEditLists of WPF 11.0.0 (`TextEditorLists`, `TextRangeEditLists.MergeParagraphs`): ToggleBullets and ToggleNumbering wrap paragraphs in list items with the flow direction of the first paragraph, change only the marker style of a list they meet and merge no neighbour lists; clones of a list or an item made by Enter, indentation and outdentation copy every local value, as TextRangeEdit.InsertElementClone does; a selection is within one list as IsRangeWithinSingleList decides; the item of a paragraph is its direct parent (TextPointerBase.GetListItem); an item whose paragraph holds only empty inlines counts as empty for Enter and Backspace; Delete and Backspace across the end of a list, across nested lists and across items join the paragraphs as MergeParagraphs does (an empty second paragraph goes away, an empty first paragraph goes away and the second keeps its formatting, the rest of the item of the second paragraph joins the item before it, lists that then touch merge with the flow direction of the first, the sublist of the first item is hoisted); a deletion across paragraphs of a document of plain paragraphs uses the same merge; a flow direction applied to a range takes nested lists at the ends of the range out of their nesting and splits the lists around it (SplitListsForFlowDirectionChange), mirrors the left and right margin of the blocks that change unless all four margins are automatic, and treats a list in the range as a whole; a pasted fragment merges with the lists it touches (MergeListsAroundNormalizedPosition); the marker of an item hangs from the left edge of the border box of the item, or from its right edge in a right to left list, whatever the padding of the item and the text indent of its paragraph (ListParaClient). Tests: RichTextBoxListEditingParityTests, RichTextBoxListCommandTests, RichTextBoxListStructureTests, FlowListLayoutTests, RichTextBoxFragmentMergeTests (managed code run on Linux only; awaiting verification: Windows and macOS runs, no comparison with the output of WPF). Open: the marker is not aligned on the baseline of the first text line (it is top aligned with the line), the width of a symbol marker is half the font size instead of the width of the Wingdings glyph (both need native font metrics from the text engine), a BlockUIContainer as first block of an item has no WPF indentation or marker line, and empty list items and lists have no insertion positions of their own in the offset based editor (WPF has potential paragraph positions). List items are paginated with their text (FlowSplitTests.ListItemsArePaginatedWithTheirText; awaiting verification: only run on Linux). Items without blocks and lists without items take no room and draw no marker, an item without blocks keeps its number (FlowListEmptyBoxTests), the marker text of the items on a second page carries the numbers of the list (FlowListEmptyBoxTests.PagesDrawTheMarkersOfTheirItems), and the XAML, XAML package and HTML formats keep items with several blocks, empty items, marker style, start index, and the margin and padding of the list and of its items (RichListFormatRoundTripTests); all awaiting verification: only run on Linux)
- `System.Windows.Documents.ListItem` (class) - 0 members (partial: shares the Block layout property identities; margin, padding, border, alignment, flow direction and nested blocks are laid out; see List; the editing rules of the item (Enter, Backspace, Tab, Shift+Tab, Delete across items, ListItem cloning with all local values) are listed under List)
- `System.Windows.Documents.PageContent` (class) - 0 members (partial: the same sources as DocumentReference load; inline page hosting, weak-cache invalidation, logical ownership, dispatcher-based requests, GetPageRootAsync/GetPageRootAsyncCancel/GetPageRootCompleted ordering and arguments, HTTP async cache, reload, cancellation and error behavior are implemented and tested; the WPF 10.0.13 PageContent loader returns null for an outer NullReferenceException by default with opt-out through Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock, which the WPF 11.0.0 sources do not have: compare on Windows; stream disposal errors propagate; bounded ICC RGB matrix/TRC colors use a managed approximation off Windows; Windows runtime and HTTPS runtime remain unverified. The web settings are those of DocumentReference (awaiting verification: Windows WinINet, urlmon and zone calls compiled, not run))
- `System.Windows.Documents.Paragraph` (class) - 0 members (verification only: inline content, line layout, `TextIndent`, the box model with margin collapsing, `KeepTogether`, `KeepWithNext`, `MinWidowLines` and `MinOrphanLines` in the paginator, and hyphenation and optimal paragraphs in the editor and in pages are implemented and tested on Linux; not compared with WPF on Windows or macOS. See docs/flow-document-layout.md)
- `System.Windows.Documents.Table` (class) - 0 members (partial: the element tree, columns, row groups, rows and cells are kept and serialized; in `RichTextBox` and the viewers that use it the table is laid out with the autofit column algorithm of WPF (pixel, automatic and star columns), `CellSpacing`, `ColumnSpan`, `RowSpan`, cell padding and borders, backgrounds of table, column, row group, row and cell in WPF's painting order, margin collapsing with the neighbouring blocks and right-to-left tables, and the text of the cells is part of the document text; without a width limit a table is laid out in the page width of the document or in 500 pixels, as `FlowDocumentFormatter` does; the paginator keeps a row on one page and cuts a row that is taller than a page at a line boundary of its cells; Tab and Shift+Tab move the selection between cells in an editable `RichTextBox`, and up and down move between the lines of cells by geometry. A text range whose ends are in different cells of one table is now a table cell range found as WPF's `TextRangeEditTables.BuildTableRange` does (TextRangeCellRangeParityTests, TableCellRangeTests): the rectangle between the outermost crossed cells widened by `ColumnSpan` and `RowSpan`, with the cells that start in a row of the rectangle and lie inside its columns, one text segment per row, `Start` and `End` at the edges of the first and last segment, and `Text`, `GetPropertyValue`, `ApplyPropertyValue`, `Contains`, `Save` of text, `Load` and the `Text` setter acting on the cells; `Text` separates the cells of a row with a tab (WPF `GetTextInternal`), a cell column that does not fit before a column kept by a row span moves behind it in layout and in the cell grid (WPF RowSpanVector), and Tab selects the cell content without the cell range. Editor text offsets of the document are unchanged. The cell grid is kept per table until the document, the rows or cells of a table or a cell span changes (creating a range over a 50x20 table with spans: 88 µs against 19 µs before; 1.7 ms against 0.9 ms right after a span change; formatting the range 0.55 times the earlier flat range), see benchmarks/RPF.TextLayout.Benchmarks/README.md. Open: the cross-table expansion of `BuildTableRange` (a range that starts or ends outside a table is not snapped to row boundaries), the anchor direction of a `TextSelection` in an editor (it keeps its own offsets as `Start` and `End` and derives the anchor from the editor caret), no comparison with output of real WPF; awaiting verification: only run on Linux. Rows inserted after the last row of a spanning cell now grow that cell as WPF does (RichTextBoxTableSpanTests); the text of the cells of a row that the page break cuts is now numbered by the page that draws each line, so `GetPageNumber` follows the lines and not the end of the row (FlowTableCutRowTests); these two awaiting verification: only run on Linux. See docs/flow-document-layout.md)
- `System.Windows.Documents.TableCell` (class) - 0 members (partial: border, padding, `ColumnSpan`, `RowSpan`, background and nested blocks are laid out and drawn; Tab and Shift+Tab reach the cell in an editable `RichTextBox`; `TextAlignment` and `FlowDirection` of a cell reach its paragraphs through the layout, not through property inheritance. See docs/flow-document-layout.md)

  The Operations Dashboard report window loads a read-only nested list example and can save and reload it. Full-document XAML and XAML package transfers and rich clipboard representations preserve nested list items, list padding, marker settings and list-item text alignment, including inherited versus explicitly set paragraph alignment. Other item formatting, partial selections, and RTF and HTML list structure remain incomplete. Fedora 45 verifies selected list text, layout, transfer and showcase behavior; the Microsoft WPF showcase cross-builds. Windows runtime and visual comparison remain unverified.
  `ListItem` and `AnchoredBlock` now follow the WPF serialization-manager decision for `ShouldSerializeBlocks`; the shared contract and its source references are recorded in [flow block serialization verification](../validation/COHORTS.md).
### System.Windows.Documents.Serialization

The ReachFramework `PrintTicket` prerequisite supports XML and its strongly typed settings; printer integration remains incomplete.

### System.Windows.Input
- `System.Windows.Input.CommandConverter` (class) - 0 members (partial: standard command conversion, custom static members, routed-command metadata and KeyBinding XAML conversion are available. TypeDescriptor discovery for the BCL ICommand interface works on CoreCLR through its TypeConverter attribute, and the framework commands, all public Slider and ScrollBar commands, and owners registered with XamlStaticMemberRegistry resolve with reflection fallback disabled. Custom owners that are not registered cannot be searched without reflection and throw while the fallback is disabled; the AOT generator registers every public or internal, non-generic class of the consuming project that declares a public static field or property of type ICommand (or a type that implements it) with RPF.XamlStaticMemberRegistry, so such an owner resolves with reflection fallback disabled without an assignment in code (verified in a Native AOT executable on Linux; owners in referenced assemblies without the generator still need an explicit Register call); compiled XAML resolves ordinary and namespace-qualified command literals for supported sources and binding entries, and a literal that cannot be converted throws an XamlParseException with the inner exception, the file and the line and position (the additive `CompiledCommandResolver.Resolve` overload with context), and a literal on a property of a custom control resolves through the owner that the compiler finds in the project symbols (awaiting verification: run on Linux only); Native AOT: the strict publish of validation/CommandConverterAot passes on Linux x64 for net10.0 and net11.0 and its 8 cases pass in the executable (generator-registered custom owners, framework commands and XAML literals); Windows and macOS publishes and a comparison with WPF 11 are not done)

### System.Windows.Interop
- `System.Windows.Interop.ActiveXHost` (class) - 0 members (awaiting verification: the OLE container, site and state machine are implemented for Windows and tested against a fake ActiveX object on Linux only; a real ActiveX control on Windows and the macOS/Linux `PlatformNotSupportedException` path on a real host are not verified; `WebBrowser` is unchanged and does not use ActiveX)
- `System.Windows.Interop.HwndHost` (class) - 0 members (awaiting verification: implemented in src/RPF.PresentationFramework/Interop/HwndHost*.cs with the upstream lifecycle (build on source change, reparent, destroy on Dispose, Handle, MeasureOverride, UpdateWindowPos from LayoutUpdated with the device-pixel box and ancestor clip, visibility and enabled state, OnDpiChanged, WndProc and MessageHook, keyboard sink registration, focus into the child, automation peer) over INativeChildWindowHost; tested against a fake window host, a fake Win32 API and the Wayland wire; the Windows backend is compiled and not run, the macOS backend is written and not compiled here, Wayland needs an application that draws into WaylandChildSurfaces; a `HwndSource` is a parent of the hosted window (the host finds the child window host of the source through the internal `HwndSource.NativeWindow`, and `PlatformHwndSourceWindow` implements `INativeChildWindowHost` over the backend that created the source window), and `WM_GETOBJECT` is answered: `HwndHost.WndProc` asks the peer for `GetInteropChild()` and passes the `InteropAutomationProvider` (the port of the upstream class: a fragment root over the hosted window, whose parent is the provider of the host peer) to `AutomationInteropProvider.ReturnRawElementProvider`; `HwndHostAutomationPeer` sets `IsInteropPeer` and the provider of the peer returns the interop child as first and last child. The provider is rebuilt when the handle of the hosted window changes (upstream builds it once). RPF marks only the content of a `Window` as `IsVisible`, so inside an `HwndSource` the host checks the `Visibility` of the elements up to the root of the source to decide whether to show the hosted window. The focus and enabled state of Wayland child surfaces is tracked by the toplevel (`FocusChild`, `ChildHasFocus`, `SetChildEnabled`; scripted compositor only). Open in code: layered child windows (Windows only; no upstream behaviour to port was found; `WindowsChildWindows` places child windows with SetWindowPos and SetWindowRgn). Tests: HwndHostSourceParentTests, HwndHostAutomationInteropTests (Presentation.Tests). See docs/hwnd-host.md)

### System.Windows.Markup

### System.Windows.Markup.Localizer
- `System.Windows.Markup.Localizer.BamlLocalizer` (class) - 0 members (partial: `ExtractResources` and `UpdateBaml` work on a record level BAML reader and writer that reproduces SDK compiled BAML byte for byte, and on ports of the WPF localization tree, updater and serializer (keys, categories, readability, modifiability, comments, placeholders, reordering, errors); `PropertyTypeReference`, `PropertyWithExtension`, `PropertyWithStaticResourceId` and `PropertyCustom` values of boolean, enumeration, brush and dependency property type are offered with the value text of WPF's BamlReader, and a translated value that starts with `{}` is a literal and one that starts with a single brace is compiled when it is a type, static, static resource or dynamic resource extension with one positional argument; `PropertyWithExtension` and `PropertyWithStaticResourceId` values that name a system resource key (a negative identifier) are offered as `{x:Static SystemColors.XKey}` and the like, from a table in WPF's SystemResourceKeyID order (BamlSystemResourceKeys); the non-optimized `PropertyWithStaticResourceId` (WPF throws InvalidCastException there) and the namespace prefix of a type of an undeclared namespace (WPF's GetXmlnsPrefix also gives none) are not differences; the binary decoders of the five other `PropertyCustom` serializers (Int32Collection, PointCollection, Point3DCollection, Vector3DCollection and path data) are ported as `MS.Internal.Media.BamlBinaryValues` and shared with `Baml2006Reader`, and the `Assembly.Load`, `XmlnsDefinitionAttribute` and `ContentPropertyAttribute` reads run only while reflection discovery is on, with registered-only lookup (`XamlSchemaTypeRegistry.RegisterXmlnsAttributes`, `RuntimeTypeRegistry.RegisterTypeName`, the registered XAML schema) otherwise (awaiting verification: Linux only, no Native AOT publish); awaiting verification, no open code work: a property of a compiled markup extension and a changed plain property are written as PropertyWithConverter with the converter that WPF chooses, TypeInfoWithSerializer records are written, the static resources of a changed value in deferred content are written in the header of their key, system resource keys of {x:Static SystemColors...} and the like are written with the negative SystemResourceKeyID, and an owner type that cannot be loaded fails as in WPF (BamlConverterResolver, BamlKnownConverters, BamlMapTable.EnsureType, BamlDeferredContent, BamlSystemResourceKeys; awaiting verification: Linux only, hand computed record lists from the WPF 11 sources, no BAML compiled by the Microsoft SDK holds these records, not read with Baml2006Reader, no comparison with WPF output, not run on Windows or macOS); a changed extension (named parameters, several positional arguments, quoted arguments, nested extensions, Binding, TemplateBinding, RelativeSource, x:Null, x:Array and any other MarkupExtension of a resolvable type) is compiled to the records of WPF's BamlWriter (BamlMarkupExtensionScanner, BamlMarkupExtensionCompiler, BamlExtensionEmitter; awaiting verification: Linux only, hand computed record lists and a read and write again by the localizer's reader, no BAML compiled by the Microsoft SDK holds a changed extension, not read with Baml2006Reader); a changed custom value (boolean, enumeration, brush, dependency property, point, 3D point, 3D vector and integer collections, path data) is compiled to the PropertyCustom record that WPF's BamlWriter writes (BamlCustomPropertyWriter; awaiting verification: Linux only, hand computed bytes and decoder round trips, no byte comparison with SDK compiled BAML because no repository fixture holds a custom value, a dependency property that cannot be resolved is written as a string record where WPF reports an error); the TypeConverterAttribute reads of the converter choice run only while reflection discovery is on; documented differences: the complex form of a static resource in deferred content (StaticResourceStart/StaticResourceEnd) and TextWithId in a resource section are not written, resource numbers of an unchanged dictionary are kept and only a changed value is renumbered, and a changed plain text on an owner type that cannot be loaded is written without a converter where WPF fails; the portable BAML loader reads x:Uid records in the document and in deferred content and sets Uid where the type has it (awaiting verification: run on Linux only); not compared with WPF on Windows or macOS. See docs/baml-localization.md)

### System.Windows.Markup.Primitives

### System.Windows.Media.Media3D
- `System.Windows.Media.Media3D.Viewport2DVisual3D` (class) - 0 members (awaiting verification: code is complete on all three systems and has run on Linux only. Covered: the hosted visual as visual child with inherited values and own layout, the dummy ContainerVisual that sits between the surface and the hosted visual while CacheMode is a BitmapCache (VisualTreeHelper.GetParent of the hosted visual is the dummy, its parent is the surface, GetChild(surface, 0) returns the hosted visual), the host material painted with an image of the visual, ray hit mapping for InputHitTest, mouse position, over state, capture, press routing and keyboard focus, pointer input from a platform window (WindowInputDispatcher hit test, hover, press, release, wheel, capture and local positions through the surface), Tab and arrow navigation into and out of the hosted tree and over the UIElement3D elements of the viewport, IsEnabled inherited from the viewport, Loaded/Unloaded, IsVisible, PresentationSource.FromVisual and SourceChanged of hosted elements, RenderOptions caching hints and thresholds and CacheMode carried on the brush of the host material copy, and regeneration of the material copy when a material property changes. Not run: Windows and macOS (no platform-specific code was added); not covered by a test: native touch and stylus packets over a surface. See docs/viewport2dvisual3d.md)

### System.Windows.Navigation

### System.Windows.Shell
- `System.Windows.Shell.JumpList` (class) - 0 members (partial: the framework logic follows WPF (validation, categories, rejection reasons, items removed by the user, the attached property and the initialization contract) and is tested against a fake backend; the Windows backend (ICustomDestinationList) is compiled, not run; the Linux backend serves the tasks as a com.canonical.dbusmenu quicklist and records recent files in recently-used.xbel, tested on a private bus; the macOS backend serves the tasks as the dock menu (applicationDockMenu:) and records recent files with noteNewRecentDocumentURL:, compiled against the macOS reference with its layout and rejection rules tested on Linux and never run on a Mac; Linux and macOS have no frequent or recent category and never report items removed by the user. See [shell integration](shell-integration.md))
- `System.Windows.Shell.TaskbarItemInfo` (class) - 0 members (partial: the values, coercions and forwarding follow WPF and are tested against a fake backend; the Windows backend (ITaskbarList3) is compiled, not run; on Linux the progress state and value reach the launcher entry (com.canonical.Unity.LauncherEntry), tested on a private bus, and the overlay, description, thumbnail clip and thumb buttons have no equivalent; on macOS the progress is a bar drawn on the dock tile, the overlay is drawn over the application icon and a short description is the badge, compiled against the macOS reference with the bar, badge and geometry rules tested on Linux and never run on a Mac, while the thumbnail clip and thumb buttons have no equivalent. See [shell integration](shell-integration.md))
- `System.Windows.Shell.WindowChrome` (class) - 0 members (partial: the caption height, the resize border, IsHitTestVisibleInChrome and ResizeGripDirection are hit tested by the framework and start the native move and resize on Windows, macOS and Wayland; on Windows GlassFrameThickness, NonClientFrameEdges, UseAeroCaptionButtons and CornerRadius are applied (DwmExtendFrameIntoClientArea, WM_NCCALCSIZE, WM_NCHITTEST with DwmDefWindowProc, and the rounded window region of WM_WINDOWPOSCHANGED, one or four rounded rectangles clipped to the work area when maximized), compiled with its arithmetic and its region calls tested on Linux through fakes (awaiting verification: never run on Windows); the template root of a window is moved by the negative frame border for NonClientFrameEdges on every host that supplies the border (`IWindowChromeFrameHost`), tested on Linux; macOS and Wayland have no frame of the system to change, so GlassFrameThickness, NonClientFrameEdges and UseAeroCaptionButtons have no effect there; the `WM_SIZE` and system menu item handling and the right click on the caption of `WindowChromeWorker` are ported behind `IWindowsSystemMenuApi` (decision table and call order tested on Linux through a fake, awaiting verification: never run on Windows); a window with a backdrop or extended glass is cleared to transparent as the background colour of the composition target is in WPF. See [window chrome](window-chrome.md))

## PresentationCore.dll

Missing types: 41. Missing members (including on missing types): 90.

When a matching input binding clears its command, later command-gesture matching now receives its retained target and parameter, following the WPF `CommandManager.TranslateInput` source. All 29 routed-command tests and the showcase's F7 scenario passed on Fedora 45; the previous package fails the new regression. The WPF oracle and showcase cross-build, but Windows execution, physical input and visual comparison remain unverified.

Input-binding matching reads the live local and class collections in reverse order, as in WPF's `InputBindingCollection.FindMatch`, rather than a snapshot taken before gesture callbacks. A regression checks replacement of a lower-priority local binding during a match; it fails with the previous package. All 28 routed-command tests and the showcase's F12 replacement scenario passed on Fedora 45. The Windows WPF fixture and showcase cross-build, but Windows execution, physical input, other reentrant mutation cases and visual comparison remain unverified.

If a matching input gesture clears its binding's command, routing now stops searching that binding group and proceeds to the next WPF command source, following the published `InputBindingCollection.FindMatch` and `CommandManager.TranslateInput` implementations. Twenty-seven routed-command tests and the showcase's F11 scenario passed on Fedora 45; the regression fails against the preceding package. The Windows WPF fixture and showcase cross-build but have not run on Windows. Other reentrant collection mutations, physical input and visual comparison remain unverified.

Input translation now treats `ApplicationCommands.NotACommand` as the sentinel in the published WPF `CommandManager` source: it suppresses a matching local shortcut without querying the command or handling the key, so an ancestor can still handle it. The 26 routed-command tests and the showcase's headless routed-command scenario pass on Fedora 45. The Windows WPF oracle and showcase cross-build, but Windows execution and physical keyboard input remain unverified.

`Rect3D.Contains` now compares points with each computed upper edge, as in the published WPF 10 source. Fedora 45 tests cover infinite edges and finite rounding; the Windows WPF oracle has not yet run for these cases. This behavior fix does not complete the Media3D inventory.

`Rect3D.Union` likewise uses the difference between rounded endpoints as in that WPF source, including when a small extent at a large coordinate rounds to zero. Two focused tests and the showcase smoke test pass on Fedora 45; Windows runtime comparison remains pending.

For a point operand, `Rect3D.Union` constructs bounds from two identical endpoints, preserving NaN extents for infinite coordinates as in the published WPF source. Three union tests and the showcase smoke test pass on Fedora 45; the WPF oracle cross-builds but has not run on Windows for this case.

`Rect3D.Intersect` retains the sign of a zero extent from the endpoint subtraction, as in the published WPF source. Two focused tests and the showcase smoke test pass on Fedora 45; the WPF oracle cross-builds but Windows runtime comparison remains pending.

`Vector3D` division and the final normalization step multiply by the reciprocal, as in the published WPF 10 source. Two targeted tests, twelve existing 3D math tests, and the showcase smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime comparison remains pending.

`Vector3D.AngleBetween` uses WPF's half-angle calculation for acute and obtuse directions, including nearly parallel vectors. Two targeted tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime comparison remains pending.

The `Quaternion` axis-angle constructor now uses the ordinary axis length and reciprocal division as in the published WPF 10 source, including underflow and overflow behavior. Two targeted tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime comparison remains pending.

`Quaternion.Angle` uses WPF's ordinary-first vector magnitude and overflow fallback, including tiny, infinite-W and signed-zero cases. Two targeted tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime comparison remains pending.

`Quaternion.Normalize` uses WPF's ordinary-first squared magnitude and overflow fallback, including tiny-value underflow. Two targeted tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime comparison remains pending.

`Quaternion.Invert` conjugates and divides by the ordinary squared magnitude, matching the published WPF source's underflow and overflow behavior. Two targeted tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test pass on Fedora 45. The WPF showcase and oracle cross-build; Windows runtime and visual comparison remain pending.

`Quaternion.Multiply` preserves WPF's distinguished-identity shortcut and component evaluation order. Two focused tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime and visual comparison remain pending.

Quaternion addition, subtraction and conjugation preserve WPF's distinguished identity behavior, including signed zero and subsequent multiplication. Three focused tests, twelve existing 3D math tests, five showcase math tests and the Weston smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime and visual comparison remain pending.

`Quaternion.IsNormalized` excludes the exact tolerance boundary, following the published WPF `DoubleUtil.IsOne` implementation. One focused test, twelve existing 3D math tests, five showcase math tests and the Weston smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime and visual comparison remain pending.

The seven 3D math value types now carry WPF's serializable metadata. Seven focused cases, twelve existing 3D math tests, five showcase math tests and the Weston smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime, visual comparison and serialized-format compatibility remain unverified.

### System.IO.Packaging

### System.Windows

### System.Windows.Automation.Peers
- `System.Windows.Automation.Peers.UIElementAutomationPeer` (class) - 0 members (verification only: SynchronizedInput pattern, input manager hooks and the three events are implemented on Linux; not compared on Windows or macOS)

### System.Windows.Input
- `System.Windows.Input.Stylus` (class) - 0 members (awaiting verification: Linux only; the Windows answer to `WM_TABLET_QUERYSYSTEMGESTURESTATUS` is compiled and not run, and Wayland and macOS have no equivalent query. `Capture(element, CaptureMode.SubTree)`, `Captured` and `DirectlyOver` under capture, the Got and Lost order, the mouse capture sync, plug-in routing by element bounds with Enter and Leave in air and in contact, and the inherited `IsPressAndHoldEnabled`, `IsFlicksEnabled`, `IsTapFeedbackEnabled` and `IsTouchFeedbackEnabled` on `FrameworkElement` and `FrameworkContentElement` follow WPF. See [ink and stylus](ink-and-stylus.md))
- `System.Windows.Input.InputLanguageManager` (class) - 0 members (partial: the keyboard layouts come from the platform on Windows (`GetKeyboardLayoutList`, `WM_INPUTLANGCHANGE`, `ActivateKeyboardLayout`; not run there), on Wayland (the layouts and the group of the compositor's xkb keymap; a client cannot switch the layout, so setting `CurrentInputLanguage` keeps it) and on macOS (the enabled keyboard input sources of Text Input Sources, `kTISPropertyInputSourceLanguages` mapped to cultures, `TISSelectInputSource` for setting `CurrentInputLanguage`, the `kTISNotifySelectedKeyboardInputSourceChanged` and `kTISNotifyEnabledKeyboardInputSourcesChanged` distributed notifications for changes; compiled against the macOS reference and the mapping tested on Linux, never run on a Mac); `InputLanguage` and `RestoreInputLanguage` switch and restore the language with focus)
- `System.Windows.Input.InputMethod` (class) - 0 members (awaiting verification: the state properties are kept and raise `StateChanged`; the preferred state, conversion mode, sentence mode, input scope and content hints of the focused text box and the state set on the current input method are carried to the platform input method (Wayland content type and hints, Windows open status and conversion mode, macOS ignores them), and a change that the user makes in the input method is read back into `ImeState`, `ImeConversionMode` and `ImeSentenceMode` on Windows (WM_IME_NOTIFY and the TSF compartments) and into `ImeState` on macOS (input source selection); PreferredImeState Off and IsInputMethodEnabled false disable the input method for the focused control on every platform; `CanShowConfigurationUI`, `CanShowRegisterWordUI`, `ShowConfigureUI` and `ShowRegisterWordUI` use ImmConfigureIME on Windows IME layouts and are false elsewhere; the Windows read-back and dialogs are compiled on Linux and tested against fakes, the macOS read-back is not compiled here (no macOS workload), and none of it was run on Windows or macOS; on Wayland the open state is read back (done after enable is open, disable, reset and leave are closed; an approximation, scripted compositor only); open: conversion and sentence modes cannot be read back there (zwp_text_input_v3 has no protocol state for them and there is no X11 input method backend), and text services that are not IME layouts show no dialog; see [input method composition](ime-composition.md))

### System.Windows.Interop
- `System.Windows.Interop.CursorInteropHelper` (class) - 0 members (awaiting verification: Windows and macOS. `Create(SafeHandle)` reads an HCURSOR on Windows (`GetIconInfo`) and an NSCursor pointer on macOS (through the additive `RPF.Presentation.NativeCursorHandles.Reader`), encodes a 32 bit `.cur` and keeps the handle until the cursor is disposed; tested on Linux with a fake, and the macOS reader was not compiled. On Wayland it throws `PlatformNotSupportedException`, because a native cursor handle has no meaning there. Custom `.cur` and `.ani` cursors are shown on Wayland (wl_shm cursor surface, buffer scale, animation from the window pump) and on macOS (NSCursor from the pixels, NSTimer animation); the decoder, the wire requests and the rules pass on Linux, a compositor run and a macOS run are open. See [cursor](cursor.md))
- `System.Windows.Interop.D3DImage` (class) - 0 members (partial: `SetBackBuffer` on Windows opens an `IDirect3DSurface9` through COM vtable calls, keeps a reference, reads the dirty rectangles into a CPU copy on the last `Unlock` (A8R8G8B8, X8R8G8B8, A2R10G10B10), and drives `IsFrontBufferAvailable` and its event from `TestCooperativeLevel`, with `enableSoftwareFallback`; the logic passes on Linux with a fake surface (awaiting verification: the Direct3D 9 code compiles only for Windows targets and has not run). Deviation: the image shows a CPU copy, WPF composes the surface on the GPU. On Linux and macOS a non-zero buffer throws `PlatformNotSupportedException`. See [interop imaging](interop-imaging.md))
- `System.Windows.Interop.HwndSource` (class) - 0 members (partial, awaiting verification: a shown Window is presented by an HwndSource whose Handle is the native handle of the host, with an HwndTarget, FromVisual and FromHwnd; new HwndSource(HwndSourceParameters) and the other constructors create a real native window through INativeHwndSourceBackend (Windows CreateWindowEx with class style, style, extended style, position, size, name and parent; macOS NSWindow or a borderless child NSWindow; Wayland xdg_toplevel); AddHook and RemoveHook run in the upstream order before RPF handles a window message on Windows, and are kept and never called on macOS and Wayland; SizeToContent, AutoResized, UsesPerPixelOpacity, AdjustSizingForNonClientArea, RestoreFocusMode, AcquireHwndFocusInMenuMode, DpiChanged, the keyboard sinks, Dispose and Disposed are implemented. A WS_CHILD source on Wayland is a `wl_subsurface` of the window named by the parent handle (`wl_subcompositor` binding, `set_desync`, `set_position`, fractional scale of the parent, resize and dispose; tested against a scripted compositor on Linux, awaiting verification: never run against a real compositor). A Wayland child source can be shown and hidden alone and reattached to another parent, receives the keyboard focus handed from the toplevel (keys, repeat and the text-input redirect) and owns popups through the carrying toplevel (scripted compositor only, awaiting verification: never run against a real compositor). Open: the macOS child is a child NSWindow, not an NSView; the platform window of a source does not read text-input notifications, so composition in a Wayland child source is not delivered; GPU-committed buffers are not kept across hide and show. A source is now accepted as the parent of an `HwndHost`: its window implements `INativeChildWindowHost` when the backend supports child windows. The Windows code is compiled (the Platform builds on Linux include it) and not run; the macOS files are not compiled. Verified on Linux only; see docs/hwnd-source.md.)
- `System.Windows.Interop.HwndTarget` (class) - 0 members (awaiting verification: the composition target of the window of a source: RootVisual, BackgroundColor, RenderMode (software only or GPU), UsesPerPixelOpacity, and TransformToDevice and TransformFromDevice from the window resolution, updated by WM_DPICHANGED on Windows and by the output scale elsewhere. Verified on Linux against a fake backend; not run on Windows or macOS.)
- `System.Windows.Interop.Imaging` (class) - 0 members (partial: `CreateBitmapSourceFromHBitmap` (`GetObject`, `GetDIBits`, palette, source rectangle, `BitmapSizeOptions`) and `CreateBitmapSourceFromHIcon` (`GetIconInfo`, colour and AND mask) are written for Windows and tested with a fake on Linux (awaiting verification: Windows run; alpha from the mask and the area-averaging scaler were not compared with WIC); they throw `PlatformNotSupportedException` off Windows. `CreateBitmapSourceFromMemorySection` works on Windows (`MapViewOfFile`) and, as an RPF addition, on Linux and macOS with a POSIX file descriptor mapped with `mmap` (tested on Linux with a real file))
- `System.Windows.Interop.InteropBitmap` (class) - 0 members (awaiting verification: Windows with a real section. CopyPixels reads the live section at its offset and stride, including sub-byte regions; the drawn snapshot is copied again at Invalidate (only the dirty rectangle for the render formats, the whole bitmap for other formats) and Changed is raised; clones are fixed copies of the pixels of the moment of the clone; tested on Linux with a fake and with a real mapped file)

### System.Windows.Media

`VisualTreeHelper.GetOffset` and protected `VisualOffset` support tested explicit positioning and layout publication, including skipped arrangements and nonfinite coordinates. Layout rounding, layout transforms, constrained alignment and custom arrange overrides remain incomplete or unverified; Windows RPF execution remains unverified.

Tested path flattening limits work for invalid and extreme cubics, handles nonfinite path bounds and applies relative tolerance after path transforms. Native subdivision samples, unfilled figures, and extreme area and hit-testing behavior remain incomplete.

The declared `FontEmbeddingManager` metadata was compared with the WPF 10.0.13 reference; its focused behavior tests were run on Linux.

The focused Linux Native AOT font fixture also exercises a `.tte` source with runtime registration generation disabled.

Bounded font enumeration accepts matching Macintosh Roman family-name records alongside supported Unicode names.

The source-backed raw name reader charges Macintosh Roman decoding to its character budget; direct raw-parser calls retain the opt-in behavior.

Bounded localized font enumeration supports Windows name encoding identifiers 0 through 5 and 10 when the raw records satisfy the localized agreement checks.

For supported Windows and Macintosh English Roman name records, localized legacy and preferred names may differ between locales when they agree within each locale; weight-width-slope names must either be absent or cover the same locales with matching values. The first supported DirectWrite-ordered locale supplies the family source.

Linux tests cover one-face version-one and version-two TrueType and CFF font collections.

Bounded font enumeration supports individual TrueType and CFF application package font parts through a registered package, filters non-font package filenames, and supports simple entry-assembly content or main-assembly neutral generated-resource directories containing at most one font. Simple entry-assembly content files and generated font streams can also be loaded without a registered package; satellite resource directories and other package directory cases remain incomplete.

Generated application font paths in this subset may contain escaped spaces, number signs, percent signs, question marks and valid percent-encoded UTF-8 characters; other URI escapes remain incomplete.

Content files can use the supported escapes in their literal relative paths; broader content URI behavior remains incomplete.

Main-assembly neutral generated-resource directory enumeration is checked by the [FontsGeneratedResourcesAot fixture](../validation/FontsGeneratedResourcesAot/README.md).

- `System.Windows.Media.FontFamily` (class) - 0 members (verification only for the font-reading part: family metrics of an explicit single font location come from the face whatever its style, with the signed typographic line gap when the face selects typographic metrics, and names no longer depend on the legacy, typographic and weight-width-slope names agreeing; the rest of the note stays as it was: named families resolve through the managed installed-font collection, `FamilyMaps` of anonymous families (their own maps), of named composite families (the shared maps of the composite font, with changes dropping its cached fallbacks) and an empty read-only collection for physical families, composite font files, and the unverified cases of package locations; Windows and macOS were not compared)
- `System.Windows.Media.FontFamilyMapCollection` (class) - 0 members (partial: anonymous and named-family collection behavior is implemented, named installed families report an empty read-only collection and the system composite fonts keep their ported maps internal, and a change of the maps of an anonymous family keeps the first resolved family and its metrics, as WPF does; awaiting verification: not compared with WPF on Windows, not run on macOS)
- `System.Windows.Media.Fonts` (class) - 0 members (partial: `SystemFontFamilies` and `SystemTypefaces` enumerate the TrueType and OpenType fonts and collections of the platform font directories into one managed collection (not a DirectWrite font collection: no fonts from other sources, no simulated faces in lists, duplicate faces collapsed); the named instances of a variable font are faces of its family with the weight, stretch and style of their `wght`, `wdth`, `ital` and `slnt` coordinates and the subfamily names of `fvar`, as DirectWrite lists them, and a `Typeface` request picks the nearest instance by the matching rule; `GetFontFamilies` and `GetTypefaces` read directories with several fonts, collection files and `.compositefont` files, a file with named instances as several faces, and a location with exactly one font through the single-font path, which takes any well formed font (the family name is the first localized family name, a request that differs from the only face is simulated bold and oblique, family metrics come from that face whatever its style); the [Native AOT fixture](../validation/FontsAot/README.md) covers CFF outlines, a general font matrix, bold simulation, a CFF subset, host-dependent name languages, a variable font with its instances, a format 14 map and a Shift-JIS map as well; an instance without a subfamily name is named from the `STAT` axis values; locations: a file, a directory, an application folder, a `;component` folder of a referenced assembly, a package part or folder and `http`/`https`, with a query and a fragment ignored as upstream does; an `ftp` location is downloaded (binary, passive mode, the user name and password of the address or an anonymous login); open: the family and face names are DirectWrite-ordered by RPF's rule; Windows and macOS were not compared)
- `System.Windows.Media.FormattedText` (class) - 0 members (partial: `Extent` and the overhangs come from the lines of the managed text formatter when no measurer or a glyph-providing measurer is registered, and `TextAlignment.Justify` is laid out; `Draw`, `BuildGeometry` and `BuildHighlightGeometry` come from the `TextLine`s of the managed formatter, in the `TextFormattingMode` of the constructor, when no measurer or a glyph-providing measurer is registered and every typeface has a font file, with `Width`, `Height`, `Baseline` and `MinWidth` of the text that is drawn that way taken from the same lines, and `Extent` and the overhangs come from the formatter lines for every measurer when the typefaces resolve to font files; the shaping language follows the culture of the text, per range through `SetCulture`; the run properties given to the formatter report the hinting size 12 that WPF uses (awaiting verification: run only on Linux); still open: plain single-style text is recorded as one text command that the renderer draws with its own layout (with a glyph-providing measurer its `Width`, `Height`, `Baseline` and `MinWidth` are the measurer's, so that they agree with what is drawn; moving it to the formatter lines changes every consumer of the recorded text command: the Skia renderer, the XPS writer, hit testing and ink) and a fixed-advance measurer keeps its own layout for `Draw` and the geometries. The `TextFormattingMode` of the constructors is kept and display mode rounds advances to whole device pixels at `PixelsPerDip`; `SetNumberSubstitution` substitutes digits. `TextBlock`, `AccessText` and `Label` content read `TextOptions.TextFormattingMode`, `NumberSubstitution`, `Language` and `TextBlock.IsHyphenationEnabled`; see docs/text-options.md)
- `System.Windows.Media.GlyphRun` (class) - 0 members (partial: initialization, constructors, list validation, hit testing, caret navigation, ink bounds and `BuildGeometry` are available for upright and sideways runs of every readable face (TrueType, CFF and CFF2 outlines, bold-simulated outlines, sheared italics); the default and legacy constructors take the system display scale that the platform published for the process (`RPF.Text.SystemPixelsPerDip`, as for the text formatter), one before a platform published it (`ISystemMetricsSource` carries no DPI); a nonempty outline that normalizes to empty adds nothing to the geometry; open: curve normalization is approximate with finite precision, the sideways simulated oblique and the bold outline are RPF's rules, and Windows RPF execution was not compared)
- `System.Windows.Media.GlyphRunDrawing` (class) - 0 members (partial: the contract, resource cloning, ink bounds and Skia rendering through the managed outlines of every readable face, including bold-simulated and CFF2 outlines; rendering does not match WPF's hinted text rasterization; the visual targets of `VisualBrush` and `BitmapCacheBrush` used as brushes or opacity masks inside a drawing, and the content of those visuals, are validated before any sibling of the drawing is painted, so a recursive or unsupported target fails the render with nothing painted (awaiting verification: Windows and macOS); Windows RPF execution was not compared)
- `System.Windows.Media.GlyphTypeface` (class) - 0 members (partial: every well formed TrueType, TrueType collection, CFF1 (name-keyed and CID-keyed) and CFF2 face is read, and a variable font at each of its named instances; see [glyph-outlines.md](glyph-outlines.md) and [system-fonts.md](system-fonts.md). Character maps: cmap formats 0, 2, 4, 6, 10, 12 and 13, the records of the legacy Windows code pages (Shift-JIS, GBK, Big5, Wansung, Johab) and the Macintosh scripts (Roman with its Icelandic, Turkish, Croatian and Romanian variants, Central European, Cyrillic and Ukrainian, Greek, Hebrew, Arabic and Thai through built-in tables of the Apple mapping tables, and Japanese, Traditional Chinese, Korean and Simplified Chinese through the code pages of the host, a record being skipped when the host has none), and format 14 variation sequences, which the text shaper uses (a non-default sequence shows its own glyph, a default or unlisted one the glyph of the base character, and the selector is never drawn). Names: all fourteen localized name dictionaries read Windows records, Unicode platform records, Macintosh English records and Macintosh records of the supported scripts (listed under the locale of the Macintosh language ID, unless a Windows record has it, which is RPF's rule); a Windows record with a host-dependent language ID (neutral, user, system, custom or UI default) is reported under the locale of the host and a custom or transient ID as `und`, a rule that is RPF's. Outlines: composite glyphs have no profile restriction (scaled offsets, depth, point and component counts, maxp declarations), any CFF FontMatrix (Top DICT and Font DICT concatenated), several Font DICTs, VORG vertical origins, unaligned collection tables. Variable fonts: `fvar` axes and named instances, `avar` segment maps (versions 1 and 2), `gvar` (shared and private tuples, intermediate regions, shared and private point numbers, IUP, phantom points, composite offsets), CFF2 `blend` with the item variation store, `HVAR`, `VVAR` (advance heights, top side bearings and vertical origins, which `VORG` takes through the `VVAR` origin mapping) and `MVAR`; an instance keeps the unrounded results (outline points, composite offsets, advances, bearings, advance heights and vertical origins, kept in a private `RPFI` table of the instance image, an RPF convention) and the vertical phantom points of `gvar` give the advance height and top side bearing without `VVAR`; `cvar` has no effect because RPF runs no instructions; `GetFontStream` returns the font file as is; a URI opens the default instance and a named instance is the face index `((instance + 1) << 16) | face` of a font location, an RPF convention. Simulations: bold widens advances by 1/50 em and emboldens outlines by an algorithm that is RPF's, italic shears by the native 87/256 (a sideways run rotates the sheared outline). `ComputeSubset` writes a TrueType subset or, for CFF and CFF2 faces, a new CFF font, and is not byte-identical to WPF; for an instance of a variable font it and the italic simulation use the rounded `glyf` and `hmtx` values. Open: the unrounded instance values are not used by `ComputeSubset` and the italic simulation of an instance, the left side bearing of a CFF2 instance comes from its charstring, the bounds of an instance composite glyph are the union of the boxes of its components, avar version 2 and the Hebrew and Thai Macintosh ligature and positional sequences (mapped to their first base character) were written from the specification and the Apple tables without a native measurement; the native scaler budgets (4096 subroutine tokens, 16384 segments, 96 stems) and the table-metric fallback above 13107 units per em are kept as measured; a rendering size that is infinite or underflows the single-precision scale still throws `NotSupportedException` for fonts other than CFF (WPF computes the outline in native code, `MilGlyphRun_GetGlyphOutline`, whose source is not available, so the behavior is not followed); the RPF rules named above, the bold bearings and the sideways simulations have no native measurement; Windows and macOS were not compared; typefaces of one font file share the parsed data of the file, see [glyph-outlines.md](glyph-outlines.md))
- `System.Windows.Media.MediaClock` (class) - 0 members (awaiting verification: Windows and macOS, and the FFmpeg provider driving a real file; the follow of the player position was tested on Linux with a fixture provider only. The clock follows the player position as the sync slip of WPF does: each tick advances the clock by the positive progress of the player position (extrapolated between provider snapshots at the requested speed while the media plays and does not buffer), a stalled or buffering player holds it, a seek or a new traversal restarts the follow, and `GetCurrentTimeCore` returns the player position while a player is bound and opened. WPF has no tolerance, so RPF adds none. Slipping clocks reject `AutoReverse`, `AccelerationRatio` and `DecelerationRatio` on themselves and their parents as in WPF. See [media clock binding](media-clock-binding.md))
- `System.Windows.Media.MediaPlayer` (class) - 0 members (partial: `ScriptCommand` (and the `MediaElement` relay) is raised for the Script Command Object of the ASF header of the source, read in managed code for local files and for `http` and `https` sources (header only, up to 16 MiB), once per command as the playing position passes its time; a seek repositions without reporting the commands it jumps over and nothing is reported while paused; other containers have no script commands, as in WPF (awaiting verification: the reader ran on Linux against hand-built ASF headers, a local file and a stream; no real ASF or WMV file, no HTTP source and no Windows or macOS run). Buffering events, `IsBuffering`, `BufferingProgress` and `DownloadProgress` follow the provider snapshots; sources resolve as in WPF: relative sources and `pack://siteoforigin` against the application directory, the base URI of a `MediaElement` or a `MediaTimeline` unless it is a pack URI, `pack://application` fails through `MediaFailed`, and the FFmpeg provider opens `http` and `https` through a managed range-request download with buffering and download progress; streams as sources and other network schemes are not supported. See [media sources](media-sources.md))
- `System.Windows.Media.RenderOptions` (class) - 0 members (partial: `CachingHint` and the cache invalidation thresholds are honoured in the Skia renderer for frozen `DrawingBrush` tiles, `ImageBrush` tiles of a `DrawingImage`, raster `ImageBrush` tiles with a frozen bitmap, and `VisualBrush` tiles, which are repainted when the target visual or a descendant is invalidated; the paint and shader that wrap a kept tile are kept with it, so an unchanged kept tile allocates nothing per draw (awaiting verification: Windows and macOS; the allocation was not traced with EventPipe `GcVerbose`). See [render options](render-options.md))
- `System.Windows.Media.Typeface` (class) - 0 members (verification only for the font-reading part: a typeface of a location with exactly one face is that face simulated bold and oblique by the rule of installed faces, and a typeface of a variable font opens the nearest named instance; the substitution rule of the managed fallback, the composite typeface metrics of `.compositefont` files and the unverified package-location cases stay as they were; Windows and macOS were not compared)

### System.Windows.Media.Effects
- `System.Windows.Media.Effects.PixelShader` (class) - 0 members (partial: the shader bytecode is loaded from a file or pack UriSource, a relative UriSource resolved against the application base URI, or a stream, as in WPF: a stream that cannot seek or whose length is not a whole number of four byte words is refused and a null stream clears the shader; the shader version is read from the first token; ps_2_0, ps_2_x and ps_3_0 bytecode is validated and run by the managed shader machine, and bytecode that is not valid raises InvalidPixelShaderEncountered once and leaves the content unchanged; ShaderRenderMode.HardwareOnly leaves the content unchanged; verified on Linux only)
- `System.Windows.Media.Effects.BlurEffect` (class) - 0 members (awaiting verification: Windows and macOS, and a pixel comparison with WPF. `RenderingBias` is read by the Skia renderer: `Quality` convolves a Gaussian at layer resolution, `Performance` (the default) blurs a half resolution copy with half the standard deviation and scales it back when the standard deviation is at least 2 local units (radius 6); narrower blurs and `KernelType.Box` blurs are not affected. The kernels are RPF's own and were not compared with WPF's)
- `System.Windows.Media.Effects.DropShadowEffect` (class) - 0 members (awaiting verification: Windows and macOS, and a pixel comparison with WPF. `RenderingBias` selects the blur of the shadow as it does for `BlurEffect`)
- `System.Windows.Media.Effects.ShaderEffect` (class) - 0 members (partial: registers, padding, sampler and constant bindings, the register limits of ps_2_0 and ps_3_0, the constant types float, double, Color, Point, Size, Vector, Point3D, Vector3D and Point4D (and int, bool for ps_3_0), UpdateShaderValue and cloning work, and the Skia renderer runs the pixel shader over the rendered element, its padding and its sampler brushes at the device resolution; `dsx` and `dsy` difference over 2 x 2 quads (shaders that use them run in quads, with helper lanes beyond the edge and lowest-index-first lanes on divergence), `setp`, predicated instructions, `breakp` and `p0` run, `texldl`, `texldb` and `texldd` select a level of a lazily built 2 x 2 box filter mip chain (isotropic selection, trilinear for bilinear samplers), and `DdxUvDdyUvRegisterIndex` holds (ddx(u), ddx(v), ddy(u), ddy(v)) as the WPF documentation defines it (awaiting verification: Windows and macOS, and a comparison with a GPU). Cube and volume samplers are not implemented because WPF cannot reach them: its sampler properties take a `Brush`, which always gives a 2D texture. See [shader effects](shader-effects.md))

### System.Windows.Media.Imaging
- `System.Windows.Media.Imaging.BitmapDecoder` (class) - 0 members (partial: stream, absolute-file and pack URI snapshots are supported; frames are decoded on first read unless the cache option is OnLoad without DelayCreation, as in WPF (unrecognized data is decoded at creation so the host can reject it). The Skia host decodes bounded 1-, 2-, 4- and 8-bit indexed TIFF color maps to opaque BGRA and uncompressed 8-bit grayscale and RGB chunky TIFF strips with optional straight alpha, plus planar grayscale and RGB strips with optional straight alpha, in either byte order, including multiple frames; big-endian, two-strip grayscale fixtures for both intensity interpretations pass on Fedora 45, and their WPF comparison fixture cross-builds but has not run on Windows. PackBits, LZW, and Adobe and legacy Deflate compressed chunky and planar strips are decoded with a 32 MiB expanded-strip limit; grayscale and RGB chunky, two-strip RGBA chunky, and planar RGB, RGBA and grayscale-alpha cases pass on Fedora 45. The RGBA WPF comparison fixture cross-builds but has not run on Windows, and other PackBits layouts remain unverified. Deflate grayscale, planar RGB and a grayscale predictor case pass on Fedora 45; both Deflate identifiers pass grayscale and planar RGB cases; zlib streams must end in the matching Adler-32 trailer, and Windows behavior and trailing-data compatibility remain unverified. LZW uses TIFF early-change code widths and requires clear and end codes; libtiff-generated grayscale, RGB predictor and four-strip RGBA predictor fixtures pass on Fedora 45. The RGBA WPF comparison fixture cross-builds but has not run on Windows; other LZW layouts, malformed data and WPF behavior remain unverified. Planar grayscale and RGB use bounded per-plane strips; 8-bit horizontal differencing is reconstructed per row for supported strips; uncompressed predicted strips and compressed strips are limited to 32 MiB expanded, and other predictor values are rejected. WPF predictor behavior, other compression and TIFF layouts remain unsupported or unverified; RGBA with associated alpha (extra samples value 1) decodes as Pbgra32 with the stored premultiplied samples (awaiting verification on Windows). The indexed TIFF path requires a 16-bit color map sized to its index depth and reduces components to eight bits. LibTIFF-generated 1-, 2-, 4- and 8-bit LZW fixtures, both byte orders for 8-bit and multi-strip 4-bit PackBits and uncompressed fixtures pass on Fedora 45; packed indices support both fill orders and require no predictor; low-order 1- and 2-bit LZW and 4-bit raw, LZW, PackBits and Deflate fixtures pass on Fedora 45, while other color-map quantization and WPF runtime behavior remain unverified. The showcase demonstrates deferred PNG decoding, indexed, packed-indexed and low-order-fill TIFF decoding and grayscale TIFF decoding with and without alpha, planar grayscale, RGB and RGBA decoding, PackBits grayscale, RGBA and planar RGB images, Adobe and legacy Deflate images, LZW grayscale and RGBA images, horizontal prediction and TIFF metadata editing; Fedora tests and the gallery smoke test pass, and the Windows WPF showcase cross-builds without a Windows runtime check. GIF decoders expose container metadata (logical screen, repeated application and comment extensions) read from the encoded bytes, and JPEG, PNG, TIFF and GIF decoders create in-place metadata writers on writable seekable streams (docs/bitmap-metadata-queries.md, docs/bitmap-decoder-options.md). The decoder-level `ColorContexts` and `Thumbnail` are null for every built-in format (the profile belongs to the frame, as in the WIC "Creating a Bitmap Decoder" table), `Preview` is null except for WMP, where it throws NotSupportedException, `Palette` is null except for GIF, `Metadata` is null for JPEG and TIFF (GIF is the only built-in format with container metadata), and a container whose codec is not known raises NotSupportedException; the built-in codec information gives the MIME types of the formats (awaiting verification: decoder-level null results and MIME types against WIC on Windows; tested on Linux only); frames are converted through their embedded profile unless the options carry IgnoreColorProfile or the cache option is None, and such a frame is marked colour corrected (docs/bitmap-decoder-options.md); empty, truncated, unknown and closed-stream data give NotSupportedException (WINCODEC_ERR_COMPONENTNOTFOUND), FileFormatException and ObjectDisposedException, and failures of the host that carry a WINCODEC_ERR_* HRESULT are mapped as HRESULT.Check does; the codec information of the built-in decoders lists the extensions of WPF (awaiting verification: the HRESULT table and the codec information values are from the documented meaning of the codes, because HRESULT.cs is not in the WPF sources used here, and were not compared with Windows). Still incomplete: WMP decoding, preview and palette (no JPEG XR specification), format-specific decoders, URI schemes, WIC codec information beyond the built-in values, HTTP cache and additional delayed-download behavior, and other compression)
- `System.Windows.Media.Imaging.BitmapFrame` (class) - 0 members (partial: source and decoded frame factories are available; decoded JPEG, TIFF, PNG and GIF frames return read-only metadata and create in-place writers, and decoded JPEG, PNG and TIFF frames expose the embedded ICC profile as ColorContexts (JPEG APP2 segments, PNG iCCP, TIFF tag 34675; unaffected by IgnoreColorProfile, as in WPF). The showcase reads an embedded PNG profile with IgnoreColorProfile; its Fedora 45 gallery smoke test verifies the profile bytes and rendered frame, and the Windows WPF showcase cross-builds. The frame a caller obtained during an HTTP download exposes the metadata and color contexts of the downloaded file once the download completes. Metadata read, write and encoder embedding are implemented for those containers, unverified on Windows; decoded frames are converted through the embedded profile as in WPF unless IgnoreColorProfile is set or the cache option is None (managed ICC pipeline: the last bit may differ from WIC; awaiting verification on Windows); a CachedBitmap of a decoded frame does not convert it twice; frames created over WriteableBitmap, RenderTargetBitmap and CachedBitmap follow the source, report the given thumbnail and color contexts, no decoder, no in-place writer and no metadata, and copy the color-corrected flag of a frame source (awaiting verification: tested on Linux only); other WPF decoding cases remain incomplete)
- `System.Windows.Media.Imaging.BitmapImage` (class) - 0 members (partial: `DecodeFailed` is raised for damaged data of a known format; the embedded colour profile (JPEG, PNG, TIFF) converts the pixels to the profile of the rendering format as FinalizeCreation does, skipped by `IgnoreColorProfile` (managed pipeline; awaiting verification against WIC on Windows); for PNG, JPEG and BMP with an intact header `OnDemand`, `Default` and `None` read only the header at `EndInit` (size, format, PNG and BMP resolution, `IsDownloading` without decoding; `Freeze` does not decode), keep a stream that is writable or longer than 1 MiB, and a file longer than 1 MiB, open until the first pixel read (a closed stream raises ObjectDisposedException then), raise `DecodeFailed` for damaged pixels at the first read, `OnLoad` decodes at `EndInit` and releases the stream, and `None` decodes again for every request without keeping a decoded copy or using the image cache (awaiting verification: tested on Linux only; GIF (size of the first image descriptor, resolution from the aspect byte, Indexed8), TIFF (first directory, resolution in inches or centimeters, Bgra32 or Pbgra32), single-entry ICO and the JPEG JFIF and EXIF resolution are read from the header; WMP, unknown containers and damaged headers decode at `EndInit`, and an icon with several entries is header-read at `EndInit` through the additive public interface `IImageFrameHeaderDecoder.TryReadFirstFrameSize`, implemented by `SkiaImageDecoder` (a host without the interface, or one that declines, still decodes at `EndInit`; awaiting verification: first-frame size of multi-entry icons against WPF on Windows; tested on Linux only); `DelayCreation` reads only the header for the size, resolution and format and decodes the pixels at the first pixel read, except for HTTP sources and the cache option OnLoad (awaiting verification: run on Linux only)); `GetEncodedBytes` has no WPF counterpart; `UriCachePolicy` is sent to HTTP downloads as cache directives (`CacheOnly` fails the download, RPF keeps no download cache); images from local file, resource and package URIs share their decoded data through a weak process image cache keyed by URI and `IgnoreImageCache` bypasses it; `Format`, `Palette` and `CopyPixels` take the closest rendering format of the native format read from the header of PNG, JPEG and BMP data (gray 1/2/4/8, indexed with the file palette, Bgr555/565 stay; gray 16, 24-bit, 48-bit and CMYK give Bgr32, Rgba64 gives Pbgra32; awaiting verification: tested on Linux only; `PreservePixelFormat` keeps the native format of PNG, JPEG, BMP, GIF, TIFF and icon data for every cache option; formats of other containers follow the host snapshot); empty, unknown, truncated and closed-stream input throw the exceptions of the WIC codes; HTTP downloads use the web settings of DocumentReference)
- `System.Windows.Media.Imaging.BitmapMetadata` (class) - 0 members (partial: the public shape, known format construction, mutable GIF graphics-control, image-descriptor, logical-screen, comment and application fields, cloning, freezing and validation are implemented. Decoder metadata for JPEG (APP0 JFIF fields, APP1 EXIF/GPS/interop/thumbnail IFDs, XMP, APP13 IPTC, resolution info and other image resources, COM, quantization tables), TIFF (IFD chain, thumbnail sub-IFD of tag 330, XMP, IPTC as bytes or LONG values, Photoshop resources), PNG (tEXt including the Keyword item, one iTXt block per chunk with compressed text, zTXt, pHYs, sPLT, iCCP, gAMA, cHRM, sRGB, tIME, bKGD, hIST, XMP) and GIF (logical screen, repeated application and comment extensions, plain text, graphics control, image descriptor) answers WIC query paths with the item names and value types of the "Native Image Format Metadata Queries" documentation (index prefix and star indexes, block aliases, the IPTC-NAA application record names with their dataset types, implied XMP arrays), with nested blocks, enumeration, Format/Location, IsFixedSize (true for TIFF decoder frames and TIFF encoders as in WPF) and read-only/frozen state; storing a BitmapMetadata of another thread throws as in WPF; mutable JPEG, TIFF, PNG and nested-format metadata accept SetQuery, RemoveQuery and the policy setters, and encoders embed the result (JPEG /app0 and /app13/irb resources, TIFF Photoshop resources of tag 34377, IPTC, PNG zTXt, pHYs, sPLT, GIF plain text). The photo policies read, write and remove through the ordered path lists of the "Photo Metadata Policies" property pages (JPEG and TIFF for every policy, PNG for the capture date only). Implemented in this batch: PNG hIST writing (palette images with a PLTE chunk, one frequency per palette entry), the TIFF thumbnail sub-IFD (tag 330, own strips and tags), PaddingSchema:Padding on IFD, EXIF, GPS and XMP blocks. JPEG quantization tables set as /luminance/TableEntry and /chrominance/TableEntry (64 bytes in zigzag order, values 1 to 255) are written by JpegBitmapEncoder, and a table of another length or with a zero entry makes Save throw ArgumentException (not compared with WIC; awaiting verification on Windows). The TIFF frame thumbnail (the first sub-IFD of tag 330 with strip offsets and width) is read by `TiffFrameDecoder.DecodeThumbnail` through `IImageFrameThumbnailDecoder`, and JPEG EXIF thumbnails work through the host (awaiting verification: the choice of the thumbnail directory is inferred from the WIC query `/ifd/thumb` and has not been compared with WIC on Windows; tested on Linux only); unconfirmed against native WIC: the IPTC names beyond the seven the policy pages use, the item names of zTXt, pHYs, sPLT and GIF plain text (chosen by RPF; not in the WIC tables), what native WIC returns for a policy that the pages do not list for a container, the rational numerator position and the meaning of the GIF color resolution and table size fields; Windows and macOS unverified) (awaiting verification: code complete for Windows, Linux and macOS, run only on Linux)
- `System.Windows.Media.Imaging.CachedBitmap` (class) - 0 members (partial: initialized sources are cached as tested snapshots with clone, freeze and dispatcher behaviour. Without `PreservePixelFormat` a format the renderer cannot use is converted to `Pbgra32` (formats with alpha) or `Bgr32`, as WPF's GetClosestDUCEFormat does; with it every pixel format is kept. `BitmapCacheOption.None` returns the source as it is, as WPF does (no format or colour conversion), and for an unfrozen source it follows the later changes of that source (weak Changed subscription, snapshot refreshed on the next read from the thread of the source; clones follow, frozen copies are snapshots; awaiting verification on Windows); any other option converts a BitmapFrame that its decoder did not colour correct through its first colour context unless `IgnoreColorProfile` is set (awaiting verification on Windows); `IgnoreImageCache` has no effect because CachedBitmap has no image cache; conversion results are from the formulas in docs/bitmap-pixel-formats.md and were not compared with WIC on Windows; download lifecycle of mutable sources and Windows RPF execution remain unverified)
- `System.Windows.Media.Imaging.ColorConvertedBitmap` (class) - 0 members (awaiting verification: profile conversion for the pixel formats and profile classes of docs/icc-color-conversion.md, now including the packed Bgr555, Bgr565 and Bgr101010 destinations that the IWICColorTransform::Initialize page lists as supported (16-bit intermediate, round to nearest, not confirmed against WIC). RPF also accepts Rgb48, Gray32Float, Rgb128Float, Rgba128Float and Prgba128Float, which that page does not list; what WIC does with them, the sRGB handling of float samples around a profile, the exception and check order for the profile classes the managed reader rejects (link, abst, nmcl; malformed profiles raise FormatException) and results against the Windows colour system are unverified. Packed gray and indexed destinations throw NotSupportedException. Ran on Linux only; the Windows system colour manager path and macOS are not run.)
- `System.Windows.Media.Imaging.FormatConvertedBitmap` (class) - 0 members (awaiting verification: conversion between all 25 pixel formats, dithering of packed gray and indexed destinations, the exact-colour or median cut palette and BitmapPalette(BitmapSource, int) are implemented and ran on Linux only. Not byte-identical to WIC, and no source on a machine without Windows confirms them: the median cut box choice, split point, ordering and centroid rounding; the rounding of Bgr555, Bgr565, Bgr101010, Cmyk32 and Gray16 from colour, of the float formats and of Prgba64 destinations; Cmyk32 to BGRA rounding versus truncation; whether WIC error-diffuses Bgr555 and Bgr565 destinations. The rules and their sources (documented, Wine, measured, unconfirmed) are in docs/bitmap-pixel-formats.md. Needs a Windows WPF capture over a pixel corpus; macOS not run.)
- `System.Windows.Media.Imaging.InPlaceBitmapMetadataWriter` (class) - 0 members (partial: JPEG, PNG, TIFF and GIF images opened on a writable, seekable stream with a cache option other than OnLoad yield a working writer whose TrySave rewrites existing data in place when the new encoding fits and returns false otherwise: JPEG EXIF, XMP, IPTC, the JFIF segment (/app0), the Photoshop image resources and comment segments; PNG tEXt text, the n-th iTXt and zTXt block (fields rebuilt, compressed text deflated again), sPLT, iCCP (the profile is deflated again), XMP and fixed chunks including pHYs with recomputed CRCs (shorter data is followed by a private padding chunk); TIFF directory entries of the frame, its EXIF/GPS/interoperability directories, XMP and IPTC packets in both byte orders; GIF graphics control fields, image position, the logical screen size, color resolution, sort flag, background color index and pixel aspect ratio, the first comment and application extensions (shorter data is followed by skipped filler extensions). Adding an entry works when the JPEG EXIF segment or the TIFF directory has padding (PaddingSchema:Padding, tag 0xEA1C) and returns false otherwise, adding a block that has no segment returns false, a gap that no padding can fill makes PNG (one to eleven bytes) and GIF (one, two or four bytes) saves return false, GIF global color table flag and size and image color table fields are rejected because they fix the file layout, a changed JPEG quantization table and a removed JFIF block return false (the tables are encoder options in WIC), GIF plain text extensions are rewritten like comments, BMP, ICO and WMP throw NotSupportedException (WMP has no metadata reader or container writer), and Windows runtime behavior is unverified) (awaiting verification: code complete for Windows, Linux and macOS, run only on Linux)
- `System.Windows.Media.Imaging.LateBoundBitmapDecoder` (class) - 0 members (partial: HTTP downloads expose tested mutable placeholder frames and decoded GIF frames; the frame a caller requested during the download keeps its identity and exposes the metadata and color contexts of the downloaded file when the download completes, and `Decoder` gives the inner decoder after completion (awaiting verification: tested on Linux only); HTTPS, response caching, CacheOnly and cache-option cases of deferred decoding remain incomplete or unverified; HTTP downloads use the web settings of DocumentReference (WinINet cookies, urlmon user agent and zone-gated default credentials on Windows; awaiting verification: compiled, not run); the codec information of the built-in decoders, non-seekable streams and the failure exceptions of the WIC codes follow BitmapDecoder; broader failure cases remain incomplete or unverified)
- `System.Windows.Media.Imaging.WmpBitmapEncoder` (class) - 0 members (partial: the encoder options validate as in WPF; `Save` throws `NotSupportedException` because there is no JPEG XR encoder)

### System.Windows.Media.Media3D

`Visual3D` ancestry queries cover self, tested 3D-to-2D parent chains, argument validation and dispatcher access. Tested 3D-to-3D ancestor and descendant transforms are frozen snapshots, with a null descendant transform for a singular inverse. Windows RPF execution remains unverified.

Tested `Matrix3D` projective point transforms use homogeneous division, including zero and negative W, and the array overloads accept null. Tested identity caching, rematerialization, formatting, inversion and multiplication preserve WPF distinguished-identity behavior. `Transform3D.TryTransform` supports the tested projective cases; Windows RPF execution remains unverified.

The tested `Viewport3DVisual.Viewport` property defaults to `Rect.Empty` and accepts nonfinite values; RPF avoids rendering or hit testing undrawable rectangles. The visual and control have separate frozen default cameras, and tested control camera bindings retain their inheritance context. `Viewport3DVisual.Offset` supports tested parent-space placement and nonfinite descendant-bounds normalization. Tested opacity values retain their raw value while composition clamps to the visible range and hit testing remains independent. `Viewport3DVisual.Clip` supports tested local bounds, point-hit exclusion and Skia composition, including mutable and empty clips; tested geometry queries prune against projected 3D bounds before the viewport filter and throw when traversal reaches the viewport itself. Tested 2D point and geometry hit-test filters continue traversal for unrecognized values, and tested empty or finite rectangle-only trees of exact built-in drawing and container visuals are pruned at the root before filters when their bounds miss. For tested initially empty built-in trees, bounds precomputation observes resource checks, invalidation, reentrancy and drawing-publication order. Tested finite rectangle trees preserve WPF nonfinite child-bound arithmetic for finite point and geometry queries, while empty children ignore their offsets. Tested frozen rectangular child clips and frozen child matrix transforms contribute to root bounds in WPF clip, transform and offset order, including matrix classification-dependent rounding; root clips, mutable resources and unsupported visual transforms retain the general fallback. Tested point queries use per-visual cached bounds in recognized rectangle trees, including nested refreshes; mixed or derived trees and callback-sensitive unknown snapshots retain fallback behavior. Tested identity-transformed, unrounded rectangle query geometries retain constructor-time bounds, including nonfinite values. Descendant filtering is tested for identity-transformed, unrounded rectangle queries whose captured path bounds have positive finite area and float-representable edges, in recognized rectangle trees with an unclipped, untransformed root; clips are live and per-visual cached bounds are refreshed by nested tests. For tested descendant queries, the original path is transformed once by the cumulative placement for live clip and drawing checks, including nested cancellation. The new native WPF cases are source-derived only, and Windows RPF execution remains unverified. Tested live descendant placements preserve raw nonfinite bounds comparisons, including callback-induced infinite offsets and finite transform overflow. Callback observation of the caller query, other extreme-transform geometry classification, mixed or derived trees, general geometry, and root clip or transform fallback remain incomplete. Tested Freezable freezing publishes children before owner notifications and follows WPF change-handler ordering, failure and reentry behavior. RPF bounds recursive checking to 64 levels and retains quiet publication for its getter-backed fallback extension. Foreign feasibility checks use an immutable snapshot and conservatively require owner access for reference-typed properties, including boxed scalars and frozen children. Current or coerced value modifiers, specialized collection paths and other freeze callbacks remain incomplete or unverified. Other nonfinite query geometry and input bounds, geometry boundary-hit classification and some affine nonfinite bounds remain incomplete or unverified. Protected `VisualClip` and `VisualTreeHelper.GetClip` expose the tested retained visual clip; `UIElement` publishes tested explicit, axis-aligned layout and combined clips on successful arrange. Layout transforms, DPI rounding, RTL mirroring, other size-notification cases and AdornerLayer clipping remain incomplete or unverified.

Tested viewport opacity masks compose with viewport opacity and local clips, and relative gradients use projected mesh bounds before clipping. The retained mask is exposed through protected `VisualOpacityMask` and `VisualTreeHelper.GetOpacityMask`, including tested brush mutation and dispatcher access. Detached visual-brush and bitmap-cache target graphs do not automatically observe visual invalidation. Mask sizing for invalid cameras and drawing-context masks around the RPF `DrawVisual` extension remains incomplete; Windows RPF execution remains unverified.

- `System.Windows.Media.Media3D.GeneralTransform3DTo2D` (class) - 0 members (partial: point projection, depth-clipped bounds, frozen snapshots and ordinary 3D-to-2D ancestor transforms are covered for tested cameras, including the default camera and `Viewport3DVisual.Transform`; 2D visuals shown by `Viewport2DVisual3D` map in both directions through the surface for `Visual.TransformToAncestor`, `TransformToDescendant`, `TransformToVisual`, `TranslatePoint`, `PointToScreen` and `PointFromScreen`, and `Visual.TransformToAncestor(Visual3D)` returns a `GeneralTransform2DTo3D` that ends in the coordinates of the 3D ancestor; Windows RPF execution and a WPF comparison of the mapped points remain unverified)

### System.Windows.Media.TextFormatting
- `System.Windows.Media.TextFormatting.IndexedGlyphRun` (class) - 0 members (partial: the internal constructor and three read-only properties match tested WPF value and reference behavior and `TextLine.GetIndexedGlyphRuns` produces instances for shaped text segments with a glyph typeface, at the origin (0, 0) on a line that WPF formats as a `SimpleTextLine` and at their place on every other line (the check of `Typeface.CheckFastPathNominalGlyphs` is followed: a glyph in the face for every character and the typography of the face read from its GSUB and GPOS tables by a port of the managed `FontFaceLayoutInfo.ComputeTypographyAvailabilities` and `LayoutEngine.GetComplexLanguageList` (required features ccmp, rlig, liga, clig, calt, kern, mark, mkmk and locl over the fast text glyphs; major and other language localized forms; ideograph features; malformed tables leave no typography); the character classification of the native table is inferred from the managed fast text ranges (see docs/text-formatter-lines.md); awaiting verification: run only on Linux, not compared with WPF output), split where text effects start or end; text of a marker or of a collapsing symbol is not listed; the nominal glyph check is decided once per line and looks each ASCII character up once per text, and the first call on a 10-character line is 4 to 7 percent above the cost before the feature (Linux); Windows RPF execution remains unverified)
- `System.Windows.Media.TextFormatting.TextFormatter` (class) - 0 members (partial: the public abstract contract and factory are present and `FormatLine` formats real lines of text: runs from `TextSource` through the `TextRunCache` storage (`TextCharacters`, `TextEndOfLine`, `TextEndOfParagraph`, `TextEndOfSegment`, `TextHidden`, `TextModifier` with directional embedding, `TextEmbeddedObject`), `Wrap`, `WrapWithOverflow` and `NoWrap` line breaking with the pair rules LB4 to LB31 of UAX 14 (Unicode 15.1, with LB15a, LB15b, LB19, the numeric tailoring of Example 7 for LB25 and all four forms of LB28a; LB19a is Unicode 16) over class and property tables that are generated from the Unicode 15.1.0 data files (LineBreak.txt, EastAsianWidth.txt, emoji-data.txt, DerivedGeneralCategory.txt) and pass all 10,274 lines of LineBreakTest.txt on Linux (not compared with the native line services, which are not in the sources), dictionary breaking of Thai, Lao, Khmer and Myanmar through the internal `IComplexScriptBreaker` (Uniscribe on Windows, `CFStringTokenizer` on macOS, libicuuc on Linux, cluster boundaries as the fallback; awaiting verification: only the Linux breaker was run) and emergency breaks on cluster boundaries, tabs and tab stops (leader characters are drawn over the tab, aligned from its start, which was not compared with native output), `Indent` (applied to every formatted line as WPF does) and `ParagraphIndent`, `LineHeight`, left, right, center and justify alignment (justification widens spaces only, which is all that WPF asks of the line services: `lskjFullInterWord`, never the East Asian compression `lsbrjBreakWithCompJustify` and never kashida insertion), bidirectional reordering with right-to-left paragraphs measured in the direction of the flow as in WPF (alignments do not swap), all eight baseline alignments positioned as `TextStore.AdjustRunsVerticalOffset` does, `TextEffects` (clip, transform, foreground), `NumberSubstitution` and `TypographyProperties` passed to the shaper as digits and OpenType features, text markers on the first line of a paragraph, collapsing through `TextLine.Collapse` and `FormatMinMaxParagraphWidth` for general content (every line of the paragraph: the widest unbreakable unit of any line and the widest line, both including the text start), and Ideal and Display metrics; `FontHintingEmSize` is carried and read by nothing, as in WPF; shaping uses the registered `ITextGlyphProvider` (real glyphs and font fallback), else the managed shaper over the font file of the typeface (a character the typeface lacks takes the installed face of the Global User Interface composite font fallback, in a run of its own), with faces of font collections named by the provider's face index (`ShapedTextRun.FaceIndex`), else the registered measurer (a line without glyph runs). Terminator-only lines keep their earlier behavior. Run kinds other than those listed are hidden text, hidden runs of any length belong to the line whole and do not count towards the 9600 characters of text a line takes, as in WPF, and the marker ends at its `Offset` with the text at the first tab stop after it (`Indent` being a stop); hyphenation goes through the internal `TextLexicalService` of the paragraph properties with Liang patterns that the application registers in `RPF.Text.HyphenationPatterns` (an RPF addition; no patterns ship with RPF; words inside one text segment of 7 to 80 letters), and total-fit breaking (Knuth and Plass, not the native demerits) through the internal `CreateParagraphCache` and `RecreateLine`; not reproduced from line services: the native minimum-width algorithm of `FormatMinMaxParagraphWidth` (an interpretation of the sources that could not be compared with native output) and, in total-fit paragraphs, the emergency expansion between the letters of a left-to-right run that the native full mixed justification allows; see docs/text-formatter-lines.md. Windows and macOS execution remain unverified)
- `System.Windows.Media.TextFormatting.TextLine` (class) - 0 members (partial: the public abstract contract, protected constructors and tested default scale and truncation behavior support consumer-defined lines, and formatter-produced lines of text implement every member: metrics in Ideal and Display mode, cluster-aware hit testing and caret navigation, `GetTextBounds` with several bounds across direction changes and `TextRunBounds`, `GetTextRunSpans`, `GetIndexedGlyphRuns` (one glyph run for each face when characters take fallback faces), `GetTextLineBreak`, `Collapse` with `TextTrailingCharacterEllipsis`, `TextTrailingWordEllipsis` and custom `TextCollapsingProperties` (the symbol is formatted with the formatter, the collapsed range is reported by `GetTextCollapsedRanges`, `HasCollapsed` is true, and metrics, hit testing, caret navigation, bounds and drawing treat the symbol as one caret stop at the end of the line; the `TextHeight` and `TextBaseline` of a collapsed line are zero as in WPF; a line of a paragraph that is `AlwaysCollapsible`, or has a tab stop with a leader and is not a simple line, collapses when it is wider than the collapsing width although it did not overflow, as `FullTextLine` does with its kept state; awaiting verification: run only on Linux), markers (skipped by hit testing, `MarkerBaseline` and `MarkerHeight` equal `Baseline` and `Height`), and `Draw` with run backgrounds, glyph runs inside text effects, text decorations, embedded objects, the marker, the collapsing symbol and `InvertAxes`; `DependentLength` is the length of the next cluster for a line that ends at a break opportunity, the rest of the word for a hyphenated line and zero otherwise, which is the formatter's own definition and was not compared with native values; Windows and macOS execution remain unverified)
- `System.Windows.Media.TextFormatting.TextLineBreak` (class) - 0 members (partial: instances carry the modifier scopes that are open where a formatted line ends and `FormatLine` restores them on the next line; a collapsed line returns null; cloning and disposal are tested; native formatter break records, which in WPF also carry line services state, do not exist because the formatter does not use line services; a line without an open modifier scope returns null; Windows and macOS execution remain unverified)
- `System.Windows.Media.TextFormatting.TextRunCache` (class) - 0 members (partial: the public constructor, span caching of the runs a formatter fetches for general content, `Change`, which drops the cached runs from the changed run on as WPF does, and `Invalidate` are implemented and tested with line formatting on Linux; Windows and macOS execution remains unverified)

## WindowsBase.dll

Missing types: 7. Missing members (including on missing types): 0.

`Point`, `Vector`, `Size`, `Rect` and `Matrix` now carry WPF's serializable metadata. Five focused cases, five showcase math tests and the Weston showcase smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime, visual comparison and serialized-format compatibility remain unverified.

`Rect.Inflate` now returns `Rect.Empty` when either resulting dimension is NaN, following the [published WPF implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Rect.cs). Eleven rectangle contract tests, five showcase math tests and the Weston showcase smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime and visual comparison remain pending.

`Rect.Transform` now uses the retained matrix classification and corner arithmetic from [WPF's `MatrixUtil.TransformRect`](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/MatrixUtil.cs), including general-path nonfinite inputs and reflected zero-width bounds. Thirteen matrix, eleven rectangle and five mutable geometry tests, five showcase math tests and the Weston smoke test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows runtime and visual comparison remain pending.

The full WindowsBase `net10.0` suite passed 2,840 of 2,840 tests without skips on Fedora 45 under headless Weston on 19 November 2026, from a fresh source build. This does not establish Windows runtime coverage of the latest rectangle changes or complete WPF parity.

Generic weak-event registration preserves public event metadata for name-based lookup under trimming. A focused Native AOT fixture covers direct and inherited event subscription and removal on Windows and Fedora with the existing 10.0.13 runtime ownership input; broader event delegate, WPF 11 and full WindowsBase AOT behavior remain unverified.

### System.IO.Packaging
- `System.IO.Packaging.EncryptedPackageEnvelope` (class) - 0 members (awaiting verification: the four `Create` and `CreateFromPackage` overloads write the data spaces, the publish license record and the encrypted package stream, and `GetPackage` decrypts through `RightsManagementInformation.CryptoProvider`; these paths run against an in-memory fake client on Linux and against `msdrm.dll` on Windows through `MsDrmClient` (awaiting verification: Windows msdrm run, macOS compile); off Windows, or without `msdrm.dll`, the members that need the service throw `PlatformNotSupportedException` (see [rights management](rights-management.md)); detection and file/stream opening inspect the compound-file marker and data-space metadata; opened envelopes expose storage, access, package properties, rights metadata, package access, flush, close and disposal. Tested package properties preserve opaque OLE metadata and support string writes to the explicitly admitted code-page identifiers on the ACP1252 path, including tested Windows-origin sets and selected alternate origin headers; timestamp changes and deletions also work in existing sets with other valid code pages. Code-page 1200 strings that need best-fit conversion are converted through `WideCharToMultiByte` on Windows (awaiting verification: Windows run) and through the code page tables of the runtime on Linux and macOS (best-fit mapping from the Windows tables, not compared with Windows); a character with no best fit, a surrogate and malformed Unicode values still throw `NotSupportedException` (the error the system reports is not known). The ANSI conversion uses the system ANSI code page on Windows instead of only 1252 (awaiting verification: Windows run on other code pages). A property stream that would pass 16 MiB by appending is rewritten compactly. Tested same-size string and timestamp updates preserve opaque bytes without growing the property stream. Mapped stream transform options and lazy access to unrelated directories have focused Windows WPF oracle and Linux RPF tests; Windows RPF execution remains unverified. Tested package access reports missing-marker and unavailable-transform errors. Deferred access and exception parity for malformed unrelated payloads, dirty stream handling (a container writes only when changes are pending) and file-share replacement (the new image is written beside the file and renamed over it, the share held across the rename on Linux and macOS) are written (awaiting verification: Windows msdrm.dll run, file-share semantics on Windows, macOS compile; tested on Linux only; see [rights management](rights-management.md)))
- `System.IO.Packaging.RightsManagementInformation` (class) - 0 members (partial: `LoadPublishLicense`, `SavePublishLicense`, `LoadUseLicense`, `SaveUseLicense`, `DeleteUseLicense` and `GetEmbeddedUseLicenses` read and write the upstream byte layout and are tested on Linux against the fake client (awaiting verification: files written by Windows WPF, Windows msdrm run, macOS compile))

### System.Security.RightsManagement

The types of this namespace follow WPF through the internal `IRightsManagementClient`; the Windows client (`MsDrmClient`) calls `msdrm.dll`. Off Windows, or without `msdrm.dll`, the members that need the service throw `PlatformNotSupportedException` naming Windows. See [rights management](rights-management.md).

- `System.Security.RightsManagement.CryptoProvider` (class) - 0 members (awaiting verification: Windows msdrm run; `Encrypt`, `Decrypt`, `BlockSize`, `CanMergeBlocks` and `BoundGrants`)
- `System.Security.RightsManagement.PublishLicense` (class) - 0 members (awaiting verification: Windows msdrm run; parsing, `AcquireUseLicense`, `AcquireUseLicenseNoUI` and `DecryptUnsignedPublishLicense`)
- `System.Security.RightsManagement.SecureEnvironment` (class) - 0 members (awaiting verification: Windows msdrm run; `Create`, `IsUserActivated`, `RemoveActivatedUser` and `GetActivatedUsers`)
- `System.Security.RightsManagement.UnsignedPublishLicense` (class) - 0 members (awaiting verification: Windows msdrm run; `Sign`, the template constructor and `ToString`)
- `System.Security.RightsManagement.UseLicense` (class) - 0 members (awaiting verification: Windows msdrm run; parsing and `Bind`)

## System.Xaml.dll

Missing types: 0. Missing members (including on missing types): 0.



## UIAutomationTypes.dll

Missing types: 1. Missing members (including on missing types): 0.

Identifier numeric values and programmatic names follow the UI Automation identifier tables and WPF's `Class.Field` naming. They were written without access to a Windows host; compare them with WPF on Windows before removing the entry below.

`AutomationIdentifier` now uses reference identity for equality and hashing, and its comparison subtracts identity hashes and rejects null, as in [WPF source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/AutomationIdentifier.cs). Twenty-three identifier tests and the 63-row showcase smoke passed on Fedora 45. The Windows showcase and oracle cross-built; Windows runtime execution remains unverified.

- `System.Windows.Automation.ControlType` (class) - 0 members (partial: the thirty-nine control types, lookup, localized descriptions and required and never-supported pattern sets are available. Published [WPF 10 source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/ControlType.cs) specifies empty required-property lists for the built-in types and no required pattern for `ScrollBar`; RPF now returns an independent property array on each call and matches that scroll-bar pattern list. Seven identifier tests and the 59-row showcase smoke test passed on Fedora 45, and the Windows showcase and oracle cross-built. Control-type descriptions now use the 13 published WPF translation sets and follow the current UI culture, with English fallback. All 39 resource keys and each translation set were checked against WPF source; 22 identifier tests and the 61-row showcase smoke passed on Fedora 45. Other pattern sets, Windows runtime behavior and deployed satellite-resource variations remain unverified)

## UIAutomationProvider.dll

Missing types: 1. Missing members (including on missing types): 0.

- `System.Windows.Automation.Provider.AutomationInteropProvider` (class) - 0 members (partial, awaiting verification: the Windows bridge now also wraps the Text pattern (`ITextProvider`, `ITextProvider2`, with the ranges as `ITextRangeProvider` and `ITextRangeProvider2`, mixed and not-supported attribute values through the reserved UI Automation objects) and the Dock, MultipleView, VirtualizedItem, ItemContainer and SynchronizedInput patterns, answers `IRawElementProviderHwndOverride` for providers that implement it, raises `ActiveTextPositionChanged` through `UiaRaiseActiveTextPositionChangedEvent` (resolved by name, dropped when the export is missing), passes the `VARIANT` by value correctly on x86 (16 inline bytes) and on x64 and ARM64 (pointer to a copy), and runs every provider call on the dispatcher of its own window instead of the dispatcher captured at `Install`. Verified on Linux only, with function-table tests against a replaced UI Automation core (net11.0: UiaPatternTests 10, UiaElementTests 12, UiaBridgeTests 13, UiaTextTests 11 passed; the Platform.Windows.Tests project does not build on net10.0 because of `WindowsRoundingRegionTests`, which this change does not touch). `NativeWindowHandle` is answered null by the peers, which is what WPF does for element peers, so it is not an open item. Done on top of that (all of it compiled for Windows and tested on Linux against replaced UI Automation services): the patterns of native providers reach managed code through `UiaNativeProvider.GetPatternProvider` for invoke, toggle, value, range value, expand collapse, selection, selection item, scroll, scroll item, virtualized item, grid, grid item, table, table item, window, transform, dock, multiple view and synchronized input (one class per pattern over `UiaNativePattern`; the table and table item wrappers reach the grid members through the grid interface of the same object and raise `NotSupportedException` when it has none; failures become the managed exceptions, and any other failure an `InvalidOperationException` that carries the code in `HResult`); advised events filter events (`AutomationInteropProvider.IsEventAdvised` and `IAutomationInteropCore.IsEventAdvised` ask the core which event ids have a listener, `AutomationPeer.ListenerExists` and `AutomationPeerObservers.HasListener` use it, and a core that cannot tell advises everything); `UiaRaiseTextEditTextChangedEvent` is reached through `AutomationInteropCore.RaiseTextEditTextChangedEvent` (resolved by name, E_NOTIMPL when missing); the additive interfaces `ITextCaretProvider`, `ITextAnnotationProvider` and `ITextRangeContextMenuProvider` give text providers the caret range, `RangeFromAnnotation` and `ShowContextMenu` (WPF has no managed interface for them, so these are RPF additions with public API entries), and a text provider without `ITextCaretProvider` keeps the caret derived from the selection. Still open: the text and item container patterns of native providers are not wrapped, because their members pass a variant or a native text range by value and there is no managed view of a native text range. Tests: UiaNativePatternTests, UiaTextExtensionTests (Platform.Windows.Tests), AutomationEventFilterTests (UIAutomationClient.Tests). See [windows-uia.md](windows-uia.md). Windows runtime (including x86) and macOS (no UI Automation there) unverified.)

The showcase exposes the separate optional [Linux AT-SPI bridge](linux-atspi.md) through a direct start/stop workspace and an automatic settings watcher. The watcher retries transient startup failures and releases its session even if its loop faults. On Fedora 45, all 64 bridge tests passed under headless Weston, including private-bus reads of the showcase tree, automatic on/off transitions, retry and cancellation during registry attachment. This does not implement the Windows UI Automation native bridge or establish real screen-reader or visual parity.

## UIAutomationClient.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every type and member below is now declared with the WPF 11.0.0 shape: dependency properties, routed events, attached accessors, constructors and automation peers are wired, generated by `tools/MissingApiInventory --skeleton`. Dependency properties still carry default metadata, and members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

The in-process UI Automation client works over the providers of the current process. A shown Window registers the provider of its peer; AutomationElement.RootElement is a synthetic desktop whose children are the shown windows, and FromHandle, FromPoint, FocusedElement and FromLocalProvider resolve elements. Properties come from the providers with the UIA defaults, pattern properties from the pattern interfaces; conditions, FindFirst and FindAll over the raw tree, TreeWalker (raw, control, content and custom views, with Normalize), CacheRequest with cached properties, patterns, children and parents (including the mode None), and Automation.Add and Remove handlers for automation, property, structure and focus events (fed by the events the peers raise, a new focus hook, the button Invoked event and the toggle state change) are implemented and tested against a real window with a button, a check box, a list box, a text box and a slider (48 tests). Limits: only providers of the current process are reachable (no Windows UIA COM, AT-SPI or macOS AX); handlers run on the raising thread; pattern calls are not marshalled across threads, only element-level calls are; window opened and closed events, ClientSettings, and the HeadingLevel property are not implemented; the Dock, ExpandCollapse, Grid, GridItem, MultipleView, Scroll, ScrollItem, SelectionItem, SynchronizedInput, Table, TableItem, Transform, VirtualizedItem, Window and ItemContainer patterns are implemented as wrappers over their provider interfaces but are not listed because no test drives every member against a provider; TextPattern and TextPatternRange are tested with a local provider because no RPF control implements ITextProvider yet; the Linux build was verified (net11.0 and net10.0), Windows and macOS were not built on this host.

All remaining client entries are now tested. Every member of the Dock, ExpandCollapse, Grid, GridItem, Table, TableItem, MultipleView, Scroll, ScrollItem, SelectionItem, SynchronizedInput, Transform, VirtualizedItem, Window and ItemContainer patterns and of their information structs is driven, current and cached, through a local fake provider (16 patterns on one provider); in addition Window and Transform run against a shown Window, SelectionItem, ScrollItem and ItemContainer against a ListBox, ExpandCollapse against an Expander and Scroll against a ScrollViewer. Fixes found on the way: WindowAutomationPeer now supplies the window and transform patterns (an RPF addition, since WPF takes them from the native window proxy), Expander now creates its ExpanderAutomationPeer, and caching the Table or TableItem pattern also caches the grid properties it reports. WindowPattern.WindowOpenedEvent and WindowClosedEvent are raised by Window when shown and just before it is removed from the registry, and Automation.AddAutomationEventHandler applies the WPF scope rules for WindowClosedEvent, with "the element supports the window pattern" standing in for WPF's native window check. ClientSettings.RegisterClientSideProviders stores descriptions that AutomationElement.FromHandle consults, newest first, for a handle no window of the process has; only descriptions without class name and image name can match because RPF knows no native class or image of a handle; RegisterClientSideProviderAssembly only records the assembly name because loading its description table needs reflection. Grid, GridItem, Table and TableItem are not run against a DataGrid, only against the fake provider. Linux verified (net11.0 and net10.0); Windows and macOS not built here.

## ReachFramework.dll

Declared but not yet implemented: 2 types, 15 members.

Every type and member below is now declared with the WPF 11.0.0 shape, generated by `tools/MissingApiInventory --skeleton`. Members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

WPF builds PresentationFramework, ReachFramework and System.Printing as a reference cycle. RPF builds it in two stages. `src/RPF.ReachFramework` builds the first-stage assembly PresentationFramework compiles against; it leaves out `src/RPF.ReachFramework/Framework/` (`XpsSerializerFactory`, the code that writes document objects for the XPS serialization managers, the XPS type converters, `XpsDocument.GetFixedDocumentSequence` and `XpsDocument.CreateXpsDocumentWriter`), which needs PresentationFramework or System.Printing types. The serialization managers themselves are declared in the first stage, so System.Printing can compile against them; there they have no writer and refuse to serialize. `src/RPF.ReachFramework/FirstStage/` holds the parts of partial types that only the first stage builds. `src/RPF.ReachFramework.Full` compiles the same sources with that folder against PresentationFramework and produces the complete assembly with the same identity. The `RPF.ReachFramework` package and the SDK source mode ship the complete assembly, and `tests/RPF.Printing.Tests` runs against it. A project that references PresentationFramework alone runs with the first-stage assembly.

The print system exceptions (`PrintSystemException` and its six derived types) and the three XPS exceptions are implemented. Their messages come from the WPF resource keys. A Win32 error code is described by the operating system on Windows and from a built-in English table of the common print codes elsewhere; other Win32 codes read "Unknown Win32 error". Text that is not a resource key is kept as the message, where WPF fails.

`XpsPackagingPolicy` writes the parts a serializer acquires into an `XpsDocument` and commits each part when its last user releases it. With a `PackageInterleavingOrder` other than `None` it holds committed parts back until the serialization manager signals that the font subsets are complete; that signal arrives with `XpsSerializationManager`.

`XpsSerializationManager` replays every visual of a page into a drawing recorder and writes the recorded commands as fixed page markup. Brush coordinates are converted to page units, a bitmap is written once for a document as a PNG part, and a white or transparent page background is left out, as in WPF. Where WPF fails with a null reference for a null packaging policy, RPF throws `ArgumentNullException` from the constructor. A paginator that never reports a valid page count ends at the first missing page. A glyph run is written as a `Glyphs` element whose entries name only what differs from its text and font. Its font is written as an obfuscated part: the used glyphs when the embedding rights allow a subset, the whole font when they forbid subsetting, and marked restricted for the document when they allow only preview and print. The font subsetting policies decide when a font part is written (after pages, after documents, or once for the sequence) and when an interleaving packaging policy writes its parts. A font whose rights allow no embedding or only bitmaps is drawn as outlines, where WPF draws an image. To keep the run, `DrawingContext.DrawGlyphRun` records it with the outline geometry it draws.

`ColorTypeConverter`, `FontTypeConverter` and `ImageSourceTypeConverter` convert a color to its markup text and a glyph run or a bitmap to the name of its font or image part, through the serialization manager their context provides. They differ from WPF where WPF throws `NotImplementedException`: `ColorTypeConverter.ConvertFrom` parses color text, the other two `ConvertFrom` methods throw `NotSupportedException`, and `GetProperties` is inherited and lists the properties. A value of the wrong type gives `ArgumentException` and a context without a manager gives `XpsSerializationException`, where WPF fails with a cast or null reference. A bitmap is always stored as PNG and shared within a document by reference; WPF keeps the original JPEG, TIFF or HD Photo data and shares by content.

`XpsSerializationManagerAsync` writes one page for each piece of background work of the dispatcher of the thread that created it, and reports the end, a cancellation or a failure through `XpsSerializationCompleted`. It writes what `XpsSerializationManager` writes, so the content that manager leaves out is left out here too. WPF splits the work below the level of a page; RPF's smallest piece is a page.

`XpsSerializerFactory` creates a writer that writes one document, or a batch of visuals, as an XPS package into a stream and closes the package when the write has ended. It names this project as the maker of the serializer, where WPF names Microsoft. The collator of the writer closes the package when its batch ends; in WPF that package is never closed.

- `System.Printing.Interop.PrintTicketConverter` (class) - 7 members (awaiting verification: on Windows the converter calls `prntvpt.dll` (`PTOpenProviderEx`, `PTConvertDevModeToPrintTicket`, `PTConvertPrintTicketToDevMode`, `PTCloseProvider`, `PTReleaseMemory`) as upstream does, so the driver-private part of a DEVMODE round trips, a missing printer throws `PrintQueueException`, and the error texts are those of WPF. On Linux and macOS the settings in the public part of a DEVMODE are converted in managed code, and a DEVMODE or a print ticket starts from the defaults of the CUPS queue (`media-default`, `sides-default`, `print-color-mode-default`, `orientation-requested-default`, `copies-default`) instead of fixed values; the user defaults and the printer defaults differ as in WPF; a printer the print system does not know fails to bind with `PrintQueueException` (HRESULT `0x80070709`, the bind failure text), as the print ticket provider of Windows reports it; when no print system can be asked, the settings convert without defaults. The prntvpt code compiles and is tested through a fake of the native interface on Linux, and has not run on Windows.)
- `System.Windows.Xps.Serialization.XpsSerializationManager` (class) - 8 members (partial: sequences, documents, pages, paginators and visuals are written with their print tickets and progress events, in batch mode too; page content is written as paths, glyphs and canvases with solid, gradient, image and visual brushes; glyph runs and the text of text blocks, labels, text boxes, flow content and `DrawingContext.DrawText` are written as text with obfuscated font parts (see [text in XPS](xps-text.md)); content markup cannot express is written as an image at 150 dpi through the registered visual rasterizer: visuals with an `Effect` with their descendants, `Viewport3D`, video (an RPF addition, WPF writes none) and text of fonts that must not be embedded (see [XPS serialization](xps-serialization.md)); without a registered rasterizer the effect is left out, video and scenes are not written and restricted text is outlines; a bitmap frame decoded from a JPEG, PNG, TIFF or HD Photo file is written with the bytes of the file, other bitmaps as PNG, shared by source file or by pixel hash; `XpsSerializationManagerAsync` works in pieces below a page; the rasterization resolution follows the transforms of the canvases above the content and, inside the content of a visual or drawing brush, the mapping of the brush (viewbox to viewport and brush transform), and the image is cut to the page, except in a brush that repeats its tile; without a rasterizer the effect, scene, video and restricted text results are as designed (WPF always rasterizes them with its own renderer; the vector content and outlines are the exact shapes); open: a frame from an HD Photo file that cannot be read again is written as PNG because RPF has no HD Photo encoder, the output was checked with a test rasterizer and not with the Skia rasterizer, and nothing was compared with WPF-written files or the XPS Viewer on Windows)

## System.Printing.dll

Declared but not yet implemented: 7 types, 248 members.

Every type and member below is now declared with the WPF 11.0.0 shape, generated by `tools/MissingApiInventory --skeleton`. Members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

`XpsDocumentWriter`, `VisualsToXpsDocument` and the six `PrintQueue.CreateXpsDocumentWriter` overloads need PresentationFramework types, so their source sits in `src/RPF.System.Printing/Framework/`. `src/RPF.System.Printing` builds the first-stage assembly without that folder, and `src/RPF.System.Printing.Full` builds the complete assembly with the same identity, in the same way as ReachFramework; `src/RPF.System.Printing/FirstStage/` holds the parts of partial types that only the first stage builds. `PrintDialog` is in PresentationFramework and so compiles against the first stage: it prints through two internal entry points of `PrintQueue`, which the complete assembly implements with an `XpsDocumentWriter` and the first stage refuses with `NotSupportedException`. The window of `ShowDialog` is built in code from RPF controls. It lists the local print queues and the connections of the user, shows the state, the location and the comment of the selected printer, and takes the pages and the copies. Print and Apply return a print ticket for the chosen printer that `MergeAndValidatePrintTicket` made valid, with the copies and the collation of the user; a choice that is not valid keeps the dialog open and says why. The controls carry names for automation. RPF windows do not size themselves to their content yet, so the dialog sets its own size. The five `PrintQueue.CreateXpsDocumentWriter` overloads that take no print queue show this dialog, as in WPF: when the user prints they return a writer for the chosen print queue that supplies the print ticket of the user once, for the sequence or the first document, and hand back the page size, the area the printer can print on and the page choices; when the user cancels they return null and change nothing.

`XpsDocumentWriter` writes one document, page, visual, paginator or XPS file into an `XpsDocument`, at once or in the background, and `VisualsToXpsDocument` writes a batch of visuals as the pages of one document. Both report progress, completion and print ticket requests with the position of each part, as in WPF. `PrintQueue.CreateXpsDocumentWriter(PrintQueue)` creates a writer that prints: every write, batch or background write is one print job whose document is an XPS package, named after `CurrentJobSettings.Description` (or `Xps Document`), started with the print ticket of the write, given up when the write fails, is canceled or `PrintingIsCancelled` is set, and reported through `WritingCancelled`. The notification levels that pass a file on unchanged add it to the queue as a fast-copy job; a writer of a document throws `NotSupportedException` for them, as in WPF. A queue that takes no XPS gets its pages drawn into a PDF document when the rendering host registered a writer for one, as described with the CUPS print system below; without such a writer it gets XPS. Two failures have RPF wording because WPF's resources hold no text for them: a file without a fixed document sequence, and a batch that is ended before anything was written.

The `System.Printing.IndexedProperties` types are implemented for properties that code creates and fills itself: names, typed values with the WPF type filtering, conversions, disposal and `PrintPropertyDictionary`. A property also reports each new value to the print system object that owns it, and tells a value the caller stored (the property is changed and waits for `Commit`) from a value the print system supplied (`IsInitialized`). Where WPF fails with a null reference (a null name, a null value for the enumeration, date and print system object properties, or `SetProperty` for a name the dictionary does not hold), RPF throws `ArgumentNullException` or `ArgumentException`.

`PrintSystemObject` holds the name and the property collection of every print system object: its name property is linked to `Name`, an object created with `LoadUninitialized` has no collection, and disposal releases the collection. `PrintDriver`, `PrintPort`, `PrintProcessor`, `PrintJobSettings` and `PrintDocumentImageableArea` are the values a print queue hands out; like in WPF they belong to the thread that created them and reject calls from another thread with `InvalidOperationException`. RPF compares managed thread identifiers for that instead of creating a dispatcher. `PrintSystemObject.Initialize` creates the property collection of an uninitialized object, where WPF fails with a null reference. The print servers and queues below are written against an internal print system interface (`src/RPF.System.Printing/Spooling/`): a spooler with its servers and queues, which reports refusals with the Win32 error codes WPF puts in its exceptions. One implementation exists so far, a spooler inside the process that starts without queues, keeps installed queues and their settings in memory, and enforces the access a server or queue was opened with (administering needs `AdministrateServer` or `AdministratePrinter`). The implementations for CUPS and for the Windows spooler are written, but neither has been verified against a real print system, which is why these entries stay in the list. The CUPS one is written and connected, but untested against a real server: `src/RPF.System.Printing/Spooling/Ipp/` speaks the Internet Printing Protocol in managed code, so that Linux and macOS need no native library. It lists the printers and the default printer of a CUPS server, reads the attributes, the state and the capabilities of a printer, changes, pauses, resumes, adds and removes printers (which the server allows administrators only), and creates, sends, lists, holds, releases, restarts and cancels jobs with the settings of their print tickets. Its requests travel as HTTP through the socket CUPS creates on the machine (`/run/cups/cups.sock`, or `/private/var/run/cupsd` on macOS) or to the server the `CUPS_SERVER` variable names, and a challenge for peer credentials on the socket is answered with the name of the user. On Linux and macOS this is the print system of a process when such a server is found; else, and on Windows, the print system is the spooler inside the process, which has no print queues. It is tested against a CUPS server inside the test process only, through a TCP port and a Unix domain socket, never against a real one. A CUPS printer takes no XPS. For a queue that takes no XPS, `XpsDocumentWriter` lays its documents out as for XPS and hands the pages to the document writer the rendering host registered in `ImageServices.VisualDocumentWriterFactory`, a service RPF adds to PresentationCore. The Skia host registers a writer that draws the pages into a PDF document with vector shapes and embedded fonts, so text that the XPS writer leaves out is printed. Such a write asks for the same print tickets and reports the same progress as an XPS write, in batches and in the background too. Only the print ticket given to the write reaches the job; a print ticket for a document or a page decides no more than the size of a page that has none. `Write(path)` without notifications draws the pages of the file for such a queue, where WPF fails because the printer cannot take the file as it is. While no writer is registered the queue gets XPS, which CUPS refuses unless it has a filter for it. A CUPS server has none of the Windows print server settings, no per-user connections, no driver and print processor names to set, and no renaming; the print ticket of the user is kept for the process only.

The print system of Windows is written and is the default on Windows, but it has not been run there: it compiles on Linux, and its logic is tested against a spooler inside the test process (`src/RPF.System.Printing/Spooling/WinSpool/`). The calls to `winspool.drv`, GDI and the XPS print API are source-generated P/Invokes behind one interface, and the structures of the spooler are read at offsets the tests check on a 64-bit machine. It lists the printers of this machine, the connections of the user and the printers of another server, keeps the default printer, adds and removes connections, reads and writes the values of a printer and the named settings of a print server, pauses, resumes and purges printers, installs and removes printers, and lists, pauses, resumes, restarts and removes jobs. The capabilities of a printer come from what its driver answers to `DeviceCapabilities` and from the device context of the printer for the margins; the default print ticket comes from the default DEVMODE of the printer, and a new default is written back as a DEVMODE. A print job is an XPS document handed to the XPS print API, which converts it for a printer whose driver takes no XPS; the job is known to the spooler from its start and its document is handed over when the job ends. The pages of a write are drawn into that document by the rendering host when it registered a writer that can make XPS, which the Skia host can on Windows only; otherwise the queue gets the XPS package RPF writes itself. `PrintQueue.IsXpsDevice` tells whether the driver is an XPS driver. The print ticket of the user is kept for the process only, the settings dialog of a printer driver is not shown, and print tickets carry the settings a DEVMODE has a public field for.

Where RPF differs from WPF on purpose in these types: a property the caller changed is not overwritten by a later read, only by `Refresh` (WPF reads a property that was never read before and so loses the change); a setter reads the current value before it compares, so assigning the default value of a type to a setting that was never read is written (WPF ignores it); a committed property counts as supplied by the print system; `PrintServer.DeletePrintQueue` returns false where WPF lets an internal exception escape; disposing a `PrintQueueCollection` from another thread does not throw; null servers, filters and queues fail with `ArgumentNullException` where WPF fails with a null reference; and `PrintTicket` properties notice a ticket changed in place by comparing its markup on `Commit`. `PrintServer.SubSystemVersion` is zero, as in WPF, because no print server setting backs it.

`PrintQueue.GetPrintCapabilities` and `MergeAndValidatePrintTicket` ask the print system, as WPF asks the printer driver. For the spooler inside the process, and for any spooler that describes its printers as features and options, RPF does this in managed code (`src/RPF.System.Printing/Spooling/Schema/`): it writes the print capabilities in the layout WPF writes, copies the settings of the delta ticket over the base ticket, leaves out settings of a wider level than asked for, replaces an option or a copy count the printer does not have and reports that as a resolved conflict, and gives every feature of the printer its default option, so the result is a complete print ticket. A feature the printer does not describe is kept as it is. Display names of features and options are not written. The printers of the spooler inside the process are generic: the common media sizes printed edge to edge (A4 or Letter first, by the region of the user), both orientations, color, duplex, collation, 600 dpi and up to 9999 copies.

Print jobs follow WPF: `PrintQueue.AddJob` starts a job whose document the caller writes to `PrintSystemJobInfo.JobStream`, or copies an XPS file to a queue that takes XPS documents; `PrintQueueStream` hands data to the queue page by page or on close, gives a job up when nothing is left to hand over or printing was canceled, and reports a canceled job with `PrintingCanceledException`. The spooler inside the process prints nothing: an ended job waits in its queue with its document until it is canceled or the queue is purged. Differences from WPF: once a job was given up because it was canceled, closing its stream does not fail a second time; `PrintJobInfoCollection` reads all properties of each job whatever the filter says; a null queue or progress argument fails with `ArgumentNullException`; and reading the stream of an ended job fails with `ObjectDisposedException` where WPF fails with a null reference.

- `System.Printing.LocalPrintServer` (class) - 15 members (partial: the default print queue and the connections work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintJobInfoCollection` (class) - 5 members (partial: lists the jobs of a queue against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintQueue` (class) - 111 members (partial: the properties, the status, the print tickets as properties, `Commit`, `Refresh`, `Pause`, `Resume` and `Purge` work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows; adding, getting and listing jobs, the capabilities and the print ticket merge work the same way; `CreateXpsDocumentWriter(PrintQueue)` prints to the queue, and the 5 `CreateXpsDocumentWriter` overloads that first show a print dialog print to the queue the user chose)
- `System.Printing.PrintQueueCollection` (class) - 8 members (partial: lists the queues of a print server by kind against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintQueueStream` (class) - 21 members (partial: starts, spools, commits and ends a job against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintServer` (class) - 49 members (partial: the settings, `Commit`, `Refresh`, and installing, opening, listing and removing queues work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintSystemJobInfo` (class) - 39 members (partial: the values, the status flags, `Refresh`, `Pause`, `Resume`, `Restart` and `Cancel` work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)

## System.Windows.Controls.Ribbon.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 1 types, 91 members.

Every type and member below is now declared with the WPF 11.0.0 shape: dependency properties, routed events, attached accessors, constructors and automation peers are wired, generated by `tools/MissingApiInventory --skeleton`. Dependency properties still carry default metadata, and members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

Ported from WPF 11.0.0 and tested so far: the descriptions of group and control sizes (`RibbonControlSizeDefinition`, `RibbonGroupSizeDefinition`, `RibbonGroupTemplateSizeDefinition`, their base and their collections) with the defaults, the width validation and the typed copies of WPF; `StarLayoutInfo` with its validation and its coercion to the smallest width; the event data `RibbonDismissPopupEventArgs`, `RibbonQuickAccessToolBarCloneEventArgs` and `ActivatingKeyTipEventArgs`, which carry their routed events and reach handlers of their own delegate types; and `RibbonCommands` with the names and the neutral texts of WPF. `RibbonControlService` is ported with its attached properties and its dismiss popup event: a control without a size gets a shared frozen default size that shows the images and the label it has, a control with a command is identified by that command in the quick access toolbar, the ribbon is inherited down the tree, and the read-only properties are set through keys. Where it asks the ribbon group of a control to compute its sizes again, the group so far only coerces its size definitions and asks for a new layout; applying a size to the controls arrives with `RibbonGroup`. `RibbonScrollButtonVisibilityConverter` shows a scroll button while the content can be scrolled its way. `RibbonTwoLineText` is ported with the text properties it shares with `TextBlock`, its path and its two-line mode: with two lines the text is broken at the line break of the available width, or spread evenly over two lines when it fits; with one line all of it goes on the second line next to the path. Its default style and template are the ones of WPF's theme, built in code instead of being read from a theme dictionary, which RPF does not have; the same holds for every ribbon control that follows. `RibbonSeparator` is ported with its label, its ribbon, the shared size scope it takes from its visual parent, its automation peer and its default style: with a label it shows the label in a border, without one it is a line over a white highlight, and it takes its background and the brush of its border from its ribbon. The default styles carry the high contrast variants of the theme and switch to them while `SystemParameters.HighContrast` is on. `RibbonControl` hands its size and its placement down to its content, takes the widths its size gives in pixels, and answers UI Automation for the position of its item in the set of items. `RibbonContentPresenter` hands the ribbon, the size and the placement of the container down to the element that shows the content, and takes them back when the content leaves; it follows that element as its visual child, because RPF presents content that is an element without a data template. `RibbonControlGroup` lays its items out side by side in `RibbonControl` containers, gives them its size, computes its default size from the controls it shows, and has the default style of WPF's theme; its automation peer is a group whose items are list items. `RibbonToolTip` is ported with its header and footer, the ribbon it takes from its placement target, its default style and template, and its placement: below the target, or below the ribbon for a control in a ribbon group, with the place above as the fallback. Opening it in a shown window is tested with a window host that needs no operating system window. The assembly references `PresentationFramework.Classic` for the shadow of the tooltip, as WPF's does. `KeyTipService` is ported with its scopes, its key tip mode (entered with Alt or F10, typed key tips with exact and partial matches, Escape to go back a scope), the automatically generated key tips and the adorners that show a `KeyTipControl` at the place the activating event chooses; `KeyTipControl` has the default style of the theme. Three things of the host limit it for now: a window has no adorner layer of its own, so key tips are drawn only for content inside an `AdornerDecorator` (they can still be typed without one); the host delivers keys only while an element of the window has the keyboard focus; and there is no system beep outside Windows. Leaving the mode when the window is deactivated, and the clipping of key tips inside a scroll viewer, are ported but not exercised by tests. `RibbonMenuItemsPanel` stacks the items of a ribbon menu, measures the elements registered for star layout a second time with an equal share of the height the other items leave, arranges them over that share, drops a provider whose element is no longer a child, and tells the ribbon menu item or menu button whose items it hosts that it is the host. `RibbonButton` is ported with its properties, its default style and template with the size, state and high contrast triggers of the theme, the ribbon tooltip built from its tooltip properties, the click that dismisses popups, its key tip and its placement, the focus cues, its automation peer and the default context menu of a ribbon control. `RibbonContextMenu` is ported with the menus a ribbon control, a control in the quick access toolbar, a gallery and the ribbon itself get by default (one of each for a thread), whose items follow the placement target of the menu; its containers (ribbon menu items, separators with the separator style of the menu, galleries, or what a container template gives); the ribbon menu items panel as its items host; the dismissal of the popups around its placement target when it closes, which Escape and a click through leave open; and the default style of the theme with its high contrast variant. A menu taller than its screen scrolls with the scroll buttons of the `MenuScrollViewer` theme style, as in WPF. `RibbonToggleButton`, `RibbonCheckBox` and `RibbonRadioButton` are ported the same way as `RibbonButton`, each with its default style and template, the checked state and its brushes, the ribbon tooltip, the click that dismisses popups, its key tip and its placement, the focus cues, its automation peer and the default context menu of a ribbon control; the check box also has its box with the check mark, which fades in and out through the enter and exit actions of its checked trigger. `RibbonTextBox` and its automation peer are ported on the text box of RPF, which shows its text inside the template part `PART_ContentHost` of its default template (see `docs/textbox-content-host.md`): the image, the label and the box with the width `TextBoxWidth`, the layouts of the sizes including the star width, the mouse over, focus (which uses the mouse over brushes, as in WPF), disabled, control group and high contrast states, the command that the Enter key runs and that disables the text box while it cannot run, the ribbon tooltip, the key tip and its placement, the default context menu and the invoke pattern of the peer; the Enter key handler calls `OnKeyDown` of the base class where WPF calls `OnKeyUp`, because the text box of RPF edits in its key down handler, and the opaque rectangles that the style of the scroll viewer of WPF draws behind the text are not drawn because the border of the box paints the same background. `RibbonWindowSmallIconConverter` picks the frame of an icon that matches the small icon size best, by the rules Windows uses, and draws other images at that size; reading the color depth of the desktop uses the functions of Windows and runs on Windows only, so on other systems the depth of 32 bits is used and the Windows branch is not tested, `ConvertBack` throws `NotSupportedException` where WPF throws `NotImplementedException`, and the frames of a multi-frame image are searched only as far as the image decoder of the host decodes them. The panel of the controls of a group (`RibbonGroupItemsPanel`) lays them out in columns, starts a column with the control that does not fit under the others, records the share of every column that holds star sized controls and, in the star layout pass of its manager, measures and arranges them with the width allocated to the column; it finds its group through the owner of its items, because the host panel of RPF has no templated parent. The group (`RibbonGroup`) has its dependency properties, default style and collapsed template (a toggle button that opens a popup with the controls, with the styles of the toggle button for the quick access toolbar), derives and applies the group and control sizes, handles the dismissal of its drop down, its context menu, its key tips and its tooltip, and has `RibbonGroupAutomationPeer`, `RibbonGroupHeaderAutomationPeer` and `RibbonGroupDataAutomationPeer`. The panel of the groups of a tab (`RibbonGroupsPanel`) grows and shrinks the groups to fit the width and shares the width left over among the star sized columns. The logic of the tab that decides which group is resized next (`IncreaseNextGroupSize`, `DecreaseNextGroupSize`, `GetNextIncreaseSizeGroup`) is ported with the group, as a partial of `RibbonTab`. `RibbonGalleryItem` is ported with its default style and template (the borders that show the highlight, the press and the selection, with the high contrast variants), the selection, highlight and press states with their mouse and keyboard handling, the key tip that follows the access key of its content, the ribbon tooltip, its two routed events and its automation peers (`RibbonGalleryItemAutomationPeer` and `RibbonGalleryItemDataAutomationPeer`); the item reports its selection and highlight to the gallery of its category. `RibbonGalleryItemsPanel`, `RibbonGalleryCategory`, `RibbonGalleryCategoriesPanel` and `RibbonGallery` are ported with the peers of the gallery family (`RibbonGalleryAutomationPeer`, `RibbonGalleryCategoryAutomationPeer`, `RibbonGalleryCategoryDataAutomationPeer`). The items panel lays the items out in columns of one width, with the column limits of the category and of the gallery, columns that stretch to fill the width and the width shared by the categories of a gallery or by one category. The category takes the item template, the item style and the column limits of its gallery, shows its header with the default style, prepares and clears its item containers with the selection of the gallery and follows the current item of its view. The categories panel stacks the categories, implements the scrolling of `IScrollInfo` and takes part in the star layout of a ribbon menu. The gallery has the selection of an item, of a value and of the current item of the collection view, the highlight, the filter of its categories with the filter command, the commands with their preview, the navigation keys and the key navigation by pages, the default style and template, and its peers; the panel of the items of a category and the panel of the categories of a gallery tell their owner that they host its items when they become the host, where WPF looks the panel up by its name once the containers are generated. The quick access toolbar (`RibbonQuickAccessToolBar`, its panel `RibbonQuickAccessToolBarPanel`, its overflow panel `RibbonQuickAccessToolBarOverflowPanel` and `RibbonQuickAccessToolBarAutomationPeer`) is ported with the default style and template of WPF's theme. The toolbar wraps its items in ribbon controls (a `RibbonControl` item is its own container; WPF would set its content to itself, which RPF rejects, so the content is not set in that case), shows them side by side, and moves the controls that do not fit, from the first one that does not, to the overflow panel in the popup of the overflow button (`PART_OverflowButton`, `PART_OverflowPopup`, `PART_OverflowPanel`), reporting them with `HasOverflowItems` and the `IsOverflowItem` attached property; controls return to the toolbar when it widens, and `IsOverflowOpen` stays closed while nothing overflows. The customize menu button is shown next to the controls and, while controls overflow, in the popup. The popup closes on Escape, F4 toggles it, the dismiss popup event, a click outside and the loss of the mouse capture are handled as in the other drop downs, the context menu of a control keeps it open, the key tip `00` of the overflow button opens it and hands the key tips to the popup, and the controls of the toolbar and of the popup get generated key tips. The trigger of the template for a toolbar below the ribbon and the high contrast variants are ported. The peer is a tool bar with a peer for each control and for the customize menu button, and offers the expand collapse pattern while controls overflow. Deviations: RPF generates the containers of an items control into the host panel it creates from `ItemsPanel` and reconciles that host whenever the items or their presentation change, so the toolbar sets a default `ItemsPanel` that creates the panel, the template shows it through an items presenter named `PART_MainPanel` (WPF names the panel itself), the panel finds its toolbar through the owner of the items, and the toolbar and the panel bring the controls of the overflow panel back to the host before the items control reconciles them (when the items change, when `ItemContainerStyle`, `ItemContainerStyleSelector`, `ItemStringFormat`, `AlternationCount`, `ItemTemplate`, `ItemTemplateSelector`, `DisplayMemberPath` or `ItemsPanel` change, and when the template is applied again); the next measure pass moves them to the overflow panel again. The style does not set the style of the overflow button explicitly, since the default style of its type applies, and the debug-only validation of the panel is not ported. The copies for the clone event (`RibbonHelper.CreateClone` and `ExistsInQAT`, which the ribbon calls when a control is added to the toolbar) are ported for the button, toggle button, radio button, check box, text box, group, control group and gallery, and for the menu items, split buttons, menu buttons and combo boxes as far as their stubs declare the properties (the item container template selector and the uses item container template properties of menu buttons and menu items are not copied until those types are ported); an element that is not a ribbon type is created with the factory registry for Native AOT, and the items of a list property of the markup are copied as the instances the markup object describes. `RibbonTitleAutomationPeer` and `RibbonContextMenuAutomationPeer` are ported: the title peer is a header that is no content element, named after the content of the presenter that owns it, and the context menu peer is a menu that is no content element and creates a `RibbonMenuItemDataAutomationPeer` for each item (the behavior of that data peer belongs to the menu item types, which are not ported yet). RibbonMenuItem, RibbonMenuButton and their automation peers (RibbonMenuItemAutomationPeer, RibbonMenuItemDataAutomationPeer, RibbonMenuButtonAutomationPeer) are ported from WPF 11.0.0 and tested. The properties and the key tip, tooltip, quick access toolbar and brush properties are the ones of the ribbon control service, the containers are menu items, separators and galleries (a template of item containers may only produce those), and a gallery among the items sets HasGallery and with it the coercion of DropDownHeight, CanUserResizeHorizontally and CanUserResizeVertically. The default style and template are built in C#: the menu item has the side bar with the image and the check mark, the header, the submenu arrow and a popup named PART_Popup that holds the chrome, the scroll viewer PART_SubMenuScrollViewer with the items presenter and the resize thumb PART_ResizeThumb (with the four thumb styles of the theme); the menu button has a RibbonToggleButton named PART_ToggleButton that is checked while the drop down is open, and the same popup; both have the triggers of the theme for scrolling, galleries, resizing, the shadow, the states and high contrast. The menu item selects itself with the mouse and the focus, opens its submenu after the menu show delay, handles the enter, space, arrow, home, end, tab, left and escape keys, dismisses the popups when it is clicked, tracks the current selection of its items and of the galleries, places its popup to the logical right or left of the item and keeps its top edge while the drop down is resized; the menu button opens on the release of space or enter, keeps the focus rules of WPF around the drop down, raises DropDownOpened and DropDownClosed, opens a drop down that was requested before the button was loaded once it is, and anchors the popup above the button when it opened above. The key tips, the dismissal of popups, the context menu bookkeeping and the user resizing of the drop down (through the thumb and through automation) are ported. Added helpers: RibbonDropDownHelper, RibbonResizeThumbStyles, DropDownResizeArea and the menu navigation methods of RibbonHelper. Limits that come from RPF: the bounds of the screen are the work area of the monitor of the target for the menu item and the whole monitor for the menu button (the work area of the window host when the host reports no monitor); the menu mode of WPF (HasPushedMenuMode, PushMenuMode, PopMenuMode) of the menu base is used by `RibbonMenuButton` as WPF does (it pops the pushed menu mode when the focus leaves), and RPF adds that the button enters menu mode when its drop down opens or an element of it gets the focus and leaves it when the focus leaves, because the menu base of RPF enters menu mode from the focus of its items and not from `IsKeyboardFocusWithin`; the menu mode of RPF takes no mouse capture. The role of a ribbon menu item is `MenuItem.Role`, as in WPF (a top level item is one whose items control is a menu, which includes `RibbonMenuButton`); routed events raised inside a popup reach the element that owns the popup, and keyboard focus inside a popup counts as keyboard focus within the owner, both verified in a shown window. `RibbonTab` is ported with its dependency properties (the selected state shares `Selector.IsSelected`, the ribbon and the key tip are shared with the ribbon control service and the key tip service), its group size reduction order, the contextual tab group it takes from the contextual tab group items control of its ribbon, the visibility that follows that group (a tab of a missing or hidden group is collapsed, and hiding the selected tab selects another one), the selected and unselected routed events, the key tip that its header shows (the tab itself hides its key tip), the arrow up key that moves the focus to its header, its groups as item containers (they are prepared and cleared through `PrepareRibbonGroup` and `ClearRibbonGroup`, do not take the item properties of the tab, and are hosted in a `RibbonGroupsPanel`), the header style and template it takes from the ribbon when it has none, and its default style and template: a key tip scope whose grid shows only while the tab is selected, with a line on each side of the header of the tab that has the color of the contextual tab group or the border of the ribbon and moves with `TabHeaderLeft` and `TabHeaderRight`, and the groups in a scroll viewer over the backgrounds of the ribbon, with the high contrast variant. `RibbonTabHeader` takes its content, content template, selector and string format, its style, enabled state, visibility, key tip, contextual tab group and selected state from its tab, which it finds through its position in the tab header items control and the ribbon; it has the brushes of the states, the default style and template of the theme with the selected, mouse over, focused, contextual, minimized, drop down and high contrast triggers, computes the edges of its tab (`TabHeaderLeft`, `TabHeaderRight`) after rendering, lets the ribbon decide what a click means, selects its tab when it gets the focus, moves the focus into its tab with the down arrow, opens or restores a minimized ribbon with space and enter, places its key tip below itself and hides it while the header is scrolled out, and selects its tab and opens a minimized ribbon when its key tip is typed. `RibbonTabHeaderItemsControl` hosts the headers in a `RibbonTabHeadersPanel` inside a scroll viewer with the ribbon scroll buttons (a style the ribbon theme gives to the scroll viewers of the tab headers and tabs, built in code), scrolls a header into view and to the ends, and has the default style and template with the high contrast variant. `RibbonTabHeadersPanel` lays the headers out the way WPF does: it measures them with their padding, reduces the padding when they do not fit and then clips them to a common width (not below 30), shows tool tips for clipped headers, adds padding to the headers of contextual tab groups that want more room, arranges the regular headers and then those of each contextual tab group in the order of the groups, tells the ribbon the order the headers are displayed in, draws the separators between the headers, and scrolls horizontally by lines and to a child (`IScrollInfo`). `RibbonTabsPanel` gives every tab all the room and scrolls horizontally. The peers are ported: the tab peer lists its header and, while selected, its groups, and reports the rectangle of its header while it is not selected; the data peer of a tab supports the selection item pattern (a selected tab cannot be removed from the selection), the expand collapse pattern of a minimized ribbon and the scroll item pattern; the header peers are a header control type that is no content element without patterns. Deviations and limits: the scroll viewer of the tab headers scrolls through the tab headers panel as in WPF, with the template of WPF (the scroll buttons in auto columns beside a star column); the tab headers panel computes the paddings of the headers once per measure pass instead of resetting them to the default first, because a padding that changes twice during a measure keeps the panel measuring in RPF; the style, template, content, selector and string format of a tab header follow `HeaderStyle` of the tab and `TabHeaderStyle` of the ribbon through the coerce callbacks, as in WPF (the `Style` of the header is the coerced effective value, and it survives layout and resource changes); the tab peer overrides `GetVisibleBoundingRectCore` (the header's rectangle while the tab is not selected); RibbonSplitMenuItem, RibbonSplitButton with its automation peer, and RibbonFilterMenuButton are ported from WPF 11.0.0 and tested. The split menu item shows its header as a button beside an arrow toggle button that opens its submenu; it clicks and checks independently of the submenu, stays enabled while its command cannot run (the header button shows the state of the command), takes the pressed state of its header button, runs its command on Enter instead of opening the submenu, places its key tips at the arrow and the side bar, and keeps the popups above it open when the arrow is clicked; its default style and the template of a checkable item (whose header is a toggle button) have the highlight, pressed, disabled and high contrast triggers of the theme. The split button has a header button and a toggle button that opens the drop down, arranged for the large, small and collapsed sizes and the label position, with the border split between the two parts, the checkable template with a toggle button as header, the control group, quick access toolbar and high contrast states, the key tip placement of both parts, and the invoke and toggle patterns of its peer. The filter menu button of the gallery has the default style and template of the theme (white text on gray that turns yellow with the mouse or the focus, a toggle button that shows the current filter beside an arrow, and the popup), finds the item that shows the current filter once its toggle button is loaded and binds it to the current filter of its gallery, handles the dismissal of the popups so that the popup of the gallery stays open, and places its key tip at its middle; the gallery now creates the bindings of the current filter with the dependency properties instead of names, because a binding path by name does not find the private properties of RPF. RibbonSplitButton.ClickEvent is the click event of MenuItem with RibbonSplitButton as another owner, as in WPF. The contextual tab group (`RibbonContextualTabGroup`) and its items control (`RibbonContextualTabGroupItemsControl`) work as in WPF: the group is collapsed by default, never hidden, and its tabs follow its visibility; it finds its tabs by their contextual tab group header, shows its header with the header template, selector and string format in the two rounded borders of the default style (with the radial light, the window caption height and the active caption colors under high contrast), shows its label as a tooltip when cut off, selects the first visible tab of its group on a click (and opens a minimized ribbon), maximizes or restores a `RibbonWindow` on a double click and shows its system menu on a right click. The items control takes the item template and the container style of the ribbon while it has none of its own (through `NotifyPropertyChanged` and when its template is applied), collapses while `ForceCollapse` is set, and finds the first and the last group that has a visible tab. `RibbonContextualTabGroupsPanel` makes each group as wide as the headers of its tabs, clips the groups that do not fit, asks the panel of the tab headers to pad its headers when a group header is wider, shows the label of a clipped group as a tooltip and draws the separators between the groups; `RibbonTitlePanel` places the quick access toolbar, the groups (above the headers of their tabs) and the title as WPF does, including the title moving to the right of the groups when it does not fit to their left. The three peers expose the group (name from its header, class name), the items control (no scrolling) and its items (header control type, invoke selects the first tab). RibbonApplicationMenuItem and RibbonApplicationSplitMenuItem build their default style in code with one template for each level (top, middle and sub; the split item also one for each of them for a checkable item), switched by triggers on Level and IsCheckable as in WPF. Their Level is a read only property that the items control writes when it generates the containers: the items of a top level item are on the middle level, theirs on the sub level. The containers an application menu item or split item hosts are application menu items, application split menu items, separators and galleries, and the style of the items is not applied to the last three. The popup of a top level item is bound to the submenu placeholder of its application menu, so it covers the auxiliary pane with its width and height, and the closing of the submenu of a top level item is delayed by 100 ms and kept open while the selection has moved to another item with a submenu, as in WPF. The up and down keys on the last or first item move the focus into the auxiliary pane or the footer pane, and the key tips are placed as in WPF. RibbonApplicationMenu is a menu button with its own default style: the toggle button of the ribbon colors, the popup with the header, the items pane, the auxiliary pane, the footer pane and the toggle button that is moved over the menu button when the popup opens, and the separators of the menu; the content, the template and the template selector of both panes work, and the menu cannot be in a control group or the quick access tool bar and cannot be resized. The arrow keys move the focus between the panes, and the automation peer adds the content of both panes to the children of the menu button. Deviations: the bindings of the popups of the top level items to the submenu placeholder use the dependency property instead of its name, because RPF does not find a non public dependency property by the name in a binding path; the background rectangles of the popups of the second and third level of a split item have no size and no fill, because in WPF their bindings name borders that the template does not have. The ribbon that owns the menu (Ribbon.ApplicationMenu) is not changed. `RibbonComboBox` and its peer `RibbonComboBoxAutomationPeer` work as in WPF. The combo box is a menu button that shows the selection of the first `RibbonGallery` among its items (found when the template is applied, after the items change and when a container is prepared or cleared; the items of that gallery stop taking the keyboard focus). `IsEditable`, `IsReadOnly`, `StaysOpenOnEdit` and `Text` are owners of the properties of `ComboBox` and `TextBox`; `Text` binds two ways by default. The selection, the highlight and the text follow each other: the selection of the gallery gives the text and the `SelectionBoxItem` (with the template, the selector and the string format of the category of the item; an item that is a content control shows its content; an item that is an element shows a visual brush of it as large as the element, mirrored when the flow directions differ, otherwise its text), setting `Text` highlights the item whose text is exactly that, and typing in `PART_EditableTextBox` highlights the first item that starts with the text through `TextSearchInternal` (the port of the text search of the ribbon, which searches the categories of a gallery and cycles through items that start with a repeated character) and completes the text, selecting what was not typed, when the caret is at the end and moved forward. Opening the drop down puts the selection of the gallery aside and highlights it; Escape and F4 restore it, Enter and F10 commit the highlighted item and dismiss the popups, and a loss of the keyboard focus commits it. The keys move the highlight through the first gallery while the combo box, its text box or its toggle button has the focus (down opens the drop down of an editable combo box; up, down, left, right, page up, page down and tab move through the items of the open one; left and right swap in right to left), typed text searches the categories, a click on the text box claims the focus unless the open drop down stays open on an edit, Space and Enter open the drop down when released, and the key tip focuses the text box of an editable combo box (and places itself at it) or opens the drop down. The default style and its two templates (editable and not) are built in code from Generic.xaml with the image, the label, the box, the toggle buttons with their own styles, the text box style with the properties of the accessibility taken from the combo box, the popup with the resize control and the shadow, the size variants (large, small, collapsed, star width, label hidden), the states (mouse over, focus, keyboard cues, disabled, in a control group) and the high contrast colors. The peer offers the value pattern (read, and set unless disabled), reports changes of the text, lists the text box first among its children and gives the focus to the combo box or its text box. The three members the gallery calls (`FirstGallery`, `IsSelectedItemCached` and `UpdateSelectionProperties`) are ported, and the copy of a combo box for the quick access toolbar copies its editing properties and items; the copy skips the property the generator of the containers sets on a container to tell its item (WPF does not list it in the markup, RPF does, and a menu item that is its own container would be copied forever). Deviations: the text of an input method that is being composed is not waited for, and the text box is not given the courtesy change event, because the text box of RPF has no composition state, so completion always runs at once; the rectangles behind the text of the text box that give ClearType an opaque background are not ported because no renderer of RPF reads the ClearType hint, so they would change nothing on screen, and neither is the trigger of that template on the scrolling of a scroll viewer that does not exist in it; the text box style sets the properties of the accessibility from the combo box without the switch for compatibility with .NET Framework 4.7.2, which RPF does not have; the text search times out after twice 500 ms because RPF has no system double click time; the selection and value path bookkeeping that WPF stores and never reads is not kept. Internal additions: `RibbonHelper.NavigateToItem`, `NavigateAndHighlightGalleryItem` and the three-argument `NavigatePageAndHighlightRibbonGalleryItem` (ported), `RibbonStrings.SetFocusFailed`, and `RibbonMenuButton.CreateMenuSeparatorStyle` (the separator style of the menu button, made internal because the style of the combo box is the same). `Ribbon` and `RibbonAutomationPeer` are ported from WPF 11.0.0 and tested, in partial files of under 500 lines each (properties, selection, tab headers, contextual tab groups, minimizing, window hosting, quick access toolbar commands, keyboard navigation, key tips, default style and template tree). The ribbon is a `Selector` whose items are `RibbonTab` containers (a tab is its own container, any other item gets one), selects the first visible tab that is not contextual, else the first visible contextual one, once the tabs are generated, when items are removed or reset, and when the ribbon becomes visible; the selection and the `IsSelected` state of the tabs stay in step through the selector of RPF, and a tab that is hidden while selected gives way to the next visible one. It keeps the collection of the headers of the tabs (a tab without header shows a space) in step with the tabs, gives the tab header style and template and the contextual tab group style and header template to the tabs and to the control that shows the groups, keeps `ContextualTabGroups` and `ContextualTabGroupsSource` exclusive (an `InvalidOperationException` as in WPF), makes its application menu and its quick access toolbar logical children, and gives itself a default application menu and toolbar when it is loaded. `IsMinimized` needs generated tabs, `IsDropDownOpen` is open only for a minimized, loaded and arranged ribbon (it is coerced again later otherwise), and the popup is dismissed by a press outside of it and of the tab headers, by the loss of the mouse capture (unless a context menu of the ribbon is open), by the dismiss popup event, by Escape and by the keys the drop down helper handles; a click, double click and triple click on a tab header select, minimize, restore or open the ribbon as in WPF, the mouse wheel selects the neighbouring tab in the order the headers are displayed once 100 units turned (not while minimized), and a click on the header of a contextual tab group opens the ribbon and selects the first visible tab of the group. A window that is smaller than 300 by 250 collapses the ribbon (`IsCollapsed`, `Collapsed` and `Expanded` raised as direct routed events); a `RibbonWindow` that hosts it sets `IsHostedInRibbonWindow`, gives the ribbon its title (coerced, also when the window title changes or is emptied) and takes `WindowIconVisibility`. The commands of the context menu (`AddToQuickAccessToolBar`, `RemoveFromQuickAccessToolBar`, `MinimizeRibbon`, `MaximizeRibbon`, `ShowQuickAccessToolBarAboveRibbon`, `ShowQuickAccessToolBarBelowRibbon`) are bound for the class with the states WPF gives them, the clone event makes the default copy of a control through `RibbonHelper.CreateClone` unless a handler made one, and the default context menu of the ribbon comes from its template. Ctrl with the left and right arrow keys moves the focus through the quick access toolbar, the tab headers and the groups of the selected tab (with cycling in a minimized ribbon, the flow direction and the customize menu button of the toolbar), Escape gives up the focus and the capture, and key tip mode focuses the header of the selected tab and gives the focus back when it ends. The default style and template are built in C# from the theme: the colors of the visual states, the menu font, the grid with the background border, the popup of a minimized ribbon in a shadow chrome, the groups in a border of 91 units height, the title bar (spaces for the icon and the buttons of the window, the title panel with the toolbar host and its two lines, the title in the caption font and the contextual tab group headers), the application menu, the tab headers and the help pane, with the triggers of the theme for collapsed, toolbar below the ribbon, empty toolbar, minimized, icon visibility, not hosted in a ribbon window, open drop down, drop shadow, inactive window, high contrast and Aero. The peer is a tab control with expand collapse (collapsed while the ribbon is minimized), the selection flags of a ribbon (selection required, one tab only), the scroll pattern of the tab headers, no patterns, no children and off screen while collapsed, and the children of WPF in their order (toolbar, title, contextual tab group headers, application menu, tabs, help pane). Deviations and limits, most of them from gaps of the framework: (1) As in WPF, the groups move into the popup of a minimized ribbon with a trigger of the template that binds the content of the popup to the groups border by name. (2) As in WPF, the ribbon learns its window from `PresentationSource.SourceChanged` alone. (3) `Popup.Width` is set to the width of the ribbon plus its shadow as in WPF and the popup of a minimized ribbon is that wide; the width is calculated from the work area of the window host, as the other drop downs do, because RPF reads no monitor information. (4) The text template of the title has the values and the triggers of the theme, and the triggers are evaluated; the setters for the glow in the glass of a ribbon window and for the margin in high contrast and AeroLite are not exercised by tests, because their conditions are not met on Linux. (5) RPF reports the theme name Aero on every desktop, so the Aero triggers (margins and colors of the lines beside the toolbar) are not active under high contrast, which WPF has no Aero theme for. (6) As in WPF, the content a control presents is no template part of its container, so `RibbonHelper.CreateClone` copies the properties of the control itself when a control in a group is added to the quick access toolbar (a group without items and a copy made by a handler are tested; the copy of a group that has items is not). (7) The internal members of the ribbon that the tab, the groups panel and the title panel call are now set from the template (the setters are private) instead of from the outside. Ported but not covered by tests: the triggers for an inactive ribbon window and the maximized Aero window, the loss of the mouse capture and the context menu bookkeeping of the drop down, and the asynchronous focus change when the selection changes while the drop down is open. The test scenes of the tab and contextual tab group tests now use the real ribbon with a template of their own that has the part names the ribbon looks for. The interfaces and delegates of the assembly have no behavior of their own and match WPF. The texts are carried in the 13 languages of WPF 11.0.0 and chosen by the UI culture, with the neutral text as the fallback.

- `System.Windows.Controls.Ribbon.Ribbon` (class) - 91 members (partial: ported and tested: properties, tab selection, tab headers, contextual tab groups, minimizing and collapsing, the quick access toolbar and its commands, key tips (clipped by the adorner layer that a `ScrollContentPresenter` now has), navigation, the default style and template, localized strings (the 13 languages of WPF 11.0.0, chosen by the UI culture, neutral fallback), the theme name (read from uxtheme.dll on Windows, `Aero` on Linux and macOS), popups restricted to the work area of the monitor of the window of their target, and hosting in a `RibbonWindow`. Still open: `RibbonWindowSmallIconConverter.ConvertBack` throws `NotSupportedException` where WPF throws `NotImplementedException` (the analyzers reject it); no ClearType rectangles in `RibbonTextBox` (no renderer reads the hint; the text box template of RPF differs); the monitor lookups of the popup host and the cursor size of Mouse placement are compiled for Windows and macOS (and Wayland, whose popups are placed in client space and never ask) but run only through a fake host on Linux (awaiting verification: Windows and macOS execution))

## PresentationFramework.Aero.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`. State changes are drawn immediately; the fade animations WPF plays between states when client area animation is available are not reproduced.


## PresentationFramework.Aero2.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented. It compiles the same sources as `PresentationFramework.Aero.dll`, which `tests/RPF.Themes.Tests` exercises through the Aero assembly. State changes are drawn immediately; the fade animations WPF plays between states when client area animation is available are not reproduced.


## PresentationFramework.AeroLite.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`: `DataGridHeaderBorder` draws the flat fills, the one pixel separators and the black sort arrow of the theme, and `ScrollChrome` draws a scroll bar thumb as a bordered flat fill with three gripper lines.

## PresentationFramework.Classic.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`. `ClassicBorderDecorator` draws every border style of the theme: the raised, sunken, etched, thin and alternative bevels, the separator lines, the four tab shapes and the ring of a radio button. It uses the shades of the system, or shades it derives from a solid background with the single precision arithmetic of WPF, draws a plain border for a border brush of its own, and leaves pixel snapping guidelines at the edges of its lines. `DataGridHeaderBorder` draws a raised face in the system colors, sunken while pressed, whose edge towards the next header is drawn only with a separator brush, and a sort arrow at its far end; its face follows `SystemColors.ControlBrushKey` through a resource reference, as in WPF.

## PresentationFramework.Luna.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`.

`DataGridHeaderBorder` draws a soft gradient with a gripper towards the next header, a tab along the far edge under the pointer, a sunken look while pressed and a sort arrow at the far end. A selected header always gets the lighter fill; WPF keeps whichever fill it drew first for every header that is neither pressed nor under the pointer, so there the fill of a selected header depends on what was drawn before it. Its `ThemeColor` selects the blue, the olive or the silver color scheme.

`BulletChrome` draws a check box with a fill inside a border, a green check mark or indeterminate mark that darkens while pressed, and an orange glow under the pointer; when round, a radio button with a round face and a green dot. A disabled bullet is white with a gray border and a gray glyph. A border that is not one unit thick is filled as a frame and moves the check mark with it, and the check mark is mirrored in a right to left layout.

`ButtonChrome` draws a soft outer highlight, a rounded fill with shades along its lower and right edge, a ring for the button under the pointer and for the default button, a sunken look while pressed, a plain fill with a gray border while disabled, and a rounded border in the border brush. Its `ThemeColor` selects the colors of the blue, the olive or the silver color scheme; only the silver one replaces the fill of the button under the pointer.

`ScrollChrome` draws a rounded two line frame around a soft fill, above a shadow, with four gripper lines and their shadows on a thumb and an arrow in the middle of an arrow button that shrinks with the button. Its `ThemeColor` selects the colors of the blue, the olive or the silver color scheme for every state. Without `HasOuterBorder` the blue and the olive scheme draw neither the white outer line nor the shadow; the silver scheme always draws its outer line and has a shadow only while disabled, as in WPF. Padding that nothing set is not applied.

## PresentationFramework.Royale.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`.

`DataGridHeaderBorder` draws a soft gradient with a gripper towards the next header, a tab along the far edge under the pointer, a sunken look while pressed and a sort arrow at the far end. A selected header always gets the lighter fill; WPF keeps whichever fill it drew first for every header that is neither pressed nor under the pointer, so there the fill of a selected header depends on what was drawn before it.

`ButtonChrome` draws a rounded fill with shades along its edges, a ring for the button under the pointer and for the default button, a sunken look while pressed, a white fill with a gray border while disabled, and a rounded border in the border brush.

`ScrollChrome` draws a rounded two line frame around a soft fill, four gripper lines with shadows on a thumb, and an arrow in the middle of an arrow button that shrinks with the button. Padding that nothing set is not applied, and `HasOuterBorder` changes nothing, as in WPF.

`BulletChrome` draws a check box with a fill inside a border, a green check mark or indeterminate mark that darkens while pressed, and an orange glow under the pointer; when round, a radio button with a round face and a green dot. A disabled bullet is white with a gray border and a gray glyph. A border that is not one unit thick is filled as a frame and moves the check mark with it, and the check mark is mirrored in a right to left layout.

## Assemblies added but not yet shipped

`System.Windows.Presentation` (`DispatcherExtensions`, `TaskExtensions`), `PresentationUI` and `UIAutomationClientSideProviders` now exist as projects and match the WPF 11.0.0 declarations. `PresentationUI` is packable and included in the release package map, expected package sets, assembly inspection and signing ownership; a freshly packed package in an isolated feed restored with the showcase and passed folder-lab cancellation tests on Windows and Fedora 45 headless Wayland. Release signing, macOS runtime behavior and visual parity remain unverified. `System.Windows.Presentation` and `UIAutomationClientSideProviders` are not packable yet: they still have to be added to the release package set (`tools/Release.cs`, `tools/InspectPackages.cs`, the release tests) and to the `ReactiveUI.RPF.Sdk` package references. `RPF.Ribbon` is packaged but `ReactiveUI.RPF.Sdk` does not reference it either, so a migrated project that uses the Ribbon must add that package reference itself until the SDK does.

With `RPF_INSPECTION_FEED` set to a complete local package feed, `PresentationUiConsumerTests` restores an external consumer into a fresh cache and checks the assembly identity and flow-document reader style. `PackageInspectionMutationTests` checks rejected corruptions using isolated feed copies. These tests require nuget.org for third-party dependencies and passed on Windows and Fedora 45 with .NET 11.

- `UIAutomationClientsideProviders.UIAutomationClientSideProviders` (class) - 0 members (partial: `ClientSideProviderDescriptionTable` is empty because the Win32 control proxies it lists in WPF do not exist on a portable platform)

`WindowsFormsIntegration` is out of scope: RPF targets pure WPF applications and does not host Windows Forms content.

## Declared-shape differences in the core assemblies

These types exist in RPF but differ from the WPF 11.0.0 reference declaration. Each remains until the declaration matches and tests pass.

- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - kind: `expected abstract class, found class`
- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - modifier: `C .ctor(System.Windows.Controls.ItemsControl) ~protected`
- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - modifier: `M System.Windows.Automation.Peers.ItemAutomationPeer CreateItemAutomationPeer(System.Object) ~protected abstract`
- PresentationFramework: `System.Windows.Controls.FlowDocumentPageViewer` - verification only: `Selection` is the live selection of the document, drawn by the page columns and changed by the mouse, the keyboard, find, annotations and the automation text pattern (also in the page modes of `FlowDocumentReader` and for a flow document in a `DocumentViewer`); pages are not turned while a selection is dragged past the viewer edge, as in WPF; not compared on Windows or macOS. See docs/flow-page-selection.md
- PresentationFramework: `System.Windows.Controls.Primitives.DocumentPageView` - modifier: `M System.Void Dispose() ~protected`
- PresentationFramework: `System.Windows.Controls.Primitives.DocumentPageView` - modifier: `P System.Boolean IsDisposed[] get ~protected`
- PresentationFramework: `System.Windows.Data.CollectionContainer` - modifier: `E System.Collections.Specialized.NotifyCollectionChangedEventHandler CollectionChanged ~protected`
- PresentationFramework: `System.Windows.Data.CollectionContainer` - modifier: `M System.Boolean ReceiveWeakEvent(System.Type,System.Object,System.EventArgs) ~protected virtual`
- PresentationFramework: `System.Windows.Data.CompositeCollection` - modifier: `E System.Collections.Specialized.NotifyCollectionChangedEventHandler CollectionChanged ~protected`

## Type forwards

WPF forwards these types from the listed assembly. RPF defines each type elsewhere but the listed RPF assembly does not forward it, so source builds are unaffected while assemblies compiled against WPF cannot bind to them.

- PresentationCore: 3 types
- PresentationFramework: 6 types

Verified on Linux. Not verified on Windows or macOS.
