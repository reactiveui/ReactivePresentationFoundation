# Popup placement

Ported from WPF `Popup.cs` (`UpdatePosition`, `GetPointCombination`, `GetPlacementTargetInterestPoints`, `GetChildInterestPoints`, `GetBounds`, `GetNumberOfCombinations`, `DropOpposite`). The code is `PopupPlacement.cs` (the search, internal), `PopupPlacement.Combinations.cs` (the ordered combinations of every `PlacementMode`), `PopupInterestPoints.cs` and `Popup.Placement.cs` (the points of the target and of the child).

## The search

A popup is placed by lining up one point of the placement rectangle with one point of the popup. Both have five interest points (the four corners and the center). The placement rectangle is `PlacementRectangle`, or the render size of the placement target when it is empty (for `Relative` and `RelativePoint` the top left corner of the target), moved by `HorizontalOffset` and `VerticalOffset` and then mapped through the transforms between the target and its window, so a target that is mirrored by `FlowDirection`, rotated or scaled gives rotated points. `Absolute`, `AbsolutePoint`, `Mouse` and `MousePoint` take the rectangle as it is, in the coordinates of the host (`Mouse` and `MousePoint` use the pointer position the host reported when the surface was first placed).

Each mode tries its combinations in order (`GetNumberOfCombinations`):

| Mode | Combinations (target point on child point) |
| --- | --- |
| `Bottom`, `Mouse` | bottom left on top left, then top left on bottom left (above the target) |
| `Top` | top left on bottom left, then bottom left on top left |
| `Right` | top right on top left, bottom right on bottom left, then the same two on the other side |
| `Left` | the same four in the other order |
| `Relative`, `RelativePoint`, `AbsolutePoint`, `MousePoint` | top left on top left, top right, bottom left, bottom right of the popup |
| `Center`, `Absolute` | one combination |
| `Custom` | the candidates of `CustomPopupPlacementCallback`, in the order the callback returns them, added to the top left point of the offset target |

`SystemParameters.MenuDropAlignment` swaps left and right in the combinations that drop below or above the target, and `DropOpposite` (set when a left or right placement had to use its third combination, and read through the popups that hold the popup) swaps the sides of left and right placements. A popup whose flow direction differs from the one of its target has the left and right points of its child exchanged, as does a child that is mirrored inside the surface.

The score of a combination is the area of the popup that is on the screen. The first combination that shows the whole popup wins; otherwise the combination with the largest area (a later one only when it is better by more than 0.01). If the winner still does not fit, the popup is nudged along the axes of the target that line up with the axes of the screen: always for an opaque popup, and for a popup with `AllowsTransparency` only along an axis of the target that is parallel to an edge of the screen (a target rotated by 45 degrees leaves a transparent popup where the combination put it). Nothing is slid for a custom candidate; the nudge applies to the winner only.

On a host that places surfaces itself (`PopupCoordinateSpace.OwnerClient`, as the Wayland compositor does) only the first combination is used and the compositor constrains the surface.

An open popup is placed again when the size its child asks for changes. The root of the surface (`PopupRoot`, internal, as in WPF) measures the child against the largest size the surface may take whichever size its window has, so that size is known after every layout pass without another measure. A popup is also placed again when `Popup.Reposition` (internal, called by the automatic tool tip of `Slider` as the thumb moves) is called. Like WPF, it does not follow its target when the target moves.

## Capture and dismissal

A popup with `StaysOpen` false takes the mouse capture of its surface (`CaptureMode.SubTree`) and closes when the capture is lost to an element outside it, or on a press outside it. While a drag and drop is in progress it stays open and takes the capture again when the operation ends. `ComboBox` takes the capture itself before it opens its popup, as in WPF, and closes on a press on itself or when the capture moves to an element outside the combo box and the popup.

Only the Windows backend implements native mouse capture. There a press in another window reaches the popup through the capture path only. Linux and macOS report no capture loss, so they keep the dismissal from the press (`PopupPresentationRuntime.NotifyPointerPressed`); deactivating the application closes the popups on every platform, as `HandleDeactivateApp` does in WPF.

## The screen of a popup

`IPopupWindowHost` (public, `RPF.Presentation`) has two default members that a host can implement to tell what the screen looks like. A host that does not implement them keeps the earlier behavior, so this is additive to the WPF API.

* `TryGetMonitor(area, out monitor, out workArea)` finds the monitor that holds most of the placement rectangle (the nearest one when it holds none), as `MonitorFromRect` does in WPF. `Popup` uses it as `GetScreenBounds` of WPF: the work area for a popup whose child is a `MenuBase` or a `ToolTip`, or whose templated parent is a `MenuItem`, provided the top left corner of the target lies in that work area, and the whole monitor otherwise. When the host does not know its monitors, `WorkArea` of the host stands for the screen. The ribbon uses the same lookup in `RibbonDropDownHelper.GetScreenBounds`: the work area for the drop down of a `RibbonMenuItem` and the whole monitor for that of a `RibbonMenuButton`.
* `TryGetCursorSize(out size, out hotSpot)` gives the size and the hot spot of the cursor that is shown, which `Mouse` placement uses for its rectangle (`x`, `y - 1`, width minus hot spot, height minus hot spot plus 2, as WPF does). When the host cannot say, the cursor is taken as 16 by 16 units with a hot spot at its top left corner, where WPF reports 0 for no cursor at all.

The platforms: Windows chooses the monitor with `MonitorFromRect` (`MonitorFromPoint` for a rectangle without extent) and `GetMonitorInfo`, and measures the cursor from the mask of `GetIconInfo` as WPF does (`NativeCursorMask`, a port of `GetMouseCursorSize`); macOS reads `NSScreen.Screens` (`frame` and `visibleFrame`) and the image and hot spot of `NSCursor`; Wayland reads the logical rectangles of the outputs (no panel area is known, so its work area is the output) and cannot read the cursor. The choice among monitors is shared (`NativeMonitorLookup`) and tested with two monitors on Linux. A Wayland window is an `OwnerClient` host, which the popup never asks for a monitor (the compositor places the surface), so the Wayland lookup is in the backend and is not reached from `Popup` today.

## Size, rounding and transforms

* `Popup.RestrictSize` (internal) is called by the root of the surface, like `PopupRoot.RestrictSize` of WPF: the width is held to the screen and the room beside the target, the height to the screen, to `0.75 * screen width * screen height / width` and to the room. The room is limited across the axis the popup is nudged along (`Bottom`, `Top`, `RelativePoint` and `AbsolutePoint` limit the height, `Right` and `Left` the width; a transparent popup only when the edge of the target lines up with the screen). A restriction on one dimension measures the child again against it with the other dimension unrestricted, so text wraps; what still does not fit is clipped.
* The position of the surface is rounded to whole device pixels of the owner (`DoubleToInt` of WPF), so the position that is kept for a custom placement is the rounded one.
* The render transform of the child moves its interest points (it is applied around `RenderTransformOrigin` over the render size, computed from the properties because the render transform is only published at arrange time).
* A popup that sits under a transform shows its child under it (`SetRootTransform` of WPF): an opaque surface takes the scale only (the window stays aligned with the screen), a transparent one the whole matrix except the mirror of a right to left parent. The interest points of the child follow the transform. For a rotated transform the restriction is made on the scale of the transform, not on the exact bounding box that WPF measures.
* `TreatMousePlacementAsBottom` (internal, as in WPF) makes `Mouse` and `MousePoint` placements behave as `Bottom`. `ToolTip` sets it when it was opened from the keyboard.
* `SystemParameters.MenuDropAlignment` is read from the platform: `SPI_GETMENUDROPALIGNMENT` on Windows, false on macOS and Linux, which have no such setting. This adds the member `SystemMetric.MenuDropAlignment` (additive).
* A custom placement without a callback or without a candidate keeps the previous position, and a callback that closes the popup ends the placement, as in WPF.

## Not implemented or different

* A child popup is not bounded by its parent window.
* The candidates of a custom placement are checked for finite points and a defined primary axis, which WPF does not do.
* The offset of a custom placement is applied twice if the callback adds the offset it receives, as in WPF (the target is moved by the offsets, and the callback gets them too).
* The `ClearType` rectangles that the style of `RibbonTextBox` puts under its scroll viewer are not ported. They are two backgrounds behind a grid that is marked with `ClearTypeHint`, and RPF stores that hint on the visual but no renderer reads it, so the rectangles would only paint the two backgrounds a second time.
* The restriction of a rotated popup uses the scale of its transform, and the pixel rounding uses the DPI of the owner window, which was not run with a scale other than 1 in a test.

Verified on Linux. Not verified on Windows or macOS.
