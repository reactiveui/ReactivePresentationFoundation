# Routed events and popups

The content of an open `Popup` is shown in a window of its own, so its visual tree ends at the root of that window. A routed
event raised inside the popup continues from there with the popup itself and the elements above the popup, as in WPF:

- a bubbling event, such as `Button.Click` or `MenuItem.Click`, reaches the popup, its parents and the window that owns it;
- a tunnelling event, such as `PreviewKeyDown`, starts at the owning window and comes down through the popup;
- `Handled` works across the popup as it does inside one tree.

The route follows the visual parent of an element and, where the visual tree ends, the parent the element reports itself, which
for a framework element is its logical parent. The root of a popup has the popup as its logical parent.

`OriginalSource` stays the element that raised the event. `Source` is not adjusted when the route leaves the popup.

Verified on Linux. Not verified on Windows or macOS.

## Opened and Closed of ToolTip and ContextMenu

`ToolTip.Opened`, `ToolTip.Closed`, `ContextMenu.Opened` and `ContextMenu.Closed` are bubbling events, as in WPF. A tooltip
and a context menu are not in the tree of the element that owns them, so these events do not reach that element or its window:
they are raised on the tooltip or the context menu and bubble through the tree of its popup only.

Verified on Linux. Not verified on Windows or macOS.
