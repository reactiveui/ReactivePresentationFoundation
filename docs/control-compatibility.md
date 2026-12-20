# WPF control compatibility ledger

This is an incremental coverage ledger, not a claim of WPF parity. A public type existing in RPF does not imply that all of its properties, templates, automation, input behavior, layout, or rendering match Microsoft WPF.

## Inventory boundary and evidence

The table below records the original `Control`-derived catalog. The machine-readable API inventory now covers every public `FrameworkElement`-derived type across the installed Microsoft .NET 10.0.12 Windows desktop reference assemblies, including panels, abstract bases, template-part controls and Ribbon. The read-only probe reads API names, abstract flags, and base types; no Microsoft implementation is copied into RPF. Other frameworks, vendor controls, and user-defined subclasses are outside this boundary. The audit tool that produced it was removed in a repository cleanup and remains in Git history; the member-level [missing API inventory](missing-api-by-assembly.md) is the current list of gaps.

The original `Control`-derived table was generated on 2026-10-11 with this standalone C# file and `dotnet run inventory.cs --no-restore` after restoring once:

```csharp
#:property TargetFramework=net10.0-windows
#:property UseWPF=true
#:property PublishAot=false
#:property PublishTrimmed=false
#:property RootNamespace=WpfInventory
#:property EnableDefaultPageItems=false
#:property EnableDefaultApplicationDefinition=false
using System.Windows.Controls;
var assemblies = new[] { typeof(Control).Assembly,
    System.Reflection.Assembly.Load("System.Windows.Controls.Ribbon") };
foreach (var type in assemblies.SelectMany(a => a.GetExportedTypes())
    .Where(t => typeof(Control).IsAssignableFrom(t)).OrderBy(t => t.FullName))
    Console.WriteLine($"{type.FullName}|{type.IsAbstract}|{type.BaseType?.FullName}");
```

The current machine-readable inventory records **185 entries: 68 partial, 117 missing, none complete**. The broad catalog compares type names and declared public/protected member names. Scoped four-type media, single-type Viewport3D and HeaderedItemsControl audits add signatures, ancestry and interfaces for those slices; runtime behavior remains separately validated. The [Decorator slice](decorator-content.md) adds the single-child base, selected reference 10.0.13 declaration checks and canonical Border layout overrides; both controls remain partial. This is not a full WPF API inventory, and it is no longer refreshed.

`Partial` records the presence of a matching public type name; supported behavior is recorded separately. `Missing` means no corresponding type was found in the compared portable output. No type is labelled complete until API, behavioral and OS validation establish the required contract. Compile success and headless semantic assertions are separate evidence from actual native interaction. The inventory retains historical `WebBrowser` inclusion, but browser/Servo work is excluded from the [desktop backlog](desktop-compatibility-backlog.md); mobile follows Windows, Linux and macOS. Portable `MediaElement` remains Partial; its actual declared metadata audit replaces the historical missing-type snapshot with one missing protected declaration, `OnCreateAutomationPeer`, and records four inherited-interface gaps. The audit also records zero missing declarations for `MediaPlayer`, `MediaTimeline` and `MediaClock`, with three additional RPF protected hooks on `MediaPlayer`. The named-argument compilation check verifies the two `MediaTimeline` frozen-copy override parameters named `source`. No automation or interface stubs were added, and declaration matches do not certify behavior. The [media control guide](media-controls.md) separates implemented independent transport/retained drawing from pending native SDK registration and synchronized clocks. The [Viewport3D control guide](viewport-controls.md) describes actual child ownership, managed picking and manual optional native-provider use. The separate Viewport3D declaration audit records initial ChildrenProperty/OnCreateAutomationPeer declaration gaps and missing IAddChild, then verifies genuine ChildrenProperty and IAddChild after repair. Its final actual inventory proposal marks Viewport3D Partial, retaining one missing OnCreateAutomationPeer declaration, four inherited framework-interface gaps and three additional protected RPF overrides. Only that row and aggregate status counts change; MediaElement evidence is preserved. The scoped runtime receipt records 813 presentation tests on each of .NET 8–11 and 226 SDK tests on each of .NET 10/11 after the child repair, all with zero warnings/errors/skips; the latest post-child Skia148/adapter20 refresh passes on each of .NET 8–11 with strict platform builds on all four runtimes, while older frozen phases remain labeled separately. No automation or broad interface stubs were added by the metadata publication, and declaration matches do not certify behavior.

The portable [Window/Application lifecycle](window-application-lifecycle.md) preserves normal Close cancellation while completing accepted-close and mandatory shutdown cleanup despite callback failures. Both Run overloads enforce owner-thread access before touching caller state; dispatcher retirement also covers pre-activation hosts and pending media unloads. Final combined validation passes 841 presentation, 41 media, 148 Skia and 20 adapter tests per runtime on Linux .NET 8–11, with 226 SDK tests on .NET 10/11. These lifecycle fixes leave inventory totals at 48 partial, 137 missing and zero complete; platform execution and WPF behavior parity remain separate.

## Catalog scenarios

The dashboard's derived UserControl also exercises [framework metadata inheritance](framework-property-metadata.md): it supplies only a DataContext coercion callback, then verifies inherited model identity before layout and binding updates after a real model change. Metadata and binding-admission coverage does not raise any control to Complete or establish native Windows/macOS behavior.

[Generated page aliases](generated-page-names.md) additionally resolve its templated control's logical content before layout. The earlier visible frame binds by ElementName to that later content, exercising forward lookup and actual model updates. Temporary Name changes preserve the original registered keys.

`UniformGrid` is implemented with independently authored C# measurement and arrangement, automatic dimensions, first-column reset, collapsed/hidden child behavior and dependency-property invalidation. Its source uses the native observed layout rules. XAML supports dimension literals, direct dependency-property bindings and child collection attachment. The shared compatibility sample uses the same `UniformGrid` XAML under native WPF and the portable SDK; packaged sample validation is tracked in the work checkpoint. Windows .NET 8–11 presentation tests pass, including custom elements overriding WPF's `MeasureOverride` and `ArrangeOverride`. This is scoped evidence and does not mark the control complete on every OS.

`ControlCatalogWindow` is a separate window sharing `DashboardViewModel` with the existing dashboard. Its addition does not alter the four-window benchmark scene. Each named element is a stable probe identifier; the following scenario IDs describe intended checks, not a claim that tests already pass:

| Scenario ID | Named controls | Behavior to validate |
| --- | --- | --- |
| catalog.operator | CatalogTextBox, CatalogLabel | Edit operator name; two-way source update refreshes label and acknowledgement text. |
| catalog.pause | CatalogCheckBox, CatalogContent | Toggle pause; stream status changes and live frame application stops/resumes. |
| catalog.filter | CatalogToggleButton | Toggle alarm filter; visible dashboard assets and fleet summary update. |
| catalog.acknowledge | CatalogButton, CatalogItemsControl | Activate button by pointer/keyboard; insert an acknowledgement into the observable history. |
| catalog.range | CatalogSlider | Keyboard/pointer editing changes thermal threshold within 40–80. |
| catalog.telemetry | CatalogProgressBar, CatalogClock, CatalogPresenter, CatalogControl | Apply live frames; progress, clock, selected asset and templated status update. |
| catalog.collection | CatalogItemsControl | New telemetry history inserts, removal at the bounded limit, and item template display. |
| catalog.layout | CatalogRoot, CatalogWindow, CatalogGrid, CatalogBorder, CatalogStack, CatalogHeading | Window resize, layout, inherited context, border and text presentation. |
| catalog.radio | CatalogAllAssets, CatalogAlarmAssets | Named group selection unchecks its peer and updates the shared alarm filter. |
| catalog.collapse | CatalogExpander, CatalogGroupBox | Collapsing preserves the content's Visibility and inherited data context. |
| catalog.header | CatalogGroupBox, CatalogExpander | Header/content measurement and presentation; read-only HasHeader reflects header values. |
| catalog.headered-template | CatalogHeaderedControl | Header and content TemplateBinding inside an explicit ControlTemplate. |
| catalog.listbox | CatalogListBox | Single selection follows visible sensor items and keeps selected item/index synchronized. |
| catalog.multilist | CatalogMultiList | Multiple selection updates selected item collection for the visible sensor list. |
| catalog.separator | CatalogSeparator | Default separator remains visible between catalog sections. |
| catalog.tabs | CatalogTabs | Selecting a tab updates its selected state and presents its content. |

RPF `ButtonBase` and `TextBoxBase` are concrete while Microsoft versions are abstract. They are exercised through `Button` and `TextBox`, preserving the same application C#/XAML for both backends. `RangeBase` is abstract and exercised through `Slider` and `ProgressBar`.

The ListBox, tab and separator rows above describe partial managed implementations. Their programmatic catalog probes pass on Linux with the packaged SDK across .NET 8–11; Windows/macOS execution and physical input remain pending. `ListBox` supports single, multiple and extended selection over eager item collections, but has no virtualization, `ItemsPresenter` or `ItemContainerGenerator`, and does not automatically scroll a selected item into view. Selection reconciliation retains occurrences for incremental collection changes; a source `Reset` containing repeated references to the same object cannot identify which occurrence survived, so RPF matches occurrences deterministically in source order. `TabControl` presents a single header strip and selected content; multirow and overflow header layouts are not implemented. `Separator` provides its default horizontal line presentation. See the [desktop validation record](desktop-validation.md) for evidence and limitations.

## Public Control-derived inventory

The interaction controls below remain Partial. The [desktop interaction guide](desktop-interaction-controls.md) describes supported behavior, and the [validation record](desktop-validation.md) separates managed, compiler, raster and native-host evidence. `Popup` is included in the expanded JSON rather than this original table because its public base is `FrameworkElement`.

| Microsoft public type | Abstract | RPF status | Catalog element / intended test ID |
| --- | --- | --- | --- |
| `System.Windows.Controls.Button` | false | Partial | CatalogButton |
| `System.Windows.Controls.Calendar` | false | Missing | Pending implementation |
| `System.Windows.Controls.CheckBox` | false | Partial | CatalogCheckBox |
| `System.Windows.Controls.ComboBox` | false | Partial | Rich report ribbon and stream-format selector; selection, search and hosted dropdown tests |
| `System.Windows.Controls.ComboBoxItem` | false | Missing | Pending public container implementation; compiler recognition alone does not establish support |
| `System.Windows.Controls.ContentControl` | false | Partial | CatalogContent; inherited markup, virtual AddChild/AddText, logical Content adoption/enumeration and OnContentChanged; broader content APIs pending |
| `System.Windows.Controls.ContextMenu` | false | Missing | Pending implementation |
| `System.Windows.Controls.Control` | false | Partial | CatalogControl |
| `System.Windows.Controls.DataGrid` | false | Missing | Pending implementation |
| `System.Windows.Controls.DataGridCell` | false | Missing | Pending implementation |
| `System.Windows.Controls.DataGridRow` | false | Missing | Pending implementation |
| `System.Windows.Controls.DatePicker` | false | Missing | Pending implementation |
| `System.Windows.Controls.DocumentViewer` | false | Missing | Pending implementation |
| `System.Windows.Controls.Expander` | false | Partial | Directional header expansion; retained content ancestry and child Visibility; catalog-collapse scenario |
| `System.Windows.Controls.FlowDocumentPageViewer` | false | Missing | Pending implementation |
| `System.Windows.Controls.FlowDocumentReader` | false | Missing | Pending implementation |
| `System.Windows.Controls.FlowDocumentScrollViewer` | false | Missing | Pending implementation |
| `System.Windows.Controls.Frame` | false | Missing | Pending implementation |
| `System.Windows.Controls.GridSplitter` | false | Partial | Adjacent row/column resizing, keyboard increments and deferred preview; DesktopControlLab |
| `System.Windows.Controls.GridViewColumnHeader` | false | Missing | Pending implementation |
| `System.Windows.Controls.GroupBox` | false | Partial | Header/content layout and frame rendering; catalog-header scenario |
| `System.Windows.Controls.GroupItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.HeaderedContentControl` | false | Partial | Reactive headers, templates, selector, format and read-only HasHeader; catalog-headered-template scenario |
| `System.Windows.Controls.HeaderedItemsControl` | false | Partial | Independently templated header, retained item containers and callback-safe template lifecycle; [scope and declaration gaps](headered-items-and-templates.md) |
| `System.Windows.Controls.ItemsControl` | false | Partial | CatalogItemsControl; overridable container factory, ownership, preparation, clearing and item-change hooks; retained item identity and immediate removal cleanup |
| `System.Windows.Controls.KeyTipControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.Label` | false | Partial | CatalogLabel |
| `System.Windows.Controls.ListBox` | false | Partial | Single, multiple and extended selection for realized items; CatalogListBox / CatalogMultiList |
| `System.Windows.Controls.ListBoxItem` | false | Partial | Selection state, pointer activation and selected/unselected events; generated or explicit containers |
| `System.Windows.Controls.ListView` | false | Missing | Pending implementation |
| `System.Windows.Controls.ListViewItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Menu` | false | Partial | Retained menu ownership and keyboard/pointer selection; scoped menu evidence; global Alt/F10 and access keys pending |
| `System.Windows.Controls.MenuItem` | false | Partial | Nested owned submenus, checkable leaves, weak command attachment and exception-safe dismissal; full commands, automation and physical platform input pending |
| `System.Windows.Controls.PasswordBox` | false | Partial | Masked editing and secure snapshots; DesktopControlLab; full IME, undo and automation pending |
| `System.Windows.Controls.Primitives.ButtonBase` | true | Partial | CatalogButton (derived) |
| `System.Windows.Controls.Primitives.CalendarButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.CalendarDayButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.CalendarItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DataGridCellsPresenter` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DataGridColumnHeader` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DataGridColumnHeadersPresenter` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DataGridRowHeader` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DatePickerTextBox` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.DocumentViewerBase` | true | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.MenuBase` | true | Partial | Item containers, owner routing, branch dismissal and occurrence-safe cleanup; ContextMenu and full API coverage pending |
| `System.Windows.Controls.Primitives.MultiSelector` | true | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.RangeBase` | true | Partial | CatalogSlider / CatalogProgressBar (derived) |
| `System.Windows.Controls.Primitives.RepeatButton` | false | Partial | Dispatcher-timed repeating with cancellation and lifetime checks; DesktopControlLab |
| `System.Windows.Controls.Primitives.ResizeGrip` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.ScrollBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.Selector` | true | Partial | Single selection, projected values, collection changes and two-way bindings |
| `System.Windows.Controls.Primitives.StatusBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.StatusBarItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.TextBoxBase` | true | Partial | CatalogTextBox (derived) |
| `System.Windows.Controls.Primitives.Thumb` | false | Partial | Typed routed drag events, cancellation and gesture lifetime checks; DesktopControlLab |
| `System.Windows.Controls.Primitives.ToggleButton` | false | Partial | CatalogToggleButton |
| `System.Windows.Controls.ProgressBar` | false | Partial | CatalogProgressBar |
| `System.Windows.Controls.RadioButton` | false | Partial | Named window groups and selection; anonymous grouping currently uses VisualParent; catalog-radio scenario |
| `System.Windows.Controls.Ribbon.Ribbon` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonApplicationMenu` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonApplicationMenuItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonApplicationSplitMenuItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonCheckBox` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonComboBox` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonContextMenu` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonContextualTabGroup` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonContextualTabGroupItemsControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonControlGroup` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonFilterMenuButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonGallery` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonGalleryCategory` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonGalleryItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonGroup` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonMenuButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonMenuItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonQuickAccessToolBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonRadioButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonSeparator` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonSplitButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonSplitMenuItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonTab` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonTabHeader` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonTabHeaderItemsControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonTextBox` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonToggleButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonToolTip` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonTwoLineText` | false | Missing | Pending implementation |
| `System.Windows.Controls.Ribbon.RibbonWindow` | false | Missing | Pending implementation |
| `System.Windows.Controls.RichTextBox` | false | Partial | RichTextWindow: ribbon formatting, caret formatting, rich streams and clipboard transfers |
| `System.Windows.Controls.ScrollViewer` | false | Partial | CatalogScroll: physical offsets, reactive metrics, axis policies, clipped viewport, wheel, thumb dragging and track paging |
| `System.Windows.Controls.Separator` | false | Partial | Default horizontal line presentation; CatalogSeparator |
| `System.Windows.Controls.Slider` | false | Partial | CatalogSlider |
| `System.Windows.Controls.StickyNoteControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.TabControl` | false | Partial | Tab selection and selected-content presentation; one header strip; CatalogTabs |
| `System.Windows.Controls.TabItem` | false | Partial | Header, selected state and selected-content ownership; CatalogTabs |
| `System.Windows.Controls.TextBox` | false | Partial | CatalogTextBox |
| `System.Windows.Controls.ToolBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.ToolTip` | false | Partial | Transient help content and ToolTipService hover timing; DesktopControlLab |
| `System.Windows.Controls.TreeView` | false | Missing | Pending implementation |
| `System.Windows.Controls.TreeViewItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.UserControl` | false | Partial | CatalogRoot; custom implicit/explicit/text Content views and inherited dashboard binding |
| `System.Windows.Navigation.NavigationWindow` | false | Missing | Pending implementation |
| `System.Windows.Window` | false | Partial | CatalogWindow |

## Supporting presentation elements

`Border`, `Grid`, `StackPanel`, `TextBlock`, and Microsoft `ContentPresenter` derive from `FrameworkElement`, not `Control`, and therefore are absent from the original table but included in the expanded API inventory. They are present in the catalog as CatalogBorder, CatalogGrid, CatalogStack, CatalogHeading/CatalogClock, and CatalogPresenter. RPF derives ContentPresenter from FrameworkElement, as WPF does. It declares its own `ContentProperty`, `ContentTemplateProperty` and `ContentTemplateSelectorProperty` as added owners of the ContentControl properties and its own `ContentStringFormatProperty`, and it chooses its template as WPF does: the explicit template, then the selector, then an implicit data template, then built-in templates for strings (a TextBlock, or an AccessText when `RecognizesAccessKey` is set and the string has an underscore), for elements and for other data. ContentControl and ContentPresenter share their content pipeline through an internal composed helper rather than a common base. Documents and automation peers also need behavioral coverage before any broader “every WPF element” claim.

`Canvas` and `DockPanel` now have managed portable implementations. Native-contract tests cover attached offsets, all dock directions, child order, margins, fill behavior, layout invalidation and reactive property observations on .NET 8–11. Skia tests verify Canvas background ink can extend beyond its parent layout slot, matching the native reference. These panels remain partial pending broader API and OS interaction validation. The unchanged WPF compatibility sample includes both panels for packaged SDK verification.

`UIElement.ClipToBounds` is implemented as a reactive dependency property, with matching bounds clipping in Skia rendering and pointer hit testing. Unclipped visual trees can receive input through children outside ancestor bounds; explicit clips intersect existing dimension clips, and ScrollViewer's private viewport clips overflowing content. Tests cover translated negative overflow, nested clips, zero-sized Canvas ancestors, toggling and arrange-only invalidation. The installed .NET 10 Microsoft WPF probe reports `PropertyMetadata`, a false default and no child value inheritance for this property, contradicting the inheritance statement in [Microsoft's documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.uielement.cliptobounds?view=windowsdesktop-10.0); RPF follows the measured runtime contract. This addition does not implement arbitrary geometry clipping or full input parity.

The [browser investigation](browser-backend.md) records the approved optional Servo direction, its desktop/Android evidence, unverified iOS route and legacy COM/script compatibility gaps. Portable `WebBrowser` remains missing until an actual embedded implementation and tests establish support.

Attached-property bindings retain their dependency-property owner, including independent properties with the same name. Two-way transfers, template values beneath local overrides, replacement and clearing have regression coverage. `ElementName` bindings resolve named sources independently of DataContext and observe registration, attachment and reparenting. The compatibility sample binds a Canvas offset to another control's Width using standard WPF XAML; packaged verification checks its live position changes. These additions do not establish complete binding or name-scope parity.

## OS validation matrix

| Backend / OS | Catalog compilation | Semantic tests | Native input/layout/rendering |
| --- | --- | --- | --- |
| Microsoft WPF / Windows | Dashboard + probe compiled for .NET 10 on Linux | Execution pending | Pending |
| RPF / Windows | Pending | Pending | Pending |
| RPF / Linux | Packaged catalog on .NET 8–11 passed | 616 presentation tests per runtime passed | Rust/X11 hosting and programmatic layout passed on Xvfb; physical input and theme comparison pending |
| RPF / macOS | Pending | Pending | Pending |

For every completed scenario record runtime/OS version, backend, framework, build or test identifier, observed result, and screenshots where rendering matters. Native Microsoft WPF is the Windows reference; Linux and macOS validate RPF behavior against the recorded contract. Do not infer OS success from a Windows build or from host-independent unit tests.

Incremental priorities: establish the current named scenarios first; then expand selection and scrolling coverage for ScrollViewer, ListBox and ComboBox, grouped/tabbed content and radio choices, menus/tooltips, tree/data-grid virtualization and selection, date/password/rich-document input, template-part controls, and ribbon/navigation/document surfaces. Each increment requires implementation, sample interaction, TUnit contract checks, and native OS evidence before its ledger status improves.



The [content alignment increment](content-alignment.md) adds the common Control horizontal/vertical content dependency properties and UserControl Stretch metadata defaults. Its validation records default and template-bound slot composition, child alignment, theme precedence, generated reusable-view behavior and Skia pixels separately. Control-derived types remain Partial; this increment does not upgrade the OS evidence table above or establish complete WPF theme behavior.

The [ContentControl markup increment](content-control-markup.md) adds its actual `IAddChild` and `ContentProperty` contracts, protected virtual `AddChild`/`AddText` dispatch and oblivious nullable signatures, inherited by UserControl. [Logical Content ownership](content-logical-ownership.md) adds the canonical `OnContentChanged` override and actual adopted-content enumeration, with selected declarations checked against Microsoft WPF references. This also supplies FrameworkContentElement's DataContext property and typed event, outside this element-only inventory. Native Windows and macOS execution and broader content APIs remain pending; both control types remain Partial.
