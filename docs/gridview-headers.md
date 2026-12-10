# GridView column headers

The column headers of a `ListView` with a `GridView` behave as in WPF 11.0.0: a user resizes a column with the gripper, sizes it to its content with a double click, and reorders columns by dragging headers.

## What works

### Resizing and automatic width

- The thumb `PART_HeaderGripper` of a header resizes the column while it is dragged. The width never goes below zero. Escape, pressed on the items control, cancels the drag and restores the width the column had.
- A double click on the gripper sets `GridViewColumn.Width` to `double.NaN`. The column goes back to the measure state `Init`, forgets what it measured and takes the width of its widest header or cell again. When the width was already `NaN`, it is first set to `ActualWidth`, so that the width is measured anew.
- An automatic column passes through three states, as in WPF: `Init` (nothing measured), `Headered` (the header was measured) and `Data` (the cells were measured). Each header row presenter and each row presenter measures its children, records the width it saw per column (`DesiredWidthList`) and measures again after the layout pass (`LayoutUpdated`) when a recorded width differs. `GridViewColumn.ActualWidth` is brought up to date when the state changes, so it is final after the first layout update, not after the first measure.
- Rows count towards the width only while they are on the visible page: a row contributes when it and its item container have `Visibility.Visible` and, in a virtualizing list view that scrolls by items, when it lies in the viewport (with the 2 pixel tolerance WPF uses). WPF tests `IsVisible` instead; RPF measures the content of a window before the window marks it visible, so `IsVisible` would leave the cells out of the first measure.
- Once the header and the rows have been measured, an automatic column keeps its width until the width is set again, also when a wider item is added later, as in WPF.

### Reordering

- With `GridView.AllowsColumnReorder` true, pressing a header and moving more than 4 device independent pixels starts a drag. The header row presenter shows a floating header (role `Floating`) that follows the pointer horizontally and an indicator (a `Separator` with a 2 pixel wide dark blue border) at the position where the header drops.
- Releasing the button calls `GridViewColumnCollection.Move` when the pointer is not more than two header heights above or below the row. Escape cancels the drag. A click without a drag raises `Click` on the header; a drag does not.
- With `AllowsColumnReorder` false no drag starts.
- While a header is dragged the column collection rejects changes (`InvalidOperationException`).
- The padding header (role `Padding`) fills the width after the last column. The presenter children, in visual order, are the padding header, the headers of the columns from the last to the first, the indicator and the floating header.
- The cells of a row stay in the order in which the columns were added and are arranged in the display order of the columns, so a move only re-arranges them.
- `GridViewColumnCollection` keeps the order in which the columns were added next to the display order (`IndexList`), as in WPF, and tells the presenters what changed (add, remove, replace, move, reset, or a property of a column) before it raises `CollectionChanged`.
- The scroll viewer of the header row follows the horizontal offset of the scroll viewer of the list view and the other way round. `HeaderRowAndRowsScrollTogether` drives both directions.

### Header properties

For each of the style, the template, the template selector and the string format, a generated header takes the value of the column (`GridViewColumn.HeaderContainerStyle`, `HeaderTemplate`, `HeaderTemplateSelector`, `HeaderStringFormat`) when it is not null, otherwise the value of the grid view (`GridView.ColumnHeader*`). The context menu and the tool tip come from the grid view only. The padding header takes the style, the context menu and the tool tip. Every change of a column or grid view value is applied to the existing headers at once; headers are not rebuilt.

A header that the application supplies as `GridViewColumn.Header` is its own container. It takes the values above unless the application set the property on it (a local value or a binding counts; a value from a style does not); when the application clears the property, the value of the column or grid view applies again. This is `GridViewColumnHeader.UpdateProperty` of WPF.

### Cursor, focus and click

- The gripper shows `split.cur` (embedded resource), and `splitopen.cur` while the column has no width; `Cursors.SizeWE` is the fallback if a resource cannot be read.
- A press on a header gives the focus to the last item that was acted on in the list box (`ListBox.LastActionItem`), or to the items control when there is none.
- A click raises `Click` only while the pointer is inside the header, unless an access key or the automation Invoke clicked it (`IsMouseOutside` of WPF). A click that is raised also raises the Invoke automation event when a listener exists.

### Automation

- `GridViewHeaderRowPresenterAutomationPeer` is a header whose children are the headers of the columns in the current column order.
- `GridViewColumnHeaderAutomationPeer` supports Invoke (clicks the header) and Transform (resize only; move and rotate throw).
- `GridViewAutomationPeer` supplies the grid and table patterns with the column count, the row count and the column headers in the current order.

## Differences from WPF

- The floating header is an instance of the type of the dragged header, as in WPF, which creates it with `Activator`. A derived header needs a public parameterless constructor, and a type without one fails with the WPF message. While reflection discovery is on (the default) the header is created with `Activator`. While it is off (`RPF.ReflectionFallbackEnabled=false`, as in a trimmed Native AOT application) the header type must be registered once with `RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(MyHeader))`; this addition is not in WPF. A type that is not registered then gets a plain `GridViewColumnHeader` that takes the `DefaultStyleKey` of the dragged header, so a derived header keeps its look.
- WPF does not refresh `ActualColumnHeaders` after a move; RPF does, so the automation peers report the new order.
- A change of `GridViewColumn.HeaderStringFormat` raises the property change notification, which WPF does not; the header is updated at once.
- The press of the click for the header that was dragged is suppressed until the pointer release has been processed, because the button base of RPF raises the click after the routed mouse events.

## Verification

Verified on Linux. Not verified on Windows or macOS.
