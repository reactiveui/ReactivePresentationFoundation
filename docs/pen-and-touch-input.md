# Pen and touch input

RPF raises the WPF stylus and touch events from the pen and touch input of the host. Verified on Linux. Not verified on Windows or macOS, and not verified on real pen or touch hardware on any platform.

## Host model

The host input packet (`InputPacket` in `RPF.Platform.Input`, and its copy `NativeWindowEvent` that backends hand to the window) carries these fields in addition to the keyboard, mouse and wheel fields:

| Field | Meaning |
| --- | --- |
| `Device` | 0 mouse (the default, so every existing mouse packet keeps its meaning), 1 pen, 2 touch |
| `PointerId` | Stable identifier of the pen or the touch contact |
| `Pressure` | 0 to 1; WPF stores it as `StylusPoint.PressureFactor` and as `NormalPressure` 0 to 1023 |
| `TiltX`, `TiltY` | Pen tilt in degrees, -90 to 90 |
| `PenFlags` | 1 inverted (eraser end), 2 barrel button |

New pointer kinds: 8 proximity entered and 9 proximity left (a pen in the range of the tablet). Pen and touch contacts use the existing kinds: moved, pressed (the tip or the contact touches), released and cancelled. The packet stays a fixed-shape struct; nothing is allocated per event.

## Managed pipeline

`HostPointerProcessor` (`RPF.Presentation.Input`, PresentationCore) is an RPF addition without a WPF counterpart; it and its report, device, action, pen state and promotion types live outside the WPF namespaces so that the WPF surface is unchanged. A host window creates one per root element and feeds it `HostPointerReport` values in device independent pixels relative to the root. `IHostPointerPromotion` receives the mouse input that unhandled pen and touch input is promoted to. Tests drive the processor with reports and need no native code.

What it does, following WPF:

- Creates one `TabletDevice` per kind (`Tablet.TabletDevices`, `Tablet.CurrentTabletDevice`) and one `StylusDevice` per pen or touch contact, with the `StylusPointDescription` (X, Y, NormalPressure and, for a pen, the tilt orientations) and the tip, barrel and eraser buttons.
- Raises the Preview/bubbling pairs `StylusInRange`, `StylusInAirMove`, `StylusDown`, `StylusMove`, `StylusUp`, `StylusOutOfRange`, `StylusButtonDown`/`Up` and `StylusSystemGesture`, the direct `StylusEnter`/`StylusLeave`, and `GotStylusCapture`/`LostStylusCapture`. The bubbling event is raised only when the preview event is not handled. `StylusEventArgs.GetStylusPoints`, `Inverted` and `InAir` read the stylus device, as in WPF. `StylusDownEventArgs.TapCount` follows the double tap time and distance defaults of WPF (800 ms and 15 for a stylus, 300 ms and 45 for touch).
- Maintains `IsStylusOver`, `IsStylusDirectlyOver`, `IsStylusCaptured` and `IsStylusCaptureWithin` on `UIElement`, `ContentElement` and `UIElement3D`, `Stylus.Capture`, `Stylus.DirectlyOver`, `Stylus.Captured` and `StylusDevice.Capture`. Stylus capture and mouse capture follow each other.
- Calls the `StylusPlugIns` of the elements under the stylus (or of the captured element) with a `RawStylusInput` before the preview event, honours `SetStylusPoints` and `NotifyWhenProcessed`, and calls the processed callbacks after the event was routed. Plug-ins are active while a host processor exists.
- Promotes unhandled pen input to the mouse (move in the air, press, move while down, release, cancel, leave). The mouse events carry the stylus in `MouseEventArgs.StylusDevice`. The primary touch contact is promoted when no touch handler handled it and no manipulation claimed it.
- Raises `TouchDown`, `TouchMove`, `TouchUp`, `TouchEnter`, `TouchLeave`, the Preview pairs, `GotTouchCapture` and `LostTouchCapture`, maintains `AreAnyTouchesOver`, `AreAnyTouchesDirectlyOver`, `AreAnyTouchesCaptured` and `AreAnyTouchesCapturedWithin`, `TouchDevice.Capture`, `UIElement.TouchesOver` and the related collections, and `Touch.FrameReported`. A touch is raised after the stylus events of its contact and only when the stylus down was not handled.
- Starts `ManipulationStarting`, `ManipulationStarted`, `ManipulationDelta` and `ManipulationCompleted` for elements with `IsManipulationEnabled`, on top of the `ManipulationProcessor2D` of RPF. Translation, scale and rotation come from the contacts.

System gestures: Tap, RightTap (barrel held), Drag, RightDrag, HoldEnter and HoldLeave. WPF takes these from the Windows interaction engine; RPF approximates it with a tap within 500 ms and without movement, a drag after 4 pixels for a pen and 10 for touch, and a hold after 800 ms. `HostPointerProcessor.AdvanceTime` raises the hold, and a timer calls it while a contact is down.

## InkCanvas

`InkCanvas` collects ink from the stylus events, so a pen and a touch contact (a stylus device of the touch tablet) ink exactly as in WPF; the mouse path stays. Verified on Linux with the pen and touch pipeline above. Not verified on Windows or macOS, and not on real pen or touch hardware.

- **Editing coordinator.** `InkCanvasEditingCoordinator` is the port of the WPF `EditingCoordinator`. Class handlers on `StylusDown`, `MouseDown`, `StylusUp` and `MouseUp` decide which device edits the canvas: the first device that goes down is captured (`StylusDevice.Capture`, or `CaptureMouse` for the mouse), and only that device adds points, from `StylusMove` (`StylusDevice.GetStylusPoints` reformatted to the common description of `DefaultStylusPointDescription`) or `MouseMove`. A mouse press that a stylus promoted is ignored while the stylus edits, so a pen stroke is never collected twice. A device that goes down while another one edits is ignored. `StylusUp` or the mouse release commits the stroke and releases the capture; losing the capture (also a cancelled contact) commits what was collected, as WPF does. The stylus points keep their pressure, and `DrawingAttributes.IgnorePressure` decides whether the pressure scales the width of the stroke (a factor from 0.25 at no pressure to 1.75 at full pressure, as WPF) in `Stroke.GetGeometry`, `Stroke.Draw` and the wet ink.
- **Events.** `StrokeCollected` and `Gesture` are raised from the commit as before. `StrokeErasing` and `StrokeErased` are raised for each stroke that the eraser hits, and `StrokeErased` only when the erasing was not cancelled. `EditingModeChanged` and `EditingModeInvertedChanged` apply the mode first and then raise, `ActiveEditingModeChanged` is raised when the active mode changes.
- **Inverted tip.** The coordinator follows `Inverted` from `StylusInRange`, `StylusInAirMove`, `StylusDown` and the promoted mouse press, and resets it on `StylusOutOfRange`. While the stylus is inverted `ActiveEditingMode` is `EditingModeInverted` (default `EraseByStroke`); changing the mode of the end that is not in use does not change the active mode. The eraser uses `EraserShape`. The tip does not switch in the middle of a stroke.
- **DynamicRenderer.** `InkCanvas` adds its `DynamicRenderer` to `StylusPlugIns`, enables it while the active mode collects ink, attaches its `RootVisual` to the `InkPresenter` (the attached visuals are visual children above the strokes) and gives it `DefaultDrawingAttributes`. The renderer draws each reported part of the stroke (a tip at every point, and the outline between two points, with the width following the pressure) into a visual of its `RootVisual` from `OnStylusDown` and `OnStylusMove`, ignores out-of-order points, aborts the stroke when the stylus leaves the element or the renderer is disabled, and removes the wet ink in `OnStylusUpProcessed` after the stylus up was routed, which is after the canvas added the stroke. `Reset`, `OnDraw`, `OnDrawingAttributesReplaced`, `GetDispatcher`, `OnStylusEnter`, `OnStylusLeave` and `OnIsActiveForInputChanged` follow WPF. Ink of the mouse is previewed by the canvas itself, as before. The `DynamicRenderer` property replaces the renderer in the same place of the plug-ins.
- **Cursors.** `QueryCursor` supplies the cursor of the active mode unless `UseCustomCursor` is set (a handled query is only answered with `ForceCursor`): the arrow for `None`, the pen cursor for the ink modes, the point eraser cursor for `EraseByPoint`, the stroke eraser cursor for `EraseByStroke`, the cross while a lasso is drawn and the size cursors over the selection, and none while ink is collected. The pen and point eraser cursors show the tip (shape, size, `StylusTipTransform`, the layout and render transform of the canvas, the display scale and the flow direction), are cached until one of them changes, and are queried again when `UseCustomCursor`, `EraserShape` or the default drawing attributes change.

Deviations from WPF:

- WPF renders a drawing into a bitmap with `RenderTargetBitmap` to make the pen and eraser cursors. RPF rasterizes the outline of the tip itself (`InkCanvasCursorImage`) and creates a 32 bit cursor file in memory, so the cursors do not need a render backend; the image is at most 128 pixels wide or tall (WPF limits it to half of the screen) and the eraser icon uses flat colors instead of the gradient. A backend has to accept a cursor file with a 32 bit image to show them; this was not verified on any platform.
- WPF draws the wet ink on a separate rendering thread with host visuals and waits for render-complete notifications before it removes it. RPF draws on the application thread, so `GetDispatcher` returns the dispatcher of the element and the hand-over needs no handshake. Because the ink is removed after the stylus up was routed, the wet ink and the stroke are visible together only for the duration of that routing.
- The mouse is not a stylus device in RPF, so the dynamic renderer is not fed by the mouse; `Reset` with `null` (the mouse) works as in WPF.
- Changing the mode in the middle of a stroke discards the collected ink and starts the next stroke of the new mode at the next point. WPF additionally commits an eraser stroke when the mode changes and feeds the cached points of an ink stroke to the lasso when the mode changes to select.
- WPF raises `StrokeErased` and `StrokeErasing` from an incremental hit tester, which tests the segments of the eraser path. RPF tests the points of the eraser path, as `Stroke.HitTest` does.
- `UserInitiated` of the event arguments is not tracked.

## Not done

- `ManipulationInertiaStarting` and inertia are not raised or simulated; a manipulation ends with `ManipulationCompleted` when the last contact lifts.
- The manipulation is a compact version of the WPF `ManipulationLogic`: the manipulation container, mode and pivot of `ManipulationStarting` apply, but `Manipulation.AddManipulator`, `Manipulation.StartInertia` and the boundary feedback are not wired to it.
- A touch that goes down on an element that enables manipulation is not promoted to the mouse (WPF promotes the down and cancels it when the manipulation starts).
- The barrel button is not promoted to the right mouse button; a pen press is always a left press.
- Flick, hover and press-and-hold feedback gestures, `StylusPointDescription` with touch contact size, and `StylusPlugIn` thread isolation (plug-ins run on the application thread) are not done.
- `StylusDevice.Capture` and `TouchDevice.Capture` accept elements that are not in a presentation source, as mouse capture does in RPF; WPF requires `IsVisible`.

## Platform state

- **Wayland** (`RPF.Wayland`): `wl_touch` (down, up, motion, frame, cancel) and `zwp_tablet_manager_v2`, `zwp_tablet_seat_v2` and `zwp_tablet_tool_v2` (proximity in and out, down, up, motion, pressure, tilt, buttons, tool type, frame) are decoded like the other protocol classes and queued as packets. A tool type eraser makes the pen inverted; the barrel buttons `BTN_STYLUS` and `BTN_STYLUS2` set the barrel flag. The events of a tool are collected until `frame`. Unit tests decode recorded events. Not verified against a compositor with a tablet or a touch screen. Tablets and pads are not tracked, rotation, slider, wheel and distance are ignored.
- **Windows** (`RPF.Platform/Platforms/windows`): `WM_POINTERDOWN`, `UPDATE`, `UP`, `ENTER`, `LEAVE` and `CAPTURECHANGED` are decoded with `GetPointerType`, `GetPointerPenInfo` and `GetPointerTouchInfo` (`LibraryImport`). The decoder handles pen and touch pointers and returns zero so Windows does not create mouse messages for them; other pointers go to the default procedure. `EnableMouseInPointer` is not called, as in WPF: the mouse stays on `WM_MOUSE*`. The decoder is unit tested with a fake reader and compiled on Linux; it was not run on Windows.
- **macOS** (`RPF.Platform/Platforms/macos`): mouse events with the tablet point subtype and tablet proximity events become pen packets with pressure, tilt, the eraser pointing device and the side buttons. The mapping is a pure helper (`MacPenState`) with unit tests. The backend was compiled against the real `Microsoft.macOS` reference assembly but not run. macOS has no direct touch screen, and trackpad touches are not mapped to touch.
