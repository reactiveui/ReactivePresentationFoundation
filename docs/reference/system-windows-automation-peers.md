# System.Windows.Automation.Peers

[Docs](../README.md) > [API reference](README.md) > System.Windows.Automation.Peers

This namespace holds [automation peers](../platform/accessibility.md). [Accessibility](../platform/accessibility.md) teaches how to name controls and write a peer. [Member conventions](member-conventions.md) explains the `X` and `XCore` pattern and other repeated members.

## What every peer shares

Every peer derives from `AutomationPeer`. Built-in controls create their own peer, so you seldom create one. Write a peer when you write your own control.

A tool asks the peer questions, and the peer answers from its control. All peers share these members.

| Member | What it does |
| --- | --- |
| `GetName`, `GetHelpText`, `GetAutomationId` | Return the name read aloud, a longer hint and a stable ID for tests. |
| `GetAutomationControlType`, `GetClassName` | Say what kind of control this is. |
| `GetBoundingRectangle`, `GetClickablePoint` | Say where the control is on the screen. |
| `IsEnabled`, `IsOffscreen`, `IsKeyboardFocusable`, `HasKeyboardFocus` | Report the state of the control. |
| `GetParent`, `GetChildren` | Walk the tree of peers. |
| `SetFocus` | Moves keyboard focus to the control. |
| `GetPattern` | Returns the object that performs an action, or `null`. |
| `RaiseAutomationEvent`, `RaisePropertyChangedEvent`, `RaiseNotificationEvent` | Tell tools that something happened. |
| `ListenerExists` | Says whether anything wants an event, so you can skip the work. |
| `InvalidatePeer`, `ResetChildrenCache` | Say that the children changed. |

<details>
<summary><code>AutomationPeer</code> members</summary>

**Questions a tool asks**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetName` | method | `()` → `string` | The name read aloud. |
| `GetHelpText` | method | `()` → `string` | A longer hint. |
| `GetAutomationId` | method | `()` → `string` | A stable ID for tests. |
| `GetClassName` | method | `()` → `string` | The class of the control. |
| `GetAutomationControlType` | method | `()` → `AutomationControlType` | The kind of control. |
| `GetLocalizedControlType` | method | `()` → `string` | The kind as words for the user. |
| `GetItemType` | method | `()` → `string` | The kind of an item. |
| `GetItemStatus` | method | `()` → `string` | The state of an item. |
| `GetAcceleratorKey` | method | `()` → `string` | The shortcut key text. |
| `GetAccessKey` | method | `()` → `string` | The access key text. |
| `GetLabeledBy` | method | `()` → `AutomationPeer?` | The peer that labels this one, or `null`. |
| `GetHeadingLevel` | method | `()` → `AutomationHeadingLevel` | The heading level. The base answer is `None`. |
| `GetLiveSetting` | method | `()` → `AutomationLiveSetting` | How urgently to read changes. |
| `GetPositionInSet` | method | `()` → `int` | The position in a set. |
| `GetSizeOfSet` | method | `()` → `int` | The size of the set. |
| `GetOrientation` | method | `()` → `AutomationOrientation` | The direction of the control. |
| `GetBoundingRectangle` | method | `()` → `Rect` | The place on screen. |
| `GetClickablePoint` | method | `()` → `Point` | A point to click. |
| `IsEnabled` | method | `()` → `bool` | Whether it accepts input. |
| `IsOffscreen` | method | `()` → `bool` | Whether it is scrolled or clipped away. |
| `IsKeyboardFocusable` | method | `()` → `bool` | Whether it can take focus. |
| `HasKeyboardFocus` | method | `()` → `bool` | Whether it has focus. |
| `IsControlElement` | method | `()` → `bool` | Whether it is in the control view. |
| `IsContentElement` | method | `()` → `bool` | Whether it is in the content view. |
| `IsPassword` | method | `()` → `bool` | Whether it holds a password. |
| `IsRequiredForForm` | method | `()` → `bool` | Whether a form needs it. |
| `IsDialog` | method | `()` → `bool` | Whether it is a dialog. The base answer is `false`. |

**Tree and actions**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetParent` | method | `()` → `AutomationPeer?` | The parent peer. |
| `GetChildren` | method | `()` → `List<AutomationPeer>` | The child peers. |
| `GetControlledPeers` | method | `()` → `List<AutomationPeer>` | The peers this one controls. The base list is empty. |
| `GetPeerFromPoint` | method | `(Point point)` → `AutomationPeer?` | The deepest peer at a point, or `null`. |
| `GetPattern` | method | abstract `(PatternInterface patternInterface)` → `object?` | The object that performs an action, or `null`. Each peer supplies it. |
| `SetFocus` | method | `()` → `void` | Moves keyboard focus to the control. |
| `InvalidatePeer` | method | `()` → `void` | Says that the peer changed. |
| `ResetChildrenCache` | method | `()` → `void` | Does the same as `InvalidatePeer`. |
| `EventsSource` | property | `AutomationPeer?`, get and set | The peer that events are reported as. Default `null`, which means this peer. |

**Events**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RaiseAutomationEvent` | method | `(AutomationEvents eventId)` → `void` | Sends an event to tools. |
| `RaisePropertyChangedEvent` | method | `(AutomationProperty property, object oldValue, object newValue)` → `void` | Sends a changed property. Throws `ArgumentNullException` for a `null` property. |
| `RaiseNotificationEvent` | method | `(AutomationNotificationKind notificationKind, AutomationNotificationProcessing notificationProcessing, string displayString, string activityId)` → `void` | Sends a message to read aloud. |
| `RaiseAsyncContentLoadedEvent` | method | `(AsyncContentLoadedEventArgs args)` → `void` | Reports late content. Throws `ArgumentNullException` for `null`. Limit: the progress values in the data are not sent, only the event. |
| `ListenerExists` | method | static `(AutomationEvents eventId)` → `bool` | Says whether anything wants an event. |

**For derived peers**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsHwndHost` | property | protected `bool`, get | Says that the peer hosts a native window. Default `false`. |
| `PeerFromProvider` | method | protected `(IRawElementProviderSimple provider)` → `AutomationPeer?` | The peer behind a provider, or `null`. |
| `ProviderFromPeer` | method | protected `(AutomationPeer peer)` → `IRawElementProviderSimple?` | The provider for a peer. Throws `ArgumentNullException` for `null`. |

</details>

`GetPattern` takes a `PatternInterface` value and returns a provider for that [pattern](../platform/accessibility.md). A provider is an object that implements one of the interfaces in [`System.Windows.Automation.Provider`](system-windows-automation.md#provider-interfaces). The **Patterns** in the tables below name them.

Each `Get...` method calls a protected method with the same name plus `Core`, such as `GetNameCore`. Override the `Core` method to change the answer.

To get the peer of an element, call `UIElementAutomationPeer.CreatePeerForElement`. It creates the peer if there is none. `FromElement` only returns a peer that already exists.

```csharp
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

var peer = UIElementAutomationPeer.CreatePeerForElement(SaveButton);
if (peer?.GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke)
{
    invoke.Invoke();
}
```

> [!WARNING]
> **Watch out: `Invoke` runs at once.** WPF queues the click and returns. RPF's button and menu item peers run it before `Invoke` returns. If the click opens a dialog, your call waits until the dialog closes.

> [!NOTE]
> **Call peers on the UI thread.** Actions on a disabled control throw `ElementNotEnabledException`.

## Base peers

Use these as the start of your own peer. An item peer describes one data item in a list, even when no control exists for that item yet.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationPeer` | abstract class | The root of all peers. | See the shared members above. |
| `UIElementAutomationPeer` | class | Describes any `UIElement`. | `Owner`, `CreatePeerForElement`, `FromElement` |
| `FrameworkElementAutomationPeer` | class | Describes any `FrameworkElement`. Derive custom control peers from this. | `Owner` |
| `ContentElementAutomationPeer` | class | Describes a `ContentElement`, which is content without its own visual. | `Owner`, `CreatePeerForElement`, `FromElement` |
| `FrameworkContentElementAutomationPeer` | class | Describes a `FrameworkContentElement`, such as a piece of a document. | `Owner` |
| `UIElement3DAutomationPeer` | class | Describes a 3D element such as `ModelUIElement3D`. | `Owner`, `CreatePeerForElement`, `FromElement` |
| `GenericRootAutomationPeer` | class | Describes the root of a tree that has no peer of its own, as a pane. | `Owner` |
| `ItemsControlAutomationPeer` | abstract class | Describes a control that shows a collection of items. | Patterns: item container, scroll. `FindOrCreateItemAutomationPeer`, `IsVirtualized` (default `false`) |
| `ItemAutomationPeer` | abstract class | Describes one data item in such a control. | Patterns: virtualized item. `Item` (the data item) |
| `SelectorAutomationPeer` | abstract class | Describes a control where the user selects items. | Patterns: selection. `GetSelection`, `CanSelectMultiple` and `IsSelectionRequired` (both default `false`) |
| `SelectorItemAutomationPeer` | abstract class | Describes one item that can be selected. | Patterns: selection item |
| `RangeBaseAutomationPeer` | class | Describes a `RangeBase`, which is a control with a number between two limits. | Patterns: range value. `Minimum`, `Maximum`, `SmallChange`, `LargeChange`, `SetValue` (throws `ElementNotEnabledException` or `ArgumentOutOfRangeException`) |
| `ButtonBaseAutomationPeer` | abstract class | Describes a `ButtonBase`, the base of all buttons. | Shared members only |
| `TextAutomationPeer` | abstract class | Describes an element that shows text. | `RaiseActiveTextPositionChangedEvent` (tells tools the reading place jumped) |
| `ContentTextAutomationPeer` | abstract class | Describes a content element that shows text. | `RaiseActiveTextPositionChangedEvent` |

A peer also inherits the patterns of its base peer. For example, a peer based on `ItemsControlAutomationPeer` supports the item container and scroll patterns, even if its row says "Shared members".

Items that are scrolled out of view may have no control yet. See [virtualization](../controls/virtualization.md).

## Windows, containers and content

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WindowAutomationPeer` | class | Describes a [`Window`](../controls/window.md). | Patterns: window, transform |
| `NavigationWindowAutomationPeer` | class | Describes a `NavigationWindow`. | Shared members |
| `FrameAutomationPeer` | class | Describes a [`Frame`](../controls/frame-and-page.md). | Shared members |
| `UserControlAutomationPeer` | class | Describes a [`UserControl`](../controls/user-control.md). | Shared members |
| `GroupBoxAutomationPeer` | class | Describes a [`GroupBox`](../controls/group-box.md). | Shared members |
| `GroupItemAutomationPeer` | class | Describes a `GroupItem`, the header and body of one group in a grouped list. | Patterns: expand and collapse (when the group has an expander) |
| `ExpanderAutomationPeer` | class | Describes an [`Expander`](../controls/expander.md). | Patterns: expand and collapse |
| `LabelAutomationPeer` | class | Describes a [`Label`](../controls/label.md). | Shared members |
| `ImageAutomationPeer` | class | Describes an [`Image`](../controls/image.md). | Shared members |
| `MediaElementAutomationPeer` | class | Describes a [`MediaElement`](../controls/media-element.md). | Shared members |
| `Viewport3DAutomationPeer` | class | Describes a [`Viewport3D`](../controls/viewport-3d.md). | Shared members |
| `InkCanvasAutomationPeer` | class | Describes an [`InkCanvas`](../controls/ink-canvas.md). | Shared members |
| `InkPresenterAutomationPeer` | class | Describes an `InkPresenter`, which draws saved ink strokes. | Shared members |

> [!IMPORTANT]
> **Limit: window automation is simple on the portable backend.** A window always reports that it is ready for input. `WaitForInputIdle` returns `true` at once. Rotating a window throws `InvalidOperationException`.

## Buttons and toggles

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ButtonAutomationPeer` | class | Describes a [`Button`](../controls/button.md). | Patterns: invoke |
| `RepeatButtonAutomationPeer` | class | Describes a [`RepeatButton`](../controls/repeat-button.md). | Patterns: invoke |
| `ToggleButtonAutomationPeer` | class | Describes a [`ToggleButton`](../controls/toggle-button.md). | Patterns: toggle. `ToggleState` |
| `CheckBoxAutomationPeer` | class | Describes a [`CheckBox`](../controls/check-box.md). | Patterns: toggle |
| `RadioButtonAutomationPeer` | class | Describes a [`RadioButton`](../controls/radio-button.md). | Patterns: selection item, toggle. `IsSelected`, `Select`, `AddToSelection`, `RemoveFromSelection` (throws `InvalidOperationException` when selected), `SelectionContainer` (`null`) |
| `ThumbAutomationPeer` | class | Describes a [`Thumb`](../controls/thumb.md), the part you drag. | Shared members |
| `GridSplitterAutomationPeer` | class | Describes a [`GridSplitter`](../controls/grid-splitter.md). | Patterns: transform |
| `HyperlinkAutomationPeer` | class | Describes a [`Hyperlink`](../controls/hyperlink.md). | Patterns: invoke |

## Text

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextBlockAutomationPeer` | class | Describes a [`TextBlock`](../controls/text-block.md). | Patterns: text |
| `TextBoxAutomationPeer` | class | Describes a [`TextBox`](../controls/text-box.md). | Patterns: value, text, scroll. `SetValue` (throws `ElementNotEnabledException`, `InvalidOperationException` when read-only, or `ArgumentNullException`) |
| `PasswordBoxAutomationPeer` | class | Describes a [`PasswordBox`](../controls/password-box.md). | Patterns: value, text, scroll |
| `RichTextBoxAutomationPeer` | class | Describes a [`RichTextBox`](../controls/rich-text-box.md). | Patterns: text, scroll |

## Lists and selection

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ComboBoxAutomationPeer` | class | Describes a [`ComboBox`](../controls/combo-box.md). | Patterns: selection, expand and collapse, value (editable only) |
| `ListBoxAutomationPeer` | class | Describes a [`ListBox`](../controls/list-box.md). | Patterns: selection |
| `ListBoxItemAutomationPeer` | class | Describes one data item in a list box. | Patterns: selection item, scroll item |
| `ListBoxItemWrapperAutomationPeer` | class | Describes the `ListBoxItem` control that shows an item. | Shared members |
| `ListViewAutomationPeer` | class | Describes a [`ListView`](../controls/list-view.md). | Patterns: selection. `ViewAutomationPeer` (the peer of the view) |
| `IViewAutomationPeer` | interface | Lets the view of a list view change how the list is described. | `GetAutomationControlType`, `GetPattern`, `GetChildren`, `CreateItemAutomationPeer`, `ItemsChanged`, `ViewDetached` |
| `GridViewAutomationPeer` | class | Describes the `GridView` columns of a list view. | Patterns: grid, table |
| `GridViewItemAutomationPeer` | class | Describes one row in a grid view. | Patterns: selection item, scroll item |
| `GridViewCellAutomationPeer` | class | Describes one cell in a grid view row. | Patterns: table item |
| `GridViewColumnHeaderAutomationPeer` | class | Describes a `GridViewColumnHeader`. | Patterns: invoke, transform |
| `GridViewHeaderRowPresenterAutomationPeer` | class | Describes the row of grid view headers. | Shared members |

## Tabs and trees

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TabControlAutomationPeer` | class | Describes a [`TabControl`](../controls/tab-control.md). | Patterns: selection |
| `TabItemAutomationPeer` | class | Describes one data item of a tab control. | Patterns: selection item |
| `TabItemWrapperAutomationPeer` | class | Describes the `TabItem` control that shows a tab. | Shared members |
| `TreeViewAutomationPeer` | class | Describes a [`TreeView`](../controls/tree-view.md). | Patterns: selection. `GetSelection`, `CanSelectMultiple`, `IsSelectionRequired` |
| `TreeViewItemAutomationPeer` | class | Describes a `TreeViewItem` control. | Patterns: expand and collapse (when it has children), scroll item, selection item. `Expand`, `Collapse`, `Select`, `AddToSelection`, `RemoveFromSelection` (each throws `ElementNotEnabledException` when disabled), `ExpandCollapseState`, `IsSelected`, `SelectionContainer` |
| `TreeViewDataItemAutomationPeer` | class | Describes one data item of a tree view. | Patterns: expand and collapse, scroll item, selection item. `ParentDataItemAutomationPeer` |

## Menus, toolbars and status bars

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MenuAutomationPeer` | class | Describes a [`Menu`](../controls/menu.md). | Shared members |
| `ContextMenuAutomationPeer` | class | Describes a [`ContextMenu`](../controls/context-menu.md). | Shared members |
| `MenuItemAutomationPeer` | class | Describes a `MenuItem`. | Patterns: invoke, toggle, expand and collapse |
| `SeparatorAutomationPeer` | class | Describes a [`Separator`](../controls/separator.md). | Shared members |
| `ToolBarAutomationPeer` | class | Describes a [`ToolBar`](../controls/tool-bar.md). | Shared members |
| `ToolTipAutomationPeer` | class | Describes a [`ToolTip`](../controls/tool-tip.md). | Shared members |
| `StatusBarAutomationPeer` | class | Describes a [`StatusBar`](../controls/status-bar.md). | Shared members |
| `StatusBarItemAutomationPeer` | class | Describes a `StatusBarItem`. | Shared members |

A menu item supports invoke, toggle or expand only when its kind fits. An item with a submenu expands, and it does not invoke.

## Ranges and scrolling

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SliderAutomationPeer` | class | Describes a [`Slider`](../controls/slider.md). | Patterns: range value |
| `ProgressBarAutomationPeer` | class | Describes a [`ProgressBar`](../controls/progress-bar.md). | Patterns: range value (not while indeterminate) |
| `ScrollBarAutomationPeer` | class | Describes a [`ScrollBar`](../controls/scroll-bar.md). | Patterns: range value |
| `ScrollViewerAutomationPeer` | class | Describes a [`ScrollViewer`](../controls/scroll-viewer.md). | Patterns: scroll |

## Calendar and date picker

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CalendarAutomationPeer` | class | Describes a [`Calendar`](../controls/calendar.md). | Patterns: selection, table, multiple view, item container |
| `CalendarButtonAutomationPeer` | class | Describes a button inside a calendar. | Shared members |
| `DateTimeAutomationPeer` | class | Describes one day, month or year in a calendar. The calendar creates it. | Patterns: invoke, selection item, table item, virtualized item |
| `DatePickerAutomationPeer` | class | Describes a [`DatePicker`](../controls/date-picker.md). | Patterns: expand and collapse, value |

> [!WARNING]
> **Watch out: hidden dates.** A date that the calendar does not show has no bounds and counts as offscreen. Some of its members throw `ElementNotAvailableException`. RPF also exposes no column headers for a date.

## Data grid

See [`DataGrid`](../controls/data-grid.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataGridAutomationPeer` | class | Describes a `DataGrid`. | Patterns: grid, selection, table |
| `DataGridItemAutomationPeer` | class | Describes one data item, shown as a row. | Patterns: invoke (editable grid), scroll item, selection item (row selection), selection, item container |
| `DataGridRowAutomationPeer` | class | Describes a `DataGridRow` control. | Shared members |
| `DataGridRowHeaderAutomationPeer` | class | Describes the header at the start of a row. | Shared members |
| `DataGridCellAutomationPeer` | class | Describes a `DataGridCell` control. | Shared members |
| `DataGridCellItemAutomationPeer` | class | Describes one cell of a data item in one column. | Patterns: invoke (editable cell), value, selection item (cell selection), grid item, table item, scroll item, virtualized item |
| `DataGridColumnHeadersPresenterAutomationPeer` | class | Describes the row of column headers. | Shared members |
| `DataGridColumnHeaderAutomationPeer` | class | Describes a `DataGridColumnHeader` control. | Shared members |
| `DataGridColumnHeaderItemAutomationPeer` | class | Describes the header of one column. | Patterns: invoke, scroll item, transform |
| `DataGridDetailsPresenterAutomationPeer` | class | Describes the extra details area under a row. | Shared members |

## Documents

See [Documents](../documents/README.md) and [Document viewers](../controls/document-viewers.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DocumentAutomationPeer` | class | Describes a `FlowDocument`, `FixedDocument` or `FixedDocumentSequence`. | Patterns: text |
| `TextElementAutomationPeer` | class | Describes a piece of document text, such as a run or paragraph. | Shared members |
| `TableAutomationPeer` | class | Describes a `Table` in a document. | Patterns: grid |
| `TableCellAutomationPeer` | class | Describes a `TableCell`. | Patterns: grid item |
| `FixedPageAutomationPeer` | class | Describes one `FixedPage`, a page with a fixed layout. | Shared members |
| `DocumentPageViewAutomationPeer` | class | Describes a `DocumentPageView`, which shows one page. | Shared members |
| `DocumentViewerBaseAutomationPeer` | class | Describes a viewer that shows pages. | Patterns: text |
| `DocumentViewerAutomationPeer` | class | Describes a `DocumentViewer`. | Patterns: text, scroll |
| `FlowDocumentPageViewerAutomationPeer` | class | Describes a `FlowDocumentPageViewer`. | Patterns: text |
| `FlowDocumentReaderAutomationPeer` | class | Describes a `FlowDocumentReader`. | Patterns: multiple view |
| `FlowDocumentScrollViewerAutomationPeer` | class | Describes a `FlowDocumentScrollViewer`. | Patterns: text, scroll |

## Ribbon

A [ribbon](../controls/ribbon.md) is a toolbar with tabs and groups. Its peers live in the `RPF.Ribbon` assembly. Peers with `Data` in the name describe a data item. The others describe a control.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RibbonAutomationPeer` | class | Describes a `Ribbon`. | Patterns: selection, expand and collapse. `Expand` and `Collapse` set `IsMinimized`; `ExpandCollapseState` reads it |
| `RibbonTitleAutomationPeer` | class | Describes the title area of the ribbon. | Shared members |
| `RibbonControlAutomationPeer` | class | Describes a `RibbonControl`. | Shared members |
| `RibbonControlDataAutomationPeer` | class | Describes a data item in a group or toolbar. | Patterns of the control that shows the item |
| `RibbonTabAutomationPeer` | class | Describes a `RibbonTab`. | Shared members |
| `RibbonTabDataAutomationPeer` | class | Describes the data item of one tab. | Patterns: selection item, scroll item, expand and collapse (ribbon minimized) |
| `RibbonTabHeaderAutomationPeer` | class | Describes a `RibbonTabHeader`. | Shared members |
| `RibbonTabHeaderDataAutomationPeer` | class | Describes the data item of one tab header. | Shared members |
| `RibbonTabHeaderItemsControlAutomationPeer` | class | Describes the strip of tab headers. | Shared members |
| `RibbonContextualTabGroupAutomationPeer` | class | Describes a `RibbonContextualTabGroup`, a set of tabs that appears only sometimes. | Shared members |
| `RibbonContextualTabGroupDataAutomationPeer` | class | Describes the data item of one such set. | Patterns: invoke |
| `RibbonContextualTabGroupItemsControlAutomationPeer` | class | Describes the strip of contextual tab group headers. | Shared members |
| `RibbonGroupAutomationPeer` | class | Describes a `RibbonGroup`. | Shared members |
| `RibbonGroupDataAutomationPeer` | class | Describes the data item of one group. | Patterns: scroll item, expand and collapse (group collapsed) |
| `RibbonGroupHeaderAutomationPeer` | class | Describes the header of a group. | Shared members |
| `RibbonControlGroupAutomationPeer` | class | Describes a `RibbonControlGroup`. | Shared members |
| `RibbonButtonAutomationPeer` | class | Describes a `RibbonButton`. | Patterns: invoke |
| `RibbonToggleButtonAutomationPeer` | class | Describes a `RibbonToggleButton`. | Patterns: toggle |
| `RibbonCheckBoxAutomationPeer` | class | Describes a `RibbonCheckBox`. | Patterns: toggle |
| `RibbonRadioButtonAutomationPeer` | class | Describes a `RibbonRadioButton`. | Patterns: selection item, toggle |
| `RibbonTextBoxAutomationPeer` | class | Describes a `RibbonTextBox`. | Patterns: value, invoke |
| `RibbonMenuButtonAutomationPeer` | class | Describes a `RibbonMenuButton`. | Patterns: expand and collapse (when it has items), transform (resizable and open) |
| `RibbonSplitButtonAutomationPeer` | class | Describes a `RibbonSplitButton`, a button with a menu arrow. | Patterns: toggle (if checkable) or invoke, expand and collapse |
| `RibbonComboBoxAutomationPeer` | class | Describes a `RibbonComboBox`. | Patterns: value, expand and collapse. `SetValue` (throws `ElementNotEnabledException` or `ArgumentNullException`) |
| `RibbonApplicationMenuAutomationPeer` | class | Describes the `RibbonApplicationMenu`, the main menu of the ribbon. | Patterns: expand and collapse |
| `RibbonContextMenuAutomationPeer` | class | Describes a `RibbonContextMenu`. | Shared members |
| `RibbonMenuItemAutomationPeer` | class | Describes a `RibbonMenuItem`. | Shared members |
| `RibbonMenuItemDataAutomationPeer` | class | Describes the data item of one menu item. | Patterns: invoke, toggle, expand and collapse, transform |
| `RibbonSeparatorAutomationPeer` | class | Describes a `RibbonSeparator`. | Shared members |
| `RibbonGalleryAutomationPeer` | class | Describes a `RibbonGallery`, a grid of choices in a drop-down. | Patterns: selection |
| `RibbonGalleryCategoryAutomationPeer` | class | Describes a `RibbonGalleryCategory`. | Shared members |
| `RibbonGalleryCategoryDataAutomationPeer` | class | Describes the data item of one category. | Patterns: scroll item |
| `RibbonGalleryItemAutomationPeer` | class | Describes a `RibbonGalleryItem`. | Shared members |
| `RibbonGalleryItemDataAutomationPeer` | class | Describes the data item of one gallery choice. | Patterns: selection item, scroll item. `ParentCategoryDataAutomationPeer` |
| `RibbonQuickAccessToolBarAutomationPeer` | class | Describes the `RibbonQuickAccessToolBar`, the small row of favorite commands. | Patterns: expand and collapse (when items overflow). `Expand`, `Collapse` (throw `InvalidOperationException` with no overflow), `ExpandCollapseState` |
| `RibbonToolTipAutomationPeer` | class | Describes a `RibbonToolTip`. | Shared members |
| `RibbonTwoLineTextAutomationPeer` | class | Describes `RibbonTwoLineText`, a label that can wrap to two lines. | Shared members |

## Supporting types

These types are the values that peers use.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AutomationControlType` | enum | Says what kind of control a peer is. | See the values below. |
| `AutomationEvents` | enum | Names the event that a peer raises. | See the values below. |
| `AutomationOrientation` | enum | Says which way a control lies. | Values: `None`, `Horizontal`, `Vertical` |
| `PatternInterface` | enum | Names the pattern you ask `GetPattern` for. | See the values below. |
| `HostedWindowWrapper` | sealed class | Holds the handle of a native window. A peer returns one from `GetHostRawElementProviderCore` to include that window. | Constructor takes the handle |

A native window is a window that the operating system owns, outside RPF's drawing.

<details>
<summary><code>AutomationControlType</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Button` | value | `0` | A button. |
| `Calendar` | value | `1` | A calendar. |
| `CheckBox` | value | `2` | A check box. |
| `ComboBox` | value | `3` | A drop-down list. |
| `Edit` | value | `4` | A text box. |
| `Hyperlink` | value | `5` | A link. |
| `Image` | value | `6` | A picture. |
| `ListItem` | value | `7` | A list entry. |
| `List` | value | `8` | A list. |
| `Menu` | value | `9` | A menu. |
| `MenuBar` | value | `10` | A menu bar. |
| `MenuItem` | value | `11` | A menu entry. |
| `ProgressBar` | value | `12` | A progress bar. |
| `RadioButton` | value | `13` | A radio button. |
| `ScrollBar` | value | `14` | A scroll bar. |
| `Slider` | value | `15` | A slider. |
| `Spinner` | value | `16` | A number box with arrows. |
| `StatusBar` | value | `17` | A status bar. |
| `Tab` | value | `18` | A tab control. |
| `TabItem` | value | `19` | One tab. |
| `Text` | value | `20` | Static text. |
| `ToolBar` | value | `21` | A toolbar. |
| `ToolTip` | value | `22` | A hint box. |
| `Tree` | value | `23` | A tree view. |
| `TreeItem` | value | `24` | A tree node. |
| `Custom` | value | `25` | None of the others. |
| `Group` | value | `26` | A group of controls. |
| `Thumb` | value | `27` | A part you drag. |
| `DataGrid` | value | `28` | A data grid. |
| `DataItem` | value | `29` | A row of data. |
| `Document` | value | `30` | A document. |
| `SplitButton` | value | `31` | A button with a menu arrow. |
| `Window` | value | `32` | A window. |
| `Pane` | value | `33` | A region. |
| `Header` | value | `34` | A header row or column. |
| `HeaderItem` | value | `35` | One header. |
| `Table` | value | `36` | A table. |
| `TitleBar` | value | `37` | A title bar. |
| `Separator` | value | `38` | A divider. |

</details>

<details>
<summary><code>AutomationEvents</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ToolTipOpened` | value | `0` | A tool tip opened. |
| `ToolTipClosed` | value | `1` | A tool tip closed. |
| `MenuOpened` | value | `2` | A menu opened. |
| `MenuClosed` | value | `3` | A menu closed. |
| `AutomationFocusChanged` | value | `4` | Focus moved. |
| `InvokePatternOnInvoked` | value | `5` | A control was clicked. |
| `SelectionItemPatternOnElementAddedToSelection` | value | `6` | An item joined the selection. |
| `SelectionItemPatternOnElementRemovedFromSelection` | value | `7` | An item left the selection. |
| `SelectionItemPatternOnElementSelected` | value | `8` | An item became the selection. |
| `SelectionPatternOnInvalidated` | value | `9` | The selection changed a lot. |
| `TextPatternOnTextSelectionChanged` | value | `10` | The text selection changed. |
| `TextPatternOnTextChanged` | value | `11` | The text changed. |
| `AsyncContentLoaded` | value | `12` | Late content arrived. |
| `PropertyChanged` | value | `13` | A property changed. |
| `StructureChanged` | value | `14` | The tree changed. |
| `InputReachedTarget` | value | `15` | The awaited input reached its element. |
| `InputReachedOtherElement` | value | `16` | The input went elsewhere. |
| `InputDiscarded` | value | `17` | The input was thrown away. |
| `LiveRegionChanged` | value | `18` | A live region changed. |
| `Notification` | value | `19` | A message to read aloud. |
| `ActiveTextPositionChanged` | value | `20` | The reading place in text jumped. |

</details>

<details>
<summary><code>PatternInterface</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Invoke` | value | `0` | Click. |
| `Selection` | value | `1` | Read the selection. |
| `Value` | value | `2` | Read or set text. |
| `RangeValue` | value | `3` | Read or set a number. |
| `Scroll` | value | `4` | Scroll a container. |
| `ScrollItem` | value | `5` | Scroll an item into view. |
| `ExpandCollapse` | value | `6` | Open or close. |
| `Grid` | value | `7` | Read by row and column. |
| `GridItem` | value | `8` | One cell. |
| `MultipleView` | value | `9` | Switch views. |
| `Window` | value | `10` | Control a window. |
| `SelectionItem` | value | `11` | Select one item. |
| `Dock` | value | `12` | Dock to a side. |
| `Table` | value | `13` | A grid with headers. |
| `TableItem` | value | `14` | A cell with headers. |
| `Toggle` | value | `15` | Switch states. |
| `Transform` | value | `16` | Move, resize or rotate. |
| `Text` | value | `17` | Read text. |
| `ItemContainer` | value | `18` | Find items in a long list. |
| `VirtualizedItem` | value | `19` | Create a hidden item. |
| `SynchronizedInput` | value | `20` | Watch the next input. |

</details>
