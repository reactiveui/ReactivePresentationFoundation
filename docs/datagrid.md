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
- `RowValidationRules` add their rules to a `BindingGroup` that the grid creates for each realized row that has none. Rules that are added or removed later reach the rows that exist. A text, hyperlink or combo box cell that is committed first lets the group validate the proposed value (the raw and converted stages; a rule that is set to `ConvertedProposedValue` reads the value with `BindingGroup.GetValue`), so a value that a rule rejects never reaches the source: `CommitEdit` returns false, the cell and the row stay in edit mode, `Validation.HasError` of the row is true and the Aero2 row header shows the error template. `CancelEdit` removes the error and restores the cell. A valid value is written when the cell is committed, and the group validates again when the row is committed.
- `DataGrid.ItemsPanel` hosts the rows (the default panel is `DataGridRowsPresenter`) and `DataGridRow.ItemsPanel` is applied to the cells presenter by the Aero2 template.

### Automation

- The Scroll pattern of `DataGridAutomationPeer` comes from the scroll viewer of the grid template. `ItemsControlAutomationPeer` now searches for the scroll viewer between the items panel and the control, as WPF does, so `DataGridColumnHeadersPresenterAutomationPeer`, whose panel is not in a scroll viewer of its own, no longer reports the pattern of the grid's viewer.

## What does not work

- Column virtualization is not implemented: `EnableColumnVirtualization` is stored and ignored, all cells and headers of the visible columns are realized. RPF's grid does not yet have the horizontal scroll model that WPF's virtualization is built on (frozen columns that stay in place while the rows scroll, `NonFrozenColumnsViewportHorizontalOffset`, the column headers following the horizontal offset).
- `DataGrid.ItemBindingGroup` is not applied to rows; only `RowValidationRules` create row binding groups. WPF always creates one with `SharesProposedValues` true and writes the values of all cells when the row is committed; RPF writes each cell when it is committed and uses the rules only to reject a value before that. A rule therefore sees the proposal of the cell that is committed, not the proposals of cells that were committed earlier.
- `NewItemMargin` is not computed (WPF computes a non-zero value only for grouped grids).
- Moving a column regenerates the cells of all realized rows instead of moving them, so an edit that is in progress in a cell ends.
- No test of this page drives physical pointer input or a window on Windows or macOS.

Verified on Linux. Not verified on Windows or macOS.
