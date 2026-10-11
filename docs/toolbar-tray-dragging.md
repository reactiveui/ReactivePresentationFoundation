# Tool bar tray dragging

`ToolBarTray` groups its tool bars into bands by `ToolBar.Band` and orders each band by `ToolBar.BandIndex`. The bands are generated again
when a tool bar changes its band or position, and the numbers of the tool bars are normalized to 0, 1, 2 and so on.

Dragging the grip of a tool bar (the `Thumb` named `ToolBarThumb` in the template of the tool bar) raises `Thumb.DragDelta`, which the tray handles:

- Inside a band, a drag toward the start shrinks the tool bars before the dragged one down to their `MinLength`, and a drag toward the end expands
  them up to their `MaxLength`. When the pointer passes the start of a neighbour, the two tool bars swap places.
- A drag into another band moves the tool bar there at the position under the pointer. A drag before the first band or after the last band
  creates a new band.
- The lengths that a drag sets are the `Width` of the tool bars in a horizontal tray and the `Height` in a vertical tray. A tool bar that leaves a
  band, and the tool bars of the band that it left, get their automatic length back.
- A locked tray (`ToolBarTray.IsLocked`) ignores the drag. The templates hide the grip of a locked tray.

`ToolBarTray.Background` is the `Panel.Background` property added to the tray and is drawn behind the tool bars.

`ToolBar.MinLength` and `ToolBar.MaxLength` are measured by the tool bar from its `ToolBarPanel`, as in WPF. A template without a
`ToolBarPanel` part reports zero for both and does not lay out correctly in a tray.

The drag handler reads the pointer position with `Mouse.PrimaryDevice.GetPosition`. A drag that is raised without a pointer position fails as in WPF.

Verified on Linux. Not verified on Windows or macOS.
