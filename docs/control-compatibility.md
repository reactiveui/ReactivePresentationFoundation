# WPF control compatibility ledger

This is an incremental coverage ledger, not a claim of WPF parity. A public type existing in RPF does not imply that all of its properties, templates, automation, input behavior, layout, or rendering match Microsoft WPF.

## Inventory boundary and evidence

The table enumerates every exported public type assignable to `System.Windows.Controls.Control` in the installed Microsoft .NET 10.0.12 Windows desktop `PresentationFramework` and `System.Windows.Controls.Ribbon` assemblies. It includes abstract base classes, public template-part controls, navigation windows, and ribbon controls. The read-only probe reads API names, abstract flags, and base types; no Microsoft implementation is copied into RPF. Other frameworks, vendor controls, and user-defined subclasses are outside this boundary. Re-run the probe against another target release to detect additions.

The inventory was generated on 2026-10-11 with this standalone C# file and `dotnet run inventory.cs --no-restore` after restoring once:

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

`Partial` means a type is present in RPF source/generated API but only a subset of Microsoft behavior is implemented. `Missing` means no corresponding implementation was found. No type is labelled complete until behavioral and OS validation establish the required contract. All OS validation remains pending in this ledger; compile success and headless semantic assertions are separate evidence from actual native interaction.

## Catalog scenarios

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

RPF `ButtonBase` and `TextBoxBase` are concrete while Microsoft versions are abstract. They are exercised through `Button` and `TextBox`, preserving the same application C#/XAML for both backends. `RangeBase` is abstract and exercised through `Slider` and `ProgressBar`.

## Public Control-derived inventory

| Microsoft public type | Abstract | RPF status | Catalog element / intended test ID |
| --- | --- | --- | --- |
| `System.Windows.Controls.Button` | false | Partial | CatalogButton |
| `System.Windows.Controls.Calendar` | false | Missing | Pending implementation |
| `System.Windows.Controls.CheckBox` | false | Partial | CatalogCheckBox |
| `System.Windows.Controls.ComboBox` | false | Partial | Rich report ribbon and stream-format selector; selection, search and hosted dropdown tests |
| `System.Windows.Controls.ComboBoxItem` | false | Partial | Item content, selection metadata and selection-control XAML compilation |
| `System.Windows.Controls.ContentControl` | false | Partial | CatalogContent |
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
| `System.Windows.Controls.GridSplitter` | false | Missing | Pending implementation |
| `System.Windows.Controls.GridViewColumnHeader` | false | Missing | Pending implementation |
| `System.Windows.Controls.GroupBox` | false | Partial | Header/content layout and frame rendering; catalog-header scenario |
| `System.Windows.Controls.GroupItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.HeaderedContentControl` | false | Partial | Reactive headers, templates, selector, format and read-only HasHeader; catalog-headered-template scenario |
| `System.Windows.Controls.HeaderedItemsControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.ItemsControl` | false | Partial | CatalogItemsControl |
| `System.Windows.Controls.KeyTipControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.Label` | false | Partial | CatalogLabel |
| `System.Windows.Controls.ListBox` | false | Missing | Pending implementation |
| `System.Windows.Controls.ListBoxItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.ListView` | false | Missing | Pending implementation |
| `System.Windows.Controls.ListViewItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Menu` | false | Missing | Pending implementation |
| `System.Windows.Controls.MenuItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.PasswordBox` | false | Missing | Pending implementation |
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
| `System.Windows.Controls.Primitives.MenuBase` | true | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.MultiSelector` | true | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.RangeBase` | true | Partial | CatalogSlider / CatalogProgressBar (derived) |
| `System.Windows.Controls.Primitives.RepeatButton` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.ResizeGrip` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.ScrollBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.Selector` | true | Partial | Single selection, projected values, collection changes and two-way bindings |
| `System.Windows.Controls.Primitives.StatusBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.StatusBarItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.Primitives.TextBoxBase` | true | Partial | CatalogTextBox (derived) |
| `System.Windows.Controls.Primitives.Thumb` | false | Missing | Pending implementation |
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
| `System.Windows.Controls.ScrollViewer` | false | Missing | Pending implementation |
| `System.Windows.Controls.Separator` | false | Missing | Pending implementation |
| `System.Windows.Controls.Slider` | false | Partial | CatalogSlider |
| `System.Windows.Controls.StickyNoteControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.TabControl` | false | Missing | Pending implementation |
| `System.Windows.Controls.TabItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.TextBox` | false | Partial | CatalogTextBox |
| `System.Windows.Controls.ToolBar` | false | Missing | Pending implementation |
| `System.Windows.Controls.ToolTip` | false | Missing | Pending implementation |
| `System.Windows.Controls.TreeView` | false | Missing | Pending implementation |
| `System.Windows.Controls.TreeViewItem` | false | Missing | Pending implementation |
| `System.Windows.Controls.UserControl` | false | Partial | CatalogRoot |
| `System.Windows.Navigation.NavigationWindow` | false | Missing | Pending implementation |
| `System.Windows.Window` | false | Partial | CatalogWindow |

## Supporting presentation elements outside the inventory

`Border`, `Grid`, `StackPanel`, `TextBlock`, and Microsoft `ContentPresenter` derive from `FrameworkElement`, not `Control`, and therefore are not rows in the public Control-derived inventory. They are present in the catalog as CatalogBorder, CatalogGrid, CatalogStack, CatalogHeading/CatalogClock, and CatalogPresenter. RPF currently derives ContentPresenter from ContentControl; this inheritance divergence is recorded rather than hidden. Panels, shapes, decorators, popups, documents, media, and automation peers need separate ledgers before any broader “every WPF element” claim.

## OS validation matrix

| Backend / OS | Catalog compilation | Semantic tests | Native input/layout/rendering |
| --- | --- | --- | --- |
| Microsoft WPF / Windows | Pending | Pending | Pending |
| RPF / Windows | Pending | Pending | Pending |
| RPF / Linux | Pending | Pending | Pending |
| RPF / macOS | Pending | Pending | Pending |

For every completed scenario record runtime/OS version, backend, framework, build or test identifier, observed result, and screenshots where rendering matters. Native Microsoft WPF is the Windows reference; Linux and macOS validate RPF behavior against the recorded contract. Do not infer OS success from a Windows build or from host-independent unit tests.

Incremental priorities: establish the current named scenarios first; then add selection and scrolling (ScrollViewer, ListBox, ComboBox), grouped/tabbed content and radio choices, menus/tooltips, tree/data-grid virtualization and selection, date/password/rich-document input, template-part controls, and ribbon/navigation/document surfaces. Each increment requires implementation, sample interaction, TUnit contract checks, and native OS evidence before its ledger status improves.

