# Ink host and stylus routing

This page describes how RPF hosts ink (`InkPresenter`, the ink renderer, `DynamicRenderer`) and how stylus input reaches elements and stylus plug-ins. It follows WPF 11.0.0; the differences are listed at the end.

## InkPresenter

`InkPresenter` is a `Decorator` as in WPF.

- **Layout.** `MeasureOverride` measures the child with the constraint and returns the union of the child size and the right and bottom of the stroke bounds. `ArrangeOverride` arranges the child at the origin with the size of the last measure constraint. `GetLayoutClip` returns no clip unless `ClipToBounds` is set.
- **Visual children.** The children are the child element and, after the first `AttachVisuals` call or when strokes exist, the root visual of the ink renderer.
- **Layering.** The renderer draws one visual per stroke. Highlighters are put in a group per colour with an opacity of 0.5 and lie below the regular ink, so overlapping highlighters of one colour do not darken.
- **AttachVisuals and DetachVisuals.** A visual attached with highlighter drawing attributes is placed below the ink, any other above it. `DetachVisuals` throws `InvalidOperationException` for a visual that is not attached, as WPF does.
- **Incremental updates.** Adding, removing or replacing a stroke updates only the visuals of that stroke.
- **High contrast.** When the system is in high contrast mode the ink is drawn in the window text colour and highlighters are not drawn. The presenter follows `SystemColorPalette.Changed`; the callbacks are held weakly.

## Stylus capture

`Stylus.Capture(element, CaptureMode)` supports `None`, `Element` and `SubTree`; other values throw `InvalidEnumArgumentException`.

- `Element` makes the captured element the target.
- `SubTree` makes the element under the stylus the target while it lies inside the captured sub tree, and the captured element otherwise. The test for the element under the stylus is the one the mouse uses (`MouseDevice.EnabledHit` and `IsInputDescendantOrSelf`), so both devices agree.
- The order of a capture change is: the capture-within flags, `IsStylusCaptured`, `LostStylusCapture`, `GotStylusCapture`, then the element under the stylus is recomputed. The mouse capture is set with the same mode afterwards unless it already matches.
- `StylusDevice.Captured` and `StylusDevice.DirectlyOver` reflect the capture.

## Stylus plug-ins

Plug-ins are routed by the bounds of their element, as `PenContexts` does in WPF, and not by the visual that is hit.

- A collection is a candidate when its element is arranged, enabled, visible and hit-test visible and the stylus position lies inside `Rect(0, 0, RenderSize)`.
- Only one collection receives the input of a stylus. While the stylus is captured it is the collection of the captured element or of its nearest ancestor with plug-ins. Otherwise it is the topmost candidate. The order follows WPF: a descendant is above its ancestor, and between two branches the element of the earlier child of the common ancestor is taken first (this is a quirk of WPF that is kept).
- `OnStylusEnter` and `OnStylusLeave` are called when the stylus moves into or out of the bounds. RPF also calls them while the stylus is in the air; WPF calls plug-ins for down, move and up only. This is additive.

## Inherited stylus properties

`Stylus.IsPressAndHoldEnabled`, `IsFlicksEnabled`, `IsTapFeedbackEnabled` and `IsTouchFeedbackEnabled` are owned by `FrameworkElement` and `FrameworkContentElement` with inheriting metadata (default `true`), so a value set on an element reaches its descendants through the property system.

- **Windows.** The window answers `WM_TABLET_QUERYSYSTEMGESTURESTATUS` (0x02CC). The position of the message is converted to the client area, the element under it is found by a hit test, and its four properties become the answer bits (press and hold off 0x1, tap feedback off 0x8, touch UI on 0x100 or off 0x200, flicks off 0x10000). This is compiled on Linux and not run on Windows.
- **Wayland and macOS.** The platforms have no equivalent system gesture query. The properties are read by the in-process pen and touch pipeline only: the press-and-hold gesture is not raised when `IsPressAndHoldEnabled` is false for the target.

## DynamicRenderer

`DynamicRenderer` was compared with the WPF member by member. It draws on the application thread, so there is no host visual transition and no render-complete handshake. The other members (`Reset`, `RootVisual`, `OnStylusDown`, `OnStylusMove`, `OnStylusUp`, the processed callbacks, `OnDraw`, `OnDrawingAttributesReplaced`) follow the WPF logic, including the timestamp wrapping checks. WPF has no `ClipGeometry` on the renderer; the clip of its host visual is internal to the transition and does not exist in RPF.

Verified on Linux. Not verified on Windows or macOS.
