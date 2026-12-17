# WPF to RPF parity matrix

Generated from repository evidence on 19 October 2026. Row-level data: [wpf-parity-matrix.csv](wpf-parity-matrix.csv) (2428 rows, one per WPF reference type per assembly).

## Scope and sources

- **WPF types:** 2428 rows from the 22 pinned WPF reference assemblies in the v2534 worklist snapshot `api-parity-worklist-2026-10-18-v2534.json` (removed in the repository cleanup; in Git history), with 37,100 declared member rows (accessors included).
- **RPF presence and declaration debt:** the six-candidate metadata cohort in the same worklist, plus a source scan of public/protected type declarations under `src/RPF.*`. The source scan is a regex, not a compiler, so treat it as approximate.
- **User controls:** wpf-control-compatibility.json (removed in the repository cleanup; in Git history), the 185 FrameworkElement-derived controls. Missing member names are a lower bound, not signatures or behaviour.
- **Avalonia:** reflection over Avalonia 12.1.3 public types (desktop core, plus Android, iOS and Browser packages). This shows name-level presence only, not behaviour.
- **Platform status:** [README.md](../README.md). WPF targets Windows only. RPF has scoped Windows and Linux validation, macOS is unverified, and Android and iOS are roadmap work with no supported workflow.

## Completion states

| State | Meaning |
| --- | --- |
| Missing | No RPF declaration found in the cohort or source. |
| Partial | Declared, but with member gaps, a partial control ledger status, or source-only declaration outside the frozen cohort. |
| Declared (behaviour unverified) | Present in the cohort with no declaration gaps. Behaviour is not verified. |
| Excluded (user-owned) | WebBrowser and BrowserInteropHelper. The worklist grants no implementation authority. |

No type is certified complete (`certifiedCompleteTypes: 0`), so no row is marked Complete.

## Totals

| State | Rows |
| --- | ---: |
| Missing | 1,311 |
| Partial | 402 |
| Declared (behaviour unverified) | 713 |
| Excluded (user-owned) | 2 |
| **Total** | **2,428** |

Kind: 185 user controls, 1,606 feature types, 101 interfaces, 316 enums, 122 delegates, 98 structs.

Avalonia: 393 rows have a name-level Avalonia counterpart (10 curated, the rest same-name auto-matches that need verification). The remainder have none.

## Cross-platform and mobile basis

| Target | WPF (reference) | RPF | Avalonia 12.x |
| --- | --- | --- | --- |
| Windows | Yes (Microsoft WPF) | Scoped portable validation. Microsoft WPF is the default backend on Windows. | Yes |
| Linux | No | Scoped portable validation. Browser, media and viewport engine evidence is Linux-specific. | Yes |
| macOS | No | Unverified. The README lists macOS engine execution as unverified. | Yes |
| Android | No | No supported workflow (roadmap). | Yes (Avalonia.Android) |
| iOS | No | No supported workflow (roadmap). | Yes (Avalonia.iOS) |

Per-row RPF platform cells follow these rules: Missing rows are No. Windows-only API surfaces (UI Automation, printing, Reach, Ribbon, WinForms interop) are Unverified. Media, browser and viewport rows are Linux-specific. Clipboard runtime is pending on Windows.

## Missing elements by assembly

| Assembly | Types | Missing | Partial | Declared | Excluded | WPF member rows | RPF missing rows (lower bound) | Avalonia matches |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| PresentationCore | 908 | 505 | 108 | 295 | 0 | 14,250 | 10,264 | 147 |
| PresentationFramework | 780 | 414 | 142 | 222 | 2 | 13,069 | 9,093 | 187 |
| System.Windows.Controls.Ribbon | 117 | 106 | 11 | 0 | 0 | 2,505 | 2,067 | 0 |
| WindowsBase | 136 | 33 | 11 | 92 | 0 | 1,844 | 588 | 23 |
| System.Xaml | 104 | 0 | 0 | 104 | 0 | 1,083 | 0 | 14 |
| ReachFramework | 84 | 49 | 35 | 0 | 0 | 933 | 933 | 0 |
| System.Printing | 56 | 40 | 16 | 0 | 0 | 809 | 809 | 0 |
| UIAutomationClient | 57 | 53 | 4 | 0 | 0 | 590 | 590 | 0 |
| UIAutomationTypes | 69 | 42 | 27 | 0 | 0 | 485 | 485 | 14 |
| WindowsFormsIntegration | 9 | 9 | 0 | 0 | 0 | 269 | 257 | 0 |
| System.IO.Packaging | 15 | 15 | 0 | 0 | 0 | 177 | 177 | 0 |
| System.Windows.Input.Manipulations | 15 | 0 | 15 | 0 | 0 | 171 | 171 | 0 |
| PresentationFramework.Aero2 | 9 | 8 | 1 | 0 | 0 | 153 | 148 | 0 |
| PresentationFramework.Aero | 9 | 8 | 1 | 0 | 0 | 153 | 153 | 0 |
| PresentationFramework.Luna | 9 | 7 | 2 | 0 | 0 | 153 | 153 | 0 |
| UIAutomationProvider | 27 | 1 | 26 | 0 | 0 | 148 | 148 | 8 |
| PresentationFramework.Royale | 8 | 7 | 1 | 0 | 0 | 137 | 111 | 0 |
| PresentationFramework.Classic | 6 | 5 | 1 | 0 | 0 | 91 | 86 | 0 |
| PresentationFramework.AeroLite | 6 | 5 | 1 | 0 | 0 | 70 | 70 | 0 |
| System.Windows.Presentation | 2 | 2 | 0 | 0 | 0 | 9 | 9 | 0 |
| UIAutomationClientSideProviders | 1 | 1 | 0 | 0 | 0 | 1 | 1 | 0 |
| PresentationUI | 1 | 1 | 0 | 0 | 0 | 0 | 0 | 0 |

Member rows are declaration-level. Missing rows are declared-placement or signature debt, not confirmed call failures. Inherited declarations can satisfy calls.

## Priority gaps for full parity

1. **PresentationFramework** (414 missing types): System.Windows.Controls (123 missing), System.Windows.Automation (89), System.Windows.Documents (62), System.Windows.Annotations (19), System.Windows.Shell (10). Controls include DataGrid family (cells, rows, columns, presenters), FlowDocument readers and viewers, RichTextBox, DocumentViewer, Frame, NavigationWindow, PageFunction, ListView and GridView, ToolBar, ToolBarTray, StatusBar, InkCanvas, InkPresenter, Viewport3D, ActiveXHost, HwndHost and WindowsFormsHost. MediaElement and Window are partial.
2. **Ribbon** (System.Windows.Controls.Ribbon): 106 of 117 types missing. No Avalonia equivalent.
3. **PresentationCore** (505 missing types): System.Windows.Media (349 missing types), System.Windows.Input (90), System.Windows.Ink (23) and System.Windows.Automation (6).
4. **Printing and XPS:** ReachFramework (49 missing), System.Printing (40 missing), System.IO.Packaging (15 missing). Windows-only in WPF. No Avalonia equivalent.
5. **Automation:** UIAutomationClient (53 missing), UIAutomationTypes and UIAutomationProvider (partial). Accessibility runtime is pending (AT-SPI2 is not implemented).
6. **Theme chrome:** Aero, Aero2, Luna, Royale, Classic and AeroLite assemblies, mostly missing.
7. **WindowsFormsIntegration** (9 missing). Interop only.

## User controls (185)

Missing and partial status comes from the control ledger. The Avalonia column shows the name-level counterpart and its fit. Mobile shows whether Avalonia has a cross-platform (non-desktop) counterpart. Member names per control are in the CSV column `rpfMissingMemberNames`.

| Control | Assembly | RPF state | Missing members (lower bound) | WPF platforms | RPF desktop (Win/Linux/macOS) | RPF mobile | Avalonia counterpart (fit) | Avalonia mobile |
| --- | --- | --- | ---: | --- | --- | --- | --- | --- |
| WebBrowser | PF | Excluded (user-owned) | 23 | Windows only | Excluded | No | None | No |
| BulletChrome | PF.Royale | Missing | 24 | Windows only | No | No | None | No |
| ButtonChrome | PF.Royale | Missing | 19 | Windows only | No | No | None | No |
| ClassicBorderDecorator | PF.Classic | Missing | 17 | Windows only | No | No | None | No |
| DataGridHeaderBorder | PF.Royale | Missing | 28 | Windows only | No | No | None | No |
| ListBoxChrome | PF.Aero2 | Missing | 19 | Windows only | No | No | None | No |
| ScrollChrome | PF.Royale | Missing | 19 | Windows only | No | No | None | No |
| SystemDropShadowChrome | PF.Royale | Missing | 8 | Windows only | No | No | None | No |
| AccessText | PF | Missing | 55 | Windows only | No | No | Primitives.AccessText (Same name (auto-match; verify)) | Yes |
| AdornedElementPlaceholder | PF | Missing | 10 | Windows only | No | No | None | No |
| Calendar | PF | Missing | 54 | Windows only | No | No | Calendar (Same name (auto-match; verify)) | Yes |
| ComboBoxItem | PF | Missing | 9 | Windows only | No | No | ComboBoxItem (Same name (auto-match; verify)) | Yes |
| ContextMenu | PF | Missing | 43 | Windows only | No | No | ContextMenu (Same name (auto-match; verify)) | Yes |
| DataGrid | PF | Missing | 265 | Windows only | No | No | DataGrid (separate Avalonia.Controls.DataGrid package; not verified locally) | No |
| DataGridCell | PF | Missing | 28 | Windows only | No | No | None | No |
| DataGridCellsPanel | PF | Missing | 7 | Windows only | No | No | None | No |
| DataGridRow | PF | Missing | 57 | Windows only | No | No | None | No |
| DatePicker | PF | Missing | 49 | Windows only | No | No | DatePicker (Same name (auto-match; verify)) | Yes |
| DocumentViewer | PF | Missing | 89 | Windows only | No | No | None | No |
| FlowDocumentPageViewer | PF | Missing | 52 | Windows only | No | No | None | No |
| FlowDocumentReader | PF | Missing | 81 | Windows only | No | No | None | No |
| FlowDocumentScrollViewer | PF | Missing | 61 | Windows only | No | No | None | No |
| Frame | PF | Missing | 54 | Windows only | No | No | None | No |
| GridViewColumnHeader | PF | Missing | 17 | Windows only | No | No | None | No |
| GridViewHeaderRowPresenter | PF | Missing | 29 | Windows only | No | No | None | No |
| GridViewRowPresenter | PF | Missing | 7 | Windows only | No | No | None | No |
| GroupItem | PF | Missing | 4 | Windows only | No | No | None | No |
| InkCanvas | PF | Missing | 117 | Windows only | No | No | None | No |
| InkPresenter | PF | Missing | 12 | Windows only | No | No | None | No |
| ItemsPresenter | PF | Missing | 5 | Windows only | No | No | Presenters.ItemsPresenter (Same name (auto-match; verify)) | Yes |
| KeyTipControl | System.Windows.Controls.Ribbon | Missing | 4 | Windows only | No | No | None | No |
| ListView | PF | Missing | 10 | Windows only | No | No | ListBox (Partial/renamed) | Yes |
| ListViewItem | PF | Missing | 1 | Windows only | No | No | None | No |
| Page | PF | Missing | 44 | Windows only | No | No | Page (Same name (auto-match; verify)) | Yes |
| BulletDecorator | PF | Missing | 12 | Windows only | No | No | None | No |
| CalendarButton | PF | Missing | 6 | Windows only | No | No | Primitives.CalendarButton (Same name (auto-match; verify)) | Yes |
| CalendarDayButton | PF | Missing | 12 | Windows only | No | No | Primitives.CalendarDayButton (Same name (auto-match; verify)) | Yes |
| CalendarItem | PF | Missing | 5 | Windows only | No | No | Primitives.CalendarItem (Same name (auto-match; verify)) | Yes |
| DataGridCellsPresenter | PF | Missing | 12 | Windows only | No | No | None | No |
| DataGridColumnHeader | PF | Missing | 25 | Windows only | No | No | None | No |
| DataGridColumnHeadersPresenter | PF | Missing | 12 | Windows only | No | No | None | No |
| DataGridDetailsPresenter | PF | Missing | 6 | Windows only | No | No | None | No |
| DataGridRowHeader | PF | Missing | 13 | Windows only | No | No | None | No |
| DataGridRowsPresenter | PF | Missing | 5 | Windows only | No | No | None | No |
| DatePickerTextBox | PF | Missing | 3 | Windows only | No | No | None | No |
| DocumentPageView | PF | Missing | 26 | Windows only | No | No | None | No |
| DocumentViewerBase | PF | Missing | 48 | Windows only | No | No | None | No |
| GridViewRowPresenterBase | PF | Missing | 8 | Windows only | No | No | None | No |
| MultiSelector | PF | Missing | 9 | Windows only | No | No | None | No |
| ResizeGrip | PF | Missing | 1 | Windows only | No | No | None | No |
| ScrollBar | PF | Missing | 37 | Windows only | No | No | Primitives.ScrollBar (Same name (auto-match; verify)) | Yes |
| SelectiveScrollingGrid | PF | Missing | 4 | Windows only | No | No | None | No |
| StatusBar | PF | Missing | 13 | Windows only | No | No | None | No |
| StatusBarItem | PF | Missing | 2 | Windows only | No | No | None | No |
| TabPanel | PF | Missing | 4 | Windows only | No | No | None | No |
| TickBar | PF | Missing | 35 | Windows only | No | No | TickBar (Same name (auto-match; verify)) | Yes |
| ToolBarOverflowPanel | PF | Missing | 7 | Windows only | No | No | None | No |
| ToolBarPanel | PF | Missing | 3 | Windows only | No | No | None | No |
| Track | PF | Missing | 31 | Windows only | No | No | Primitives.Track (Same name (auto-match; verify)) | Yes |
| RibbonContextualTabGroupsPanel | System.Windows.Controls.Ribbon | Missing | 7 | Windows only | No | No | None | No |
| RibbonGalleryCategoriesPanel | System.Windows.Controls.Ribbon | Missing | 32 | Windows only | No | No | None | No |
| RibbonGalleryItemsPanel | System.Windows.Controls.Ribbon | Missing | 3 | Windows only | No | No | None | No |
| RibbonGroupItemsPanel | System.Windows.Controls.Ribbon | Missing | 7 | Windows only | No | No | None | No |
| RibbonGroupsPanel | System.Windows.Controls.Ribbon | Missing | 6 | Windows only | No | No | None | No |
| RibbonMenuItemsPanel | System.Windows.Controls.Ribbon | Missing | 7 | Windows only | No | No | None | No |
| RibbonQuickAccessToolBarOverflowPanel | System.Windows.Controls.Ribbon | Missing | 3 | Windows only | No | No | None | No |
| RibbonQuickAccessToolBarPanel | System.Windows.Controls.Ribbon | Missing | 4 | Windows only | No | No | None | No |
| RibbonTabHeadersPanel | System.Windows.Controls.Ribbon | Missing | 34 | Windows only | No | No | None | No |
| RibbonTabsPanel | System.Windows.Controls.Ribbon | Missing | 30 | Windows only | No | No | None | No |
| RibbonTitlePanel | System.Windows.Controls.Ribbon | Missing | 5 | Windows only | No | No | None | No |
| Ribbon | System.Windows.Controls.Ribbon | Missing | 93 | Windows only | No | No | None | No |
| RibbonApplicationMenu | System.Windows.Controls.Ribbon | Missing | 26 | Windows only | No | No | None | No |
| RibbonApplicationMenuItem | System.Windows.Controls.Ribbon | Missing | 10 | Windows only | No | No | None | No |
| RibbonApplicationSplitMenuItem | System.Windows.Controls.Ribbon | Missing | 10 | Windows only | No | No | None | No |
| RibbonButton | System.Windows.Controls.Ribbon | Missing | 80 | Windows only | No | No | None | No |
| RibbonCheckBox | System.Windows.Controls.Ribbon | Missing | 83 | Windows only | No | No | None | No |
| RibbonComboBox | System.Windows.Controls.Ribbon | Missing | 41 | Windows only | No | No | None | No |
| RibbonContentPresenter | System.Windows.Controls.Ribbon | Missing | 10 | Windows only | No | No | None | No |
| RibbonContextMenu | System.Windows.Controls.Ribbon | Missing | 10 | Windows only | No | No | None | No |
| RibbonContextualTabGroup | System.Windows.Controls.Ribbon | Missing | 19 | Windows only | No | No | None | No |
| RibbonContextualTabGroupItemsControl | System.Windows.Controls.Ribbon | Missing | 9 | Windows only | No | No | None | No |
| RibbonControl | System.Windows.Controls.Ribbon | Missing | 11 | Windows only | No | No | None | No |
| RibbonControlGroup | System.Windows.Controls.Ribbon | Missing | 12 | Windows only | No | No | None | No |
| RibbonFilterMenuButton | System.Windows.Controls.Ribbon | Missing | 4 | Windows only | No | No | None | No |
| RibbonGallery | System.Windows.Controls.Ribbon | Missing | 132 | Windows only | No | No | None | No |
| RibbonGalleryCategory | System.Windows.Controls.Ribbon | Missing | 25 | Windows only | No | No | None | No |
| RibbonGalleryItem | System.Windows.Controls.Ribbon | Missing | 68 | Windows only | No | No | None | No |
| RibbonGroup | System.Windows.Controls.Ribbon | Missing | 66 | Windows only | No | No | None | No |
| RibbonMenuButton | System.Windows.Controls.Ribbon | Missing | 105 | Windows only | No | No | None | No |
| RibbonMenuItem | System.Windows.Controls.Ribbon | Missing | 85 | Windows only | No | No | None | No |
| RibbonQuickAccessToolBar | System.Windows.Controls.Ribbon | Missing | 26 | Windows only | No | No | None | No |
| RibbonRadioButton | System.Windows.Controls.Ribbon | Missing | 86 | Windows only | No | No | None | No |
| RibbonSeparator | System.Windows.Controls.Ribbon | Missing | 8 | Windows only | No | No | None | No |
| RibbonSplitButton | System.Windows.Controls.Ribbon | Missing | 55 | Windows only | No | No | None | No |
| RibbonSplitMenuItem | System.Windows.Controls.Ribbon | Missing | 30 | Windows only | No | No | None | No |
| RibbonTab | System.Windows.Controls.Ribbon | Missing | 35 | Windows only | No | No | None | No |
| RibbonTabHeader | System.Windows.Controls.Ribbon | Missing | 35 | Windows only | No | No | None | No |
| RibbonTabHeaderItemsControl | System.Windows.Controls.Ribbon | Missing | 6 | Windows only | No | No | None | No |
| RibbonTextBox | System.Windows.Controls.Ribbon | Missing | 84 | Windows only | No | No | None | No |
| RibbonToggleButton | System.Windows.Controls.Ribbon | Missing | 86 | Windows only | No | No | None | No |
| RibbonToolTip | System.Windows.Controls.Ribbon | Missing | 28 | Windows only | No | No | None | No |
| RibbonTwoLineText | System.Windows.Controls.Ribbon | Missing | 43 | Windows only | No | No | None | No |
| RibbonWindow | System.Windows.Controls.Ribbon | Missing | 2 | Windows only | No | No | None | No |
| ScrollContentPresenter | PF | Missing | 38 | Windows only | No | No | Presenters.ScrollContentPresenter (Same name (auto-match; verify)) | Yes |
| StickyNoteControl | PF | Missing | 38 | Windows only | No | No | None | No |
| ToolBar | PF | Missing | 33 | Windows only | No | No | None | No |
| ToolBarTray | PF | Missing | 19 | Windows only | No | No | None | No |
| TreeView | PF | Missing | 21 | Windows only | No | No | TreeView (Same name (auto-match; verify)) | Yes |
| TreeViewItem | PF | Missing | 35 | Windows only | No | No | TreeViewItem (Same name (auto-match; verify)) | Yes |
| Viewbox | PF | Missing | 14 | Windows only | No | No | Viewbox (Same name (auto-match; verify)) | Yes |
| VirtualizingPanel | PF | Missing | 36 | Windows only | No | No | VirtualizingPanel (Same name (auto-match; verify)) | Yes |
| VirtualizingStackPanel | PF | Missing | 49 | Windows only | No | No | VirtualizingStackPanel (Same name (auto-match; verify)) | Yes |
| Adorner | PF | Missing | 7 | Windows only | No | No | None | No |
| AdornerDecorator | PF | Missing | 8 | Windows only | No | No | None | No |
| AdornerLayer | PF | Missing | 11 | Windows only | No | No | Primitives.AdornerLayer (Same name (auto-match; verify)) | Yes |
| DocumentReference | PF | Missing | 6 | Windows only | No | No | None | No |
| FixedPage | PF | Missing | 38 | Windows only | No | No | None | No |
| Glyphs | PF | Missing | 41 | Windows only | No | No | None | No |
| PageContent | PF | Missing | 14 | Windows only | No | No | None | No |
| WindowsFormsHost | WindowsFormsIntegration | Missing | 43 | Windows only | No | No | None | No |
| ActiveXHost | PF | Missing | 8 | Windows only | No | No | None | No |
| HwndHost | PF | Missing | 25 | Windows only | No | No | None | No |
| NavigationWindow | PF | Missing | 47 | Windows only | No | No | None | No |
| PageFunction | PF | Missing | 4 | Windows only | No | No | None | No |
| PageFunctionBase | PF | Missing | 4 | Windows only | No | No | None | No |
| Ellipse | PF | Missing | 7 | Windows only | No | No | Shapes.Ellipse (Same name (auto-match; verify)) | Yes |
| Line | PF | Missing | 14 | Windows only | No | No | Shapes.Line (Same name (auto-match; verify)) | Yes |
| Path | PF | Missing | 5 | Windows only | No | No | Shapes.Path (Same name (auto-match; verify)) | Yes |
| Polygon | PF | Missing | 8 | Windows only | No | No | Shapes.Polygon (Same name (auto-match; verify)) | Yes |
| Polyline | PF | Missing | 8 | Windows only | No | No | Shapes.Polyline (Same name (auto-match; verify)) | Yes |
| Rectangle | PF | Missing | 13 | Windows only | No | No | Shapes.Rectangle (Same name (auto-match; verify)) | Yes |
| Shape | PF | Missing | 40 | Windows only | No | No | Shapes.Shape (Same name (auto-match; verify)) | Yes |
| Border | PF | Partial | 0 | Windows only | Windows, Linux scoped; macOS unverified | No | Border (Same name (auto-match; verify)) | Yes |
| Button | PF | Partial | 10 | Windows only | Windows, Linux scoped; macOS unverified | No | Button (Same name (auto-match; verify)) | Yes |
| Canvas | PF | Partial | 3 | Windows only | Windows, Linux scoped; macOS unverified | No | Canvas (Same name (auto-match; verify)) | Yes |
| CheckBox | PF | Partial | 3 | Windows only | Windows, Linux scoped; macOS unverified | No | CheckBox (Same name (auto-match; verify)) | Yes |
| ComboBox | PF | Partial | 17 | Windows only | Windows, Linux scoped; macOS unverified | No | ComboBox (Same name (auto-match; verify)) | Yes |
| ContentControl | PF | Partial | 12 | Windows only | Windows, Linux scoped; macOS unverified | No | ContentControl (Same name (auto-match; verify)) | Yes |
| ContentPresenter | PF | Partial | 26 | Windows only | Windows, Linux scoped; macOS unverified | No | Presenters.ContentPresenter (Same name (auto-match; verify)) | Yes |
| Control | PF | Partial | 31 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.TemplatedControl (Partial/renamed) | Yes |
| Decorator | PF | Partial | 0 | Windows only | Windows, Linux scoped; macOS unverified | No | Decorator (Same name (auto-match; verify)) | Yes |
| DockPanel | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | DockPanel (Same name (auto-match; verify)) | Yes |
| Expander | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | Expander (Same name (auto-match; verify)) | Yes |
| Grid | PF | Partial | 16 | Windows only | Windows, Linux scoped; macOS unverified | No | Grid (Same name (auto-match; verify)) | Yes |
| GridSplitter | PF | Partial | 3 | Windows only | Windows, Linux scoped; macOS unverified | No | GridSplitter (Same name (auto-match; verify)) | Yes |
| GroupBox | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | GroupBox (Same name (auto-match; verify)) | Yes |
| HeaderedContentControl | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.HeaderedContentControl (Same name (auto-match; verify)) | Yes |
| HeaderedItemsControl | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.HeaderedItemsControl (Same name (auto-match; verify)) | Yes |
| Image | PF | Partial | 15 | Windows only | Windows, Linux scoped; macOS unverified | No | Image (Same name (auto-match; verify)) | Yes |
| ItemsControl | PF | Partial | 58 | Windows only | Windows, Linux scoped; macOS unverified | No | ItemsControl (Same name (auto-match; verify)) | Yes |
| Label | PF | Partial | 4 | Windows only | Windows, Linux scoped; macOS unverified | No | Label (Same name (auto-match; verify)) | Yes |
| ListBox | PF | Partial | 7 | Windows only | Windows, Linux scoped; macOS unverified | No | ListBox (Same name (auto-match; verify)) | Yes |
| ListBoxItem | PF | Partial | 6 | Windows only | Windows, Linux scoped; macOS unverified | No | ListBoxItem (Same name (auto-match; verify)) | Yes |
| MediaElement | PF | Partial | 1 | Windows only | Windows, Linux scoped; macOS unverified | No | None | No |
| Menu | PF | Partial | 9 | Windows only | Windows, Linux scoped; macOS unverified | No | Menu (Same name (auto-match; verify)) | Yes |
| MenuItem | PF | Partial | 42 | Windows only | Windows, Linux scoped; macOS unverified | No | MenuItem (Same name (auto-match; verify)) | Yes |
| Panel | PF | Partial | 18 | Windows only | Windows, Linux scoped; macOS unverified | No | Panel (Same name (auto-match; verify)) | Yes |
| PasswordBox | PF | Partial | 17 | Windows only | Windows, Linux scoped; macOS unverified | No | TextBox (Partial/renamed) | Yes |
| ButtonBase | PF | Partial | 10 | Windows only | Windows, Linux scoped; macOS unverified | No | None | No |
| MenuBase | PF | Partial | 9 | Windows only | Windows, Linux scoped; macOS unverified | No | MenuBase (Same name (auto-match; verify)) | Yes |
| Popup | PF | Partial | 17 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.Popup (Same name (auto-match; verify)) | Yes |
| RangeBase | PF | Partial | 1 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.RangeBase (Same name (auto-match; verify)) | Yes |
| RepeatButton | PF | Partial | 9 | Windows only | Windows, Linux scoped; macOS unverified | No | RepeatButton (Same name (auto-match; verify)) | Yes |
| Selector | PF | Partial | 11 | Windows only | Windows, Linux scoped; macOS unverified | No | Styling.Selector (Same name (auto-match; verify)) | Yes |
| TextBoxBase | PF | Partial | 85 | Windows only | Windows, Linux scoped; macOS unverified | No | None | No |
| Thumb | PF | Partial | 5 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.Thumb (Same name (auto-match; verify)) | Yes |
| ToggleButton | PF | Partial | 3 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.ToggleButton (Same name (auto-match; verify)) | Yes |
| UniformGrid | PF | Partial | 0 | Windows only | Windows, Linux scoped; macOS unverified | No | Primitives.UniformGrid (Same name (auto-match; verify)) | Yes |
| ProgressBar | PF | Partial | 5 | Windows only | Windows, Linux scoped; macOS unverified | No | ProgressBar (Same name (auto-match; verify)) | Yes |
| RadioButton | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | RadioButton (Same name (auto-match; verify)) | Yes |
| RichTextBox | PF | Partial | 7 | Windows only | Windows, Linux scoped; macOS unverified | No | None | No |
| ScrollViewer | PF | Partial | 44 | Windows only | Windows, Linux scoped; macOS unverified | No | ScrollViewer (Same name (auto-match; verify)) | Yes |
| Separator | PF | Partial | 1 | Windows only | Windows, Linux scoped; macOS unverified | No | Separator (Same name (auto-match; verify)) | Yes |
| Slider | PF | Partial | 55 | Windows only | Windows, Linux scoped; macOS unverified | No | Slider (Same name (auto-match; verify)) | Yes |
| StackPanel | PF | Partial | 31 | Windows only | Windows, Linux scoped; macOS unverified | No | StackPanel (Same name (auto-match; verify)) | Yes |
| TabControl | PF | Partial | 3 | Windows only | Windows, Linux scoped; macOS unverified | No | TabControl (Same name (auto-match; verify)) | Yes |
| TabItem | PF | Partial | 4 | Windows only | Windows, Linux scoped; macOS unverified | No | TabItem (Same name (auto-match; verify)) | Yes |
| TextBlock | PF | Partial | 71 | Windows only | Windows, Linux scoped; macOS unverified | No | TextBlock (Same name (auto-match; verify)) | Yes |
| TextBox | PF | Partial | 34 | Windows only | Windows, Linux scoped; macOS unverified | No | TextBox (Same name (auto-match; verify)) | Yes |
| ToolTip | PF | Partial | 11 | Windows only | Windows, Linux scoped; macOS unverified | No | ToolTip (Same name (auto-match; verify)) | Yes |
| UserControl | PF | Partial | 1 | Windows only | Windows, Linux scoped; macOS unverified | No | UserControl (Same name (auto-match; verify)) | Yes |
| Viewport3D | PF | Partial | 1 | Windows only | Windows, Linux scoped; macOS unverified | No | None | No |
| WrapPanel | PF | Partial | 2 | Windows only | Windows, Linux scoped; macOS unverified | No | WrapPanel (Same name (auto-match; verify)) | Yes |
| FrameworkElement | PF | Partial | 103 | Windows only | Windows, Linux scoped; macOS unverified | No | Layout.Layoutable (Equivalent (curated)) | Yes |
| Window | PF | Partial | 81 | Windows only | Windows, Linux scoped; macOS unverified | No | Window (Partial/renamed) | Adapt |

## Caveats

- Declaration presence is not behaviour. No row is certified complete.
- The six-candidate cohort excludes Ribbon, Manipulations and other module outputs. Their RPF status comes from source declarations, marked Partial (source-declared).
- Avalonia matches are name-level only. Same-name auto-matches (about 383 rows) need behavioural checks before anyone relies on them.
- The DataGrid package (Avalonia.Controls.DataGrid) is not in the local NuGet cache, so it is recorded from knowledge and not verified by reflection.
- Member-level names exist only for the 185 controls. Other types carry counts only.
