# DataGrid: new item row, column reordering, row validation

This page describes what `DataGrid` does for adding rows, reordering columns by dragging their headers, freezing columns and validating a row. The sources follow WPF 11.0.0 (`DataGrid.cs`, `DataGridRow.cs`, `DataGridColumnHeadersPresenter.cs`, `DataGridColumnCollection.cs`).

## What works

### New item row

- `CanUserAddRows` is coerced as in WPF: it is false when the grid is read-only (`IsReadOnly`), disabled (`IsEnabled`), or when the view of the items cannot add an item (`IEditableCollectionView.CanAddNew`, which a fixed-size source such as an array never can). The coercion runs when the items source changes, when `IsReadOnly` or `IsEnabled` changes, and on the first measure.
- When the grid can add rows, it sets `NewItemPlaceholderPosition` of the view to `AtEnd` (it does not override `AtBeginning` that the application set), so the last item is `CollectionView.NewItemPlaceholder`. Its row has `DataGridRow.IsNewItem` true. Turning `CanUserAddRows` off sets the position to `None` again.
- Beginning an edit of a cell of the placeholder row (`BeginEdit`, F2, typing, a click that starts editing) raises `AddingNewItem` (only when the view supports `IEditableCollectionViewAddNewItem` and can add a new item; the handler can supply the item through `NewItem`), calls `AddNew` or `AddNewItem`, raises `InitializingNewItem`, hides the placeholder row (`Visibility.Collapsed`), makes the same column of the new row the current cell and starts the edit there. A selected placeholder is replaced by the new item in the selection. If `BeginningEdit` is canceled, the new item is canceled (`CancelNew`) and the placeholder becomes current again.
- Commit: `CommitEdit()`, Enter, Tab past the last cell of the new row and moving the current cell to another row all commit the row (`CommitNew`) and show the placeholder row again. Escape cancels the cell edit, a second Escape (or `CancelEdit()`) cancels the new item (`CancelNew`), shows the placeholder again and makes it the current item.
- `Delete` skips the placeholder.
- Keys while a cell or row is edited: Enter commits and moves down, Escape cancels, Tab and Shift+Tab move to the next or previous cell (wrapping to the next or previous row; when the row stays the same, the next cell enters edit mode). Tab at the last cell of the last row leaves the key unhandled.

### Display index and frozen columns

- Setting `DataGridColumn.DisplayIndex` moves the columns between the old and the new place (`DataGridColumnCollection`), raises `ColumnDisplayIndexChanged` for the column first and then for each shifted column, and throws `ArgumentOutOfRangeException` for an index that is not a position of the columns. Adding a column in the middle shifts the display indices above it, removing one closes the gap, and a removed column gets its default display index (-1) back.
- `FrozenColumnCount` is coerced to at most the number of columns and rejects negative values. `DataGridColumn.IsFrozen` is set for the first `FrozenColumnCount` columns in display order and follows moves.

### Column header drag reordering

- With `DataGrid.CanUserReorderColumns` and `DataGridColumn.CanUserReorder` true, pressing a header and moving the pointer more than `SystemParameters.MinimumHorizontalDragDistance` horizontally starts a drag: `ColumnHeaderDragStarted`, then the cancelable `ColumnReordering` (its event arguments carry `DragIndicator` and `DropLocationIndicator`, which the handler can replace), then `ColumnHeaderDragDelta` for each move.
- The presenter shows the floating header (a `DataGridColumnFloatingHeader` painted with a `VisualBrush` of the dragged header, default style key `DataGridColumnHeader.ColumnFloatingHeaderStyleKey`) following the pointer and the drop separator (`ColumnHeaderDropSeparatorStyleKey`) at the nearest border between headers. The styles come from `DataGridColumn.DragIndicatorStyle` (or `DataGrid.DragIndicatorStyle`) and `DataGrid.DropLocationIndicatorStyle`. Both are hidden while the pointer is more than two header heights above or below the headers.
- Releasing the button raises `ColumnHeaderDragCompleted` and then assigns `DisplayIndex` of the dragged column, which updates the other columns, and raises `ColumnReordered`. A column cannot cross the frozen boundary: a frozen column can only be dropped among the frozen columns and another column not among them (the drop does nothing otherwise, as in WPF).
- A drag suppresses the `Click` of the header, so it does not sort.
- Escape cancels a drag that is in progress (`ColumnHeaderDragCompleted` with `Canceled` true) and leaves the columns where they were. WPF does not cancel on Escape (it cancels only when the header loses the mouse capture); this is an RPF addition.
- After a move, the header and the cells of the rows are generated again in the new display order.

### Row validation

- `RowValidationErrorTemplate` of the grid is given to every row as `DataGridRow.ValidationErrorTemplate` when the grid value has a higher precedence than the value of the row (WPF's property transfer), so a local value of the grid wins over the template that the theme style gives the row. Clearing it brings the theme template back.
- Every realized row has an item binding group, as in WPF: the grid keeps `ItemBindingGroup` (it creates one with `SharesProposedValues` true when the application sets none) and `ItemsControl` gives each row a copy of it that shares its rules. `RowValidationRules` are added to the rules of that group, also for rows that exist when a rule is added or removed. Committing a text, hyperlink or combo box cell only validates the proposal (`BindingExpression.ValidateWithoutUpdate`): a value that a rule rejects keeps the cell and the row in edit mode, `CommitEdit` returns false, `Validation.HasError` of the row is true and the Aero2 row header shows the error template. A valid cell proposal does not reach the item. The row writes every proposal when it is committed (`BindingGroup.CommitEdit`), after the row rules saw every proposed value (`BindingGroup.GetValue` reads the proposals of cells that were committed earlier too). `IEditableObject.BeginEdit` is called when the row begins an edit, `EndEdit` when the commit succeeds and `CancelEdit` when the row is canceled. Escape restores every cell of the row, because the editing element that was replaced keeps its proposal in the group (the element is given the row item as its data context while it leaves, so that it can still write the proposal).
- `DataGrid.ItemsPanel` hosts the rows (the default panel is `DataGridRowsPresenter`) and `DataGridRow.ItemsPanel` is applied to the cells presenter by the Aero2 template.

### Horizontal scroll and column virtualization

- The headers and the cells of all rows share one horizontal offset (`DataGrid.HorizontalScrollOffset`, internal) taken from the scroll viewer of the grid template; `HorizontalScrollBarVisibility` decides whether the bar shows. Frozen columns stay at the left (the right in a right-to-left grid) while the other columns scroll under them and are clipped at the frozen boundary, `NonFrozenColumnsViewportHorizontalOffset` carries the width of the frozen columns, and the header presenter sets `CellsPanelActualWidth`.
- Star columns are distributed against the viewport width minus the frozen columns, and a grid whose columns are wider than the viewport scrolls. `ScrollIntoView(item, column)`, `BringIndexIntoView` of the cells panel and the keyboard navigation (`MoveCurrentCell` and the arrow keys) change the offset until the cell is inside the viewport, up to four layout passes because widths of columns that are not realized are estimated. Hit testing and the resize grips of the headers use the scrolled positions.
- Moving or hiding a column keeps the cell instances of the columns that stay: the cells of a realized row keep their instances in the new order and an edit that is in progress in a cell is not ended (tests `MovingAColumnKeepsTheRealizedCellsAndAnEditInProgress` and `HidingAColumnKeepsTheCellsOfTheOtherColumns`). The earlier note that a move regenerated the cells was stale.
- With `EnableColumnVirtualization` true, `DataGridCellsPanel` realizes only the columns that intersect the viewport, the frozen columns and the column of the current cell (so that an edit survives a scroll). The panel is a `VirtualizingPanel` that generates on demand, the header presenter follows the realized columns, `VirtualizingPanel.VirtualizationMode` selects whether the cells that leave the view are removed (`Standard`) or reused (`Recycling`), and cell selection is applied again when a cell is realized. Changing `EnableColumnVirtualization` at run time regenerates the cells and the headers. The automation peer of a cell that is not realized offers `VirtualizedItemPattern` (`Realize` scrolls it into view) and the row peer offers `ItemContainerPattern.FindItemByProperty`.
- The width of a column that was never realized is estimated with the average width of the columns that were, as WPF does.

### New item margin

- For a grouped grid, `NewItemMargin` is computed (WPF's value: the left space that the group headers take, so that the new item row lines up with the data rows). It is computed when grouping changes and when the grid is loaded, and stays zero for an ungrouped grid. A test compares it with the pixel offset of the first row in the scroll viewer.

### Automation

- The Scroll pattern of `DataGridAutomationPeer` comes from the scroll viewer of the grid template. `ItemsControlAutomationPeer` now searches for the scroll viewer between the items panel and the control, as WPF does, so `DataGridColumnHeadersPresenterAutomationPeer`, whose panel is not in a scroll viewer of its own, no longer reports the pattern of the grid's viewer.

### Cell provider connectivity

A window registers its automation root when it opens. A client can request that
root by handle or through desktop navigation. Until then, a row search and
`IGridProvider.GetItem` return null for valid cells. A manually constructed row
peer does not acquire the grid's connection by sharing an item or row wrapper.

Once connected, the grid's own row peer enumerates columns in order, including
columns outside the viewport. A foreign non-cell provider starts at the beginning.
A cell from a missing column ends the search. Zero enumerates cells. Supported
property IDs are 30003 (control type), 30005 (name), 30011 (automation ID) and
30079 (selection). Unsupported IDs raise `ArgumentException` before the connection
check. A provider can realize an offscreen cell through `IVirtualizedItemProvider`.

### Verification scope

On Windows Desktop 11.0.0 a hidden window hosted a grid with 100 rows, 40 columns
and both forms of virtualization enabled. Before the window received
`WM_GETOBJECT` for the UI Automation root, row searches and the last-column grid
lookup returned null. Afterward the canonical row enumerated 40 providers while
the manual peers returned none. The grid exposed the first cell of rows 0 and 99
through item-container navigation even with only seven direct grid children.
WPF retained some cached providers after content detachment. These checks cover
disconnected and connected lookup, leaving cached provider lifetime after
detachment and physical pointer interaction outside the comparison.

The RPF tests exercise standard and recycling virtualization, provider identity,
property filtering, offscreen lookup and explicit realization with a managed
window host. See the [lookup benchmark](../benchmarks/RPF.DataGridAutomation.Benchmarks/README.md)
for timings and profiling limits.

Windows x64 and Fedora 45 x64 passed all 101 selected grid and window tests
on .NET 11 with no skips. Fedora ran the portable test assemblies on its
Linux runtime. The native WPF comparison ran on Windows only.
