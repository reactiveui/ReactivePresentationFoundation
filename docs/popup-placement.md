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

## Not implemented or different

* `RestrictSize` of WPF (the largest size a popup may take: three quarters of the area of the screen, limited in the dimension across the primary axis to the room beside the target) is not applied; the size of the surface is limited to the work area.
* `MenuDropAlignment` is not read from the platform: `SystemMetric` has no entry for it, so it is false. Adding one would add a public enumeration member, which WPF does not have.
* The monitor of the target is not looked up: the work area of the host stands for the screen of a popup, also for popups that may cover the task bar in WPF (the monitor rectangle is used for an appbar region only), and a child popup is not bounded by its parent window.
* Positions are not rounded to whole pixels.
* The child is placed by its size and its flow direction; a render transform on the child itself is not applied to its interest points.
* A custom placement with no callback or no candidate keeps the previous position, as WPF does; the candidates are checked for finite points and a defined primary axis, which WPF does not do.
* The offset of a custom placement is applied twice if the callback adds the offset it receives, as in WPF (the target is moved by the offsets, and the callback gets them too).
* `TreatMousePlacementAsBottom` is not implemented.

Verified on Linux. Not verified on Windows or macOS.
