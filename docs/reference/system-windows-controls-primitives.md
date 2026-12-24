# System.Windows.Controls.Primitives

[Docs](../README.md) > [API reference](README.md) > System.Windows.Controls.Primitives

`System.Windows.Controls.Primitives` holds the building blocks of controls: base classes, and the parts that control templates are made from. You use some directly, such as `Popup` and `RepeatButton`. Others matter when you [write a custom control](../controls/custom-controls.md) or restyle one. The finished controls are in [System.Windows.Controls](system-windows-controls.md). Members that follow a naming pattern are explained once in [member conventions](member-conventions.md).

> [!NOTE]
> **Only some types work in XAML.** The portable XAML compiler accepts `Popup`, `RepeatButton`, `Thumb`, `ScrollBar` and `UniformGrid` from this namespace. Create other types in C#.

## How to read the member tables

Each table gives the type or signature, the default value and the exceptions of a member. Two rules apply to every element, so the rows do not repeat them:

- Setting a value that a property does not accept throws `ArgumentException`.
- Reading or setting a property from another thread than the element's UI thread throws `InvalidOperationException`.

## Buttons

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ButtonBase` | abstract class | Is the base of everything you can click. | `Click`, `Command`, `CommandParameter`, `CommandTarget` (the element the command acts on), `IsPressed`, `ClickMode` |
| `RepeatButton` | class | Clicks again and again while held down. See [RepeatButton](../controls/repeat-button.md). | `Delay`, `Interval` |
| `ToggleButton` | class | Stays pressed until clicked again. See [ToggleButton](../controls/toggle-button.md). | `IsChecked`, `IsThreeState`, `Checked`, `Unchecked`, `Indeterminate` |

<details>
<summary>Button members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Command`, `CommandParameter`, `CommandTarget` | property | `ICommand`, `object`, `IInputElement` | On `ButtonBase`, the command to run, its value and its target. The default of each is `null`. |
| `Delay` | property | `int` | On `RepeatButton`, milliseconds before the first repeat. The default follows the keyboard delay setting, from `250` to `1000`. |
| `Interval` | property | `int` | On `RepeatButton`, milliseconds between repeats. The default follows the keyboard speed setting, from `33` to `400`. |
| `IsThreeState` | property | `bool` | On `ToggleButton`, allows a third, undecided state. The default is `false`. |

</details>

## Selecting and menus

The user picks items in a [selector](../controls/selector.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Selector` | abstract class | Is the base of list controls that have a selection. See [selection](../controls/selector.md). | `SelectedItem`, `SelectedIndex`, `SelectedValue`, `SelectedValuePath`, `SelectionChanged` |
| `MultiSelector` | abstract class | Is the base of controls that select several items. | `SelectedItems`, `SelectAll`, `UnselectAll` |
| `MenuBase` | abstract class | Is the base of `Menu` and `ContextMenu`. | `ItemContainerTemplateSelector`, `UsesItemContainerTemplate`, `HandleMouseButton` (protected, handles a mouse press or release on an item) |
| `StatusBar` | class | Shows a strip of short facts. See [StatusBar](../controls/status-bar.md). | `Items` |
| `StatusBarItem` | class | Holds one entry of a status bar. | `Content` |

> [!WARNING]
> **Watch out: `MultiSelector.SelectAll()` needs multiple selection.** A control that allows one item throws `NotSupportedException`.

<details>
<summary><code>Selector</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SelectedItem` | property | `object?` | The selected item. Default: `null`. |
| `SelectedIndex` | property | `int` | The position of the selected item. Default: `-1`, which means none. |
| `SelectedValue`, `SelectedValuePath` | property | `SelectedValue`: `object?`<br>`SelectedValuePath`: `string` | A value taken from the selected item, and the property it comes from. |
| `IsSynchronizedWithCurrentItem` | property | `bool?` | Keeps the selection equal to the current item of the collection view. Default: `null`, which lets the control decide. |
| `SelectionChanged` | event | `SelectionChangedEventHandler` | The selection changed. |
| `GetIsSelected`, `SetIsSelected` | method | `GetIsSelected`: `(DependencyObject element)` returns `bool`<br>`SetIsSelected`: `(DependencyObject element, bool isSelected)` | Read or set whether a container is selected. |
| `IsSelectedProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `GetIsSelectionActive` | method | `(DependencyObject element)` returns `bool` | Whether the selector holds the selection the user is working with. `null` throws `ArgumentNullException`. |
| `IsSelectionActiveProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `AddSelectedHandler`, `RemoveSelectedHandler`, `AddUnselectedHandler`, `RemoveUnselectedHandler` | method | `(DependencyObject element, RoutedEventHandler handler)` | Add or remove handlers for one item being selected or deselected. A `null` argument throws `ArgumentNullException`. |
| `SelectedEvent`, `UnselectedEvent` | field | `RoutedEvent` | Identifiers of those two events. |

</details>

<details>
<summary><code>MenuBase</code> and <code>StatusBar</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ItemContainerTemplateSelector` | property | `ItemContainerTemplateSelector` | Picks a container template. The default on `MenuBase` finds templates by data type. The default on `StatusBar` is `null`. |
| `UsesItemContainerTemplate` | property | `bool` | On `MenuBase`, builds items from container templates. The default is `false`. |

</details>

<details>
<summary><code>MultiSelector</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SelectedItems` | property | `IList`, read-only | The selected items. |
| `SelectAll` | method | `()` | Selects every item. Throws `NotSupportedException` when only one item may be selected. It throws `InvalidOperationException` when `Items.Contains` returns `false` for an item, for example through a custom view's `Contains` override. |
| `UnselectAll` | method | `()` | Clears the selection. It throws `InvalidOperationException` during the view's deferred refresh when `IsSynchronizedWithCurrentItem` is `true` and an item is selected. |
| `CanSelectMultipleItems` | property | `bool` | Protected. Whether several items may be selected. |
| `IsUpdatingSelectedItems` | property | `bool`, read-only | Protected. Whether a batch change is open. |
| `BeginUpdateSelectedItems` | method | `()` | Protected. Starts a batch change to `SelectedItems`. |
| `EndUpdateSelectedItems` | method | `()` | Protected. Ends the batch. Without a matching begin it throws `InvalidOperationException`. |

</details>

## Ranges, sliders and scroll bars

A range is a number between a smallest and a largest value.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RangeBase` | abstract class | Is the base of controls that hold a value in a range. | `Value`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`, `ValueChanged` |
| `ScrollBar` | class | Lets the user drag or click to move along a range. See [ScrollBar](../controls/scroll-bar.md). | `Orientation`, `ViewportSize`, `Scroll`, `LineUpCommand`, `PageDownCommand` |
| `Track` | class | Lays out the thumb and the two paging buttons of a scroll bar or slider. | `Thumb`, `IncreaseRepeatButton`, `DecreaseRepeatButton`, `ValueFromPoint`, `ValueFromDistance` (the value change for a drag distance) |
| `Thumb` | class | Is a handle the user can drag. See [Thumb](../controls/thumb.md). | `DragStarted`, `DragDelta`, `DragCompleted`, `IsDragging`, `CancelDrag` |
| `TickBar` | class | Draws tick marks beside a slider. | `TickFrequency` (default `1`), `Ticks`, `Placement` (default `Top`), `Fill`, `IsDirectionReversed`, `ReservedSpace` (room left at the ends), `IsSelectionRangeEnabled`, `SelectionStart`, `SelectionEnd` |
| `TickBarPlacement` | enum | Picks the side where a `TickBar` draws. | Values: `Left`, `Top`, `Right`, `Bottom` |
| `TickPlacement` | enum | Picks where a [Slider](../controls/slider.md) shows ticks. | Values: `None`, `TopLeft`, `BottomRight`, `Both` |
| `AutoToolTipPlacement` | enum | Picks where a slider shows its value hint. | Values: `None`, `TopLeft`, `BottomRight` |

> [!WARNING]
> **Watch out: one button, one end.** A `Track` throws `NotSupportedException` if one button is set as both `IncreaseRepeatButton` and `DecreaseRepeatButton`.

<details>
<summary><code>ScrollBar</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Orientation` | property | `Orientation` | Lays the bar across or down. Default: `Vertical`. |
| `ViewportSize` | property | `double` | The size of the visible part, which sets the thumb size. Default: `0`. A negative or non-finite value throws `ArgumentException`. |
| `Track` | property | `Track?`, read-only | The track part of the template, or `null`. |
| `Scroll` | event | `ScrollEventHandler` | The user moved the bar. |
| `LineUpCommand`, `LineDownCommand`, `LineLeftCommand`, `LineRightCommand` | field | `RoutedCommand` | Move by one small step. |
| `PageUpCommand`, `PageDownCommand`, `PageLeftCommand`, `PageRightCommand` | field | `RoutedCommand` | Move by one large step. |
| `ScrollToTopCommand`, `ScrollToBottomCommand`, `ScrollToHomeCommand`, `ScrollToEndCommand` | field | `RoutedCommand` | Jump to the top, bottom, start or end. |
| `ScrollToLeftEndCommand`, `ScrollToRightEndCommand` | field | `RoutedCommand` | Jump to the left or right edge. |
| `ScrollToHorizontalOffsetCommand`, `ScrollToVerticalOffsetCommand` | field | `RoutedCommand` | Move to a given position. |
| `DeferScrollToHorizontalOffsetCommand`, `DeferScrollToVerticalOffsetCommand` | field | `RoutedCommand` | Move only the thumb while dragging, during deferred scrolling. |
| `ScrollHereCommand` | field | `RoutedCommand` | Moves to the clicked place, from the right-click menu. |

</details>

<details>
<summary><code>TickBar</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Minimum` | property | `double` | The value at the start of the ticks. The default is `0`. |
| `Maximum` | property | `double` | The value at the end of the ticks. The default is `100`. |

</details>

## Popups and placement

A popup is content that floats above the window. See [Popup](../controls/popup.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Popup` | class | Shows content in a floating area. | `IsOpen`, `Child`, `Placement`, `PlacementTarget`, `StaysOpen`, `Opened`, `Closed`, `PlacementRectangle` (area the popup is placed against), `HasDropShadow` (read-only, `true` when the system allows shadows and `AllowsTransparency` is `true`), `CreateRootPopup` (static, puts an element in a popup and copies its placement settings) |
| `PlacementMode` | enum | Says where a popup appears relative to its target. | Values: `Absolute`, `Relative`, `Bottom`, `Center`, `Right`, `AbsolutePoint`, `RelativePoint`, `Mouse`, `MousePoint`, `Left`, `Top`, `Custom` |
| `PopupAnimation` | enum | Says how a popup appears. | Values: `None`, `Fade`, `Slide`, `Scroll` |
| `CustomPopupPlacement` | struct | Holds one possible position for a custom placement. | `Point`, `PrimaryAxis` |
| `CustomPopupPlacementCallback` | delegate | Returns possible positions for `PlacementMode.Custom`. | Takes popup size, target size and offset, and returns positions |
| `PopupPrimaryAxis` | enum | Says which way a popup may slide to stay on screen. | Values: `None`, `Horizontal`, `Vertical` |

> [!WARNING]
> **Watch out: animation needs transparency.** `PopupAnimation` stays `None` unless `AllowsTransparency` is `true`.

<details>
<summary><code>Popup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowsTransparency` | property | `bool` | Lets the popup be see-through. The default is `false`. |
| `HasDropShadow` | property | `bool`, read-only | Whether a shadow is drawn. The default is `false`. |
| `PopupAnimation` | property | `PopupAnimation` | How the popup appears. The default is `None`. |
| `HorizontalOffset`, `VerticalOffset` | property | `double` | Shift the popup across or down. The default of each is `0`. |
| `PlacementRectangle` | property | `Rect` | The area the popup is placed against. The default is `Rect.Empty`. |
| `CreateRootPopup` | method | `(Popup popup, UIElement child)` | Static. Throws `InvalidOperationException` when the child already has a logical or visual parent. |

</details>

## Text input

See [TextBox](../controls/text-box.md) and [RichTextBox](../controls/rich-text-box.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextBoxBase` | abstract class | Is the base of text editing controls. | `IsReadOnly`, `AcceptsReturn`, `Undo`, `Redo`, `Copy`, `Paste`, `SelectAll`, `ScrollToEnd`, `TextChanged` |
| `DatePickerTextBox` | class | Is the text box inside a [date picker](../controls/date-picker.md). It shows a hint while empty. | Inherits from `TextBox` |

<details>
<summary><code>TextBoxBase</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsReadOnly` | property | `bool` | Stops the user from changing the text. Default: `false`. |
| `IsReadOnlyCaretVisible` | property | `bool` | Shows the text cursor in a read-only box. Default: `false`. |
| `AcceptsReturn` | property | `bool` | Lets Enter start a new line. Default: `false`. |
| `AcceptsTab` | property | `bool` | Lets Tab type a tab character. Default: `false`. |
| `AutoWordSelection` | property | `bool` | Makes dragging select whole words. Default: `false`. |
| `SpellCheck` | property | `SpellCheck`, read-only | The spelling settings of the control. |
| `CaretBrush` | property | `Brush` | The color of the text cursor. Default: `null`, which uses `Foreground`. |
| `SelectionBrush` | property | `Brush` | The color behind selected text. Default: the system highlight color. |
| `SelectionTextBrush` | property | `Brush` | The color of selected text. Default: the system highlight text color. |
| `SelectionOpacity` | property | `double` | How see-through the selection is. Default: `0.4`. |
| `IsSelectionActive` | property | `bool`, read-only | Whether the box has the selection the user is working with. |
| `IsInactiveSelectionHighlightEnabled` | property | `bool` | Keeps the selection highlighted when not active. Default: `false`. |
| `HorizontalScrollBarVisibility`, `VerticalScrollBarVisibility` | property | `ScrollBarVisibility` | When each scroll bar shows. Default: `Hidden`. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | The scroll position. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The size of all the text. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one line. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. |
| `ScrollToHome`, `ScrollToEnd` | method | `()` | Scroll to the start or end. |
| `ScrollToHorizontalOffset`, `ScrollToVerticalOffset` | method | `(double offset)` | Scroll to a position. `NaN` throws `ArgumentOutOfRangeException`. |
| `AppendText` | method | `(string textData)` | Adds text at the end. `null` throws `ArgumentNullException`. |
| `SelectAll` | method | `()` | Selects all the text. |
| `Copy`, `Cut`, `Paste` | method | `()` | Use the clipboard. |
| `IsUndoEnabled` | property | `bool` | Records changes so they can be undone. Default: `true`. |
| `UndoLimit` | property | `int` | The most changes kept. Default: `-1`, which means no limit. A value below `-1` throws `ArgumentException`. |
| `CanUndo`, `CanRedo` | property | `bool`, read-only | Whether there is a change to undo or redo. |
| `Undo`, `Redo` | method | `()` returns `bool` | Take back or repeat a change. Both throw `InvalidOperationException` while a change block is open. |
| `BeginChange`, `EndChange` | method | `()` | Group several changes into one undo step. `EndChange` without a begin throws `InvalidOperationException`. |
| `DeclareChangeBlock` | method | `()` returns `IDisposable` | Returns a block that groups changes until you dispose it. |
| `LockCurrentUndoUnit` | method | `()` | Stops later typing from joining the last undo step. |
| `TextChanged` | event | `TextChangedEventHandler` | The text changed. |
| `SelectionChanged` | event | `RoutedEventHandler` | The selection changed. |

</details>

## Dragging events

`Thumb` raises these events. An event data class holds the details of one event.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DragStartedEventArgs` | class | Gives where the drag began inside the handle. | `HorizontalOffset`, `VerticalOffset` |
| `DragStartedEventHandler` | delegate | Handles `DragStarted`. | Takes `object` and `DragStartedEventArgs` |
| `DragDeltaEventArgs` | class | Gives how far the pointer moved. | `HorizontalChange`, `VerticalChange` |
| `DragDeltaEventHandler` | delegate | Handles `DragDelta`. | Takes `object` and `DragDeltaEventArgs` |
| `DragCompletedEventArgs` | class | Gives the total movement and whether the drag was canceled. | `HorizontalChange`, `VerticalChange`, `Canceled` |
| `DragCompletedEventHandler` | delegate | Handles `DragCompleted`. | Takes `object` and `DragCompletedEventArgs` |

## Scrolling support

These types connect scroll bars to the content they move. See [ScrollViewer](../controls/scroll-viewer.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IScrollInfo` | interface | Lets your panel do its own scrolling inside a `ScrollViewer`. | `ExtentHeight`, `ViewportHeight`, `VerticalOffset`, `SetVerticalOffset`, `LineDown`, `MakeVisible`, `ScrollOwner` |
| `ScrollEventArgs` | class | Gives a `Scroll` handler the new value and the cause. | `NewValue`, `ScrollEventType` |
| `ScrollEventHandler` | delegate | Handles `Scroll`. | Takes `object` and `ScrollEventArgs` |
| `ScrollEventType` | enum | Says what caused a scroll. | Values: `EndScroll`, `First`, `LargeDecrement`, `LargeIncrement`, `Last`, `SmallDecrement`, `SmallIncrement`, `ThumbPosition`, `ThumbTrack` |
| `SelectiveScrollingGrid` | class | Is a grid whose parts can stay still in one direction while others scroll. | `SetSelectiveScrollingOrientation`, `SelectiveScrollingOrientationProperty` (identifier of that attached property) |
| `SelectiveScrollingOrientation` | enum | Says which way a part of that grid scrolls. | Values: `None`, `Horizontal`, `Vertical`, `Both` |

The `SelectiveScrollingOrientation` enum is in `System.Windows.Controls`. The data grid uses these two types for its frozen parts.

<details>
<summary><code>IScrollInfo</code> members</summary>

A scroll viewer calls these members on the panel that scrolls for it.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanHorizontallyScroll`, `CanVerticallyScroll` | property | `bool` | The viewer sets these to say which directions scroll. |
| `ScrollOwner` | property | `ScrollViewer` | The scroll viewer. Tell it when your sizes change. |
| `ExtentWidth`, `ExtentHeight` | property | `double`, read-only | The full size of the content. |
| `ViewportWidth`, `ViewportHeight` | property | `double`, read-only | The size of the visible area. |
| `HorizontalOffset`, `VerticalOffset` | property | `double`, read-only | The current scroll position. |
| `SetHorizontalOffset`, `SetVerticalOffset` | method | `(double offset)` | Scroll to a position. |
| `LineUp`, `LineDown`, `LineLeft`, `LineRight` | method | `()` | Scroll one small step. |
| `PageUp`, `PageDown`, `PageLeft`, `PageRight` | method | `()` | Scroll one visible area. |
| `MouseWheelUp`, `MouseWheelDown`, `MouseWheelLeft`, `MouseWheelRight` | method | `()` | Scroll for one mouse wheel notch. |
| `MakeVisible` | method | `(Visual visual, Rect rectangle)` returns `Rect` | Scroll until a child is in view, and return the visible rectangle. |

</details>

## Layout helpers

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `UniformGrid` | class | Places children in cells of equal size. See [UniformGrid](../controls/uniform-grid.md). | `Rows`, `Columns`, `FirstColumn` |
| `BulletDecorator` | class | Puts a bullet, such as a check box mark, beside content. | `Bullet`, `Background` |
| `ResizeGrip` | class | Shows the resize handle in a window corner. | None of its own |
| `LayoutInformation` | static class | Reports where layout put an element. | `GetLayoutSlot`, `GetLayoutClip`, `GetLayoutExceptionElement` |
| `TabPanel` | class | Arranges the headers of a `TabControl`. | None of its own |
| `ToolBarPanel` | class | Arranges the items of a tool bar. | None of its own |
| `ToolBarOverflowPanel` | class | Arranges the items that do not fit on a tool bar. | `WrapWidth` |

<details>
<summary>Layout helper members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Rows`, `Columns`, `FirstColumn` | property | `int` | On `UniformGrid`, the grid size and the first used column. The default of each is `0`, which means automatic for rows and columns. |
| `Background` | property | `Brush` | On `BulletDecorator`, the brush behind it. The default is `null`. |

</details>

## Document display

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DocumentViewerBase` | abstract class | Is the base of viewers that show pages. See [document viewers](../controls/document-viewers.md). | `Document`, `PageCount`, `MasterPageNumber`, `NextPage`, `GoToPage`, `Print` |
| `DocumentPageView` | class | Draws one page of a [paginated document](../documents/paginators.md). | `DocumentPaginator`, `PageNumber`, `Stretch`, `PageConnected` |

<details>
<summary><code>DocumentViewerBase</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Document` | property | `IDocumentPaginatorSource?` | The document to page through. Default: `null`. |
| `PageCount`, `MasterPageNumber` | property | `int`, read-only | How many pages there are, and the number of the current page. |
| `FirstPage`, `LastPage`, `NextPage`, `PreviousPage` | method | `()` | Move between pages. |
| `GoToPage` | method | `(int pageNumber)` | Moves to a page number. |
| `CanGoToPage`, `CanGoToNextPage`, `CanGoToPreviousPage` | method and property | `CanGoToPage`: `(int pageNumber)` returns `bool`<br>`CanGoToNextPage`, `CanGoToPreviousPage`: `bool`, read-only | Whether that move is possible. |
| `PageViews` | property | `ReadOnlyCollection<DocumentPageView>`, read-only | The page views the template shows. More than one master page view throws `ArgumentException`. |
| `PageViewsChanged` | event | `EventHandler?` | The set of page views changed. |
| `Print`, `CancelPrint` | method | `()` | Print the document, or stop printing. |
| `GetIsMasterPage`, `SetIsMasterPage` | method | `GetIsMasterPage`: `(DependencyObject element)` returns `bool`<br>`SetIsMasterPage`: `(DependencyObject element, bool value)` | Mark the page view that decides the page number. `null` throws `ArgumentNullException`. |
| `IsMasterPageProperty` | field | `DependencyProperty` | Identifier of that attached property. |
| `GetMasterPageView` | method | `()` returns `DocumentPageView?` | Protected. The master page view, or `null`. |
| `InvalidatePageViews` | method | `()` | Protected. Makes the viewer find its page views again. Throws `ArgumentException` when more than one page view is the master page. |
| `GetPageViewsCollection` | method | `(out bool changed)` returns `ReadOnlyCollection<DocumentPageView>` | Protected. Override it to supply your own page views. |

</details>

<details>
<summary><code>DocumentPageView</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DocumentPaginator` | property | `DocumentPaginator?` | The paginator that supplies the page. Default: `null`. |
| `PageNumber` | property | `int` | The page to draw, counted from zero. Default: `0`. |
| `DocumentPage` | property | `DocumentPage`, read-only | The page being drawn. |
| `Stretch` | property | `Stretch` | How the page fills the space. Default: `Uniform`. |
| `StretchDirection` | property | `StretchDirection` | Whether the page may grow, shrink or both. Default: `Both`. |
| `PageConnected`, `PageDisconnected` | event | `EventHandler?` | A page was attached to the view or removed. |
| `Dispose` | method | `()`<br>`(bool disposing)` | Protected. Releases the page. `IDisposable.Dispose` calls it. |
| `IsDisposed` | property | `bool`, read-only | Protected. Whether the view was disposed. |
| `GetService` | method | `(Type serviceType)` returns `object?` | Protected. Returns a service of the page. `null` throws `ArgumentNullException`. |

</details>

## Calendar parts

These types make up the built-in [Calendar](../controls/calendar.md) template.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CalendarItem` | class | Shows the month or year on screen. | `DayTitleTemplateResourceKey` |
| `CalendarButton` | class | Is a button for a month or a year. | `HasSelectedDays`, `IsInactive` |
| `CalendarDayButton` | class | Is the button for one day. | `IsToday`, `IsSelected`, `IsBlackedOut`, `IsInactive`, `IsHighlighted` |

## Data grid and grid view parts

These types make up the [DataGrid](../controls/data-grid.md) and [ListView](../controls/list-view.md) templates. You restyle them more often than you create them. They rely on [virtualization](../controls/virtualization.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataGridColumnHeader` | class | Is the header of a column. Users click it to sort. | `Column`, `SortDirection`, `DisplayIndex`, `IsFrozen`, `CanUserSort`, `SeparatorVisibility` (shows the line beside the header), `ColumnFloatingHeaderStyleKey` and `ColumnHeaderDropSeparatorStyleKey` (resource keys of the styles used during a drag) |
| `DataGridColumnHeadersPresenter` | class | Lays out column headers and lets the user drag them. | None of its own |
| `DataGridRowHeader` | class | Is the marker at the start of a row. | `IsRowSelected`, `SeparatorBrush`, `SeparatorVisibility` |
| `DataGridRowsPresenter` | class | Lays out and virtualizes the rows. | None of its own |
| `DataGridCellsPresenter` | class | Lays out the cells of one row. | `Item` |
| `DataGridDetailsPresenter` | class | Shows the extra area under a row. | None of its own |
| `GridViewRowPresenterBase` | abstract class | Is the base of the row presenters of a `GridView`. | `Columns` |

<details>
<summary>Data grid and grid view part members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SeparatorBrush` | property | `Brush` | On the column and row headers, the color of the line. The default is `null`. |
| `SeparatorVisibility` | property | `Visibility` | On the column and row headers, shows that line. The default is `Visible`. |
| `Columns` | property | `GridViewColumnCollection` | On `GridViewRowPresenterBase`, the columns to lay out. The default is `null`. |

</details>

## Item generation and custom panels

These types are for writing your own panel that creates [item containers](../controls/items-control.md). Most apps never use them. See [virtualization](../controls/virtualization.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IItemContainerGenerator` | interface | Creates containers for a panel. | `StartAt`, `GenerateNext`, `PrepareItemContainer`, `Remove`, `RemoveAll`, `GeneratorPositionFromIndex` and `IndexFromGeneratorPosition` (convert between an item index and a generator position), `GetItemContainerGeneratorForPanel` (the generator that serves a panel) |
| `IRecyclingItemContainerGenerator` | interface | Adds reuse of containers. | `Recycle` |
| `GeneratorPosition` | struct | Points at a place among created and not yet created items. | `Index`, `Offset` |
| `GeneratorDirection` | enum | Says which way items are generated. | Values: `Forward`, `Backward` |
| `GeneratorStatus` | enum | Says how far container creation has got. | Values: `NotStarted`, `GeneratingContainers`, `ContainersGenerated`, `Error` |
| `ItemsChangedEventArgs` | class | Tells a panel which items changed. | `Action`, `Position`, `OldPosition`, `ItemCount`, `ItemUICount` |
| `ItemsChangedEventHandler` | delegate | Handles that change. | Takes `object` and `ItemsChangedEventArgs` |
| `IContainItemStorage` | interface | Stores values for items so they survive container reuse. | `StoreItemValue`, `ReadItemValue`, `ClearValue`, `Clear`, `ClearItemValue` (removes a stored value from one item) |
| `IHierarchicalVirtualizationAndScrollInfo` | interface | Lets a node with a header and child items report sizes to its parent panel. | `Constraints`, `HeaderDesiredSizes`, `ItemDesiredSizes`, `ItemsHost`, `MustDisableVirtualization` (the node cannot virtualize its children), `InBackgroundLayout` (the node is being laid out in the background) |

## See also

- [System.Windows.Controls](system-windows-controls.md)
- [Lists, data grid and virtualization](system-windows-controls-data-grid-and-lists.md)
- [Custom controls](../controls/custom-controls.md)
