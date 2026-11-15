# PointToScreen and PointFromScreen

`Visual.PointToScreen` and `Visual.PointFromScreen` convert between the coordinates of a visual and the screen, as in WPF. The
position of the root visual on the screen comes from the presentation source that presents it
(`PresentationSource.GetScreenOrigin`, internal):

- a window: the client origin its host reports (`IPopupWindowHost.ClientOrigin`);
- the window of an open `Popup`: the screen position of the popup (`Popup.PresentationBounds`); when the host places popups
  relative to the owner client area (`PopupCoordinateSpace.OwnerClient`) the position of the owner is added;
- a host that does not report a position (no `IPopupWindowHost`, or an owner-relative host for a plain window): the origin, so
  the point stays relative to the root visual, as before;
- a visual that no window presents: relative to its root visual, as before.

Coordinates are logical units, not device pixels; RPF has no device-pixel coordinate space for screen points.

Verified on Linux. Not verified on Windows or macOS.
