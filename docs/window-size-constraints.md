# Native window size constraints

The portable presentation host passes a top-level window's `MinWidth`, `MinHeight`, `MaxWidth`, and `MaxHeight` to native backends that support size constraints. Initial requested dimensions are bounded before native creation. Changes are forwarded before the next native event-pump iteration; popup placement remains independent of these top-level limits.

On Windows, the managed Win32 backend applies the limits to the outer window's tracking rectangle using its current DPI. When limits change, an existing normal window is resized into range without moving or activating it. Minimized and maximized windows keep their current native state.

On Wayland, limits are sent in logical xdg window-geometry units and committed together. The backend adjusts its reported normal-window size when limits change; maximized and fullscreen sizes remain under compositor control. Server-side decorations are outside xdg window geometry, so they are not included in those dimensions. The compositor decides how to honor the size hints during interactive resizing.

Changes to a shown window's `Width` or `Height` request a corresponding native size on these backends. Windows updates the outer bounds, or the normal restore bounds while minimized or maximized. Wayland uses logical window geometry and defers requests made while the compositor controls the size until the normal state returns. Native client dimensions bound the content layout separately from the outer minimum and maximum, so window decorations do not consume the content's layout slot.

These paths have Windows and Fedora 45 tests, including a real Win32 tracking message and a private Wayland compositor session. The current macOS backend does not implement the optional native constraint or resize interfaces. Physical resizing and all DPI, desktop, and compositor combinations have not been exhaustively tested.
