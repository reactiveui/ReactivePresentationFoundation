# Native window input contract

The host uses minifb's operating-system key and character callbacks. Physical
keys and committed text remain separate. Win32 character callbacks deliver
UTF-16 units; the host joins surrogate pairs before sending a Unicode scalar.
macOS and Linux character callbacks already deliver scalars.

`rpf_window_next_input(handle, version, size, destination)` drains one packet
on the window's creating thread. Version 1 requires a 24-byte destination:

| Offset | Field | Meaning |
| --- | --- | --- |
| 0 | version | 1 |
| 4 | kind | 1 key down, 2 key up, 3 committed text |
| 8 | key | Explicit portable key code |
| 12 | scalar | Committed Unicode scalar for kind 3 |
| 16 | modifiers | Alt=1, Control=2, Shift=4, Windows/Command=8 |
| 20 | repeat | 1 for a repeated key down, otherwise 0 |

Every field is an unsigned 32-bit integer. Key codes are explicitly mapped in
`key_code` and the managed `WindowInputDispatcher.KeyCodes` table; they do
not expose minifb's enum representation. Additions must preserve existing codes.

The function returns 1 for a packet, 0 for an empty queue, -1 for an invalid
handle or destination, and -2 for an incompatible version or size. Incompatible
requests do not consume input or write the destination.

Callbacks append keyboard and text packets in callback order. Pointer
transitions retain their existing ordered pointer queue. The managed host
drains pointer transitions before keyboard packets in each pump.
`rpf_window_is_active` returns 1 for an active OS window, 0 for an inactive
window, and -1 for an invalid handle. Inactivation clears native held-modifier
tracking and managed keyboard focus.

The managed dispatcher routes only within its owning visual tree. Pointer
presses focus an enabled focusable ancestor and receive target-local
coordinates. Unhandled Tab and Shift+Tab navigate enabled focusable descendants
in visual order with wrapping. Committed text does not come from key-name
translation; Control/Command shortcuts suppress printable text, while AltGr
text remains allowed.

## Wheel ABI v1

`rpf_window_next_wheel(handle, version, size, destination)` returns an independent
24-byte packet. The existing keyboard and pointer layouts remain unchanged.
Offsets 0/4/8/12/16/20 contain respectively `version:u32`, `x:f32`, `y:f32`,
`horizontal:i32`, `vertical:i32`, and `modifiers:u32`. Coordinates are window
client coordinates; Windows deltas preserve raw signed WM_MOUSEWHEEL/WM_MOUSEHWHEEL units;
positive horizontal values scroll right and positive vertical values scroll up.
Other backends normalize minifb input units to 120 delta units, preserving
fractional units between pumps. X11 and Cocoa invert the horizontal sample;
Wayland inverts the vertical sample. Backend identity comes from the public
raw window handle; unsupported or unavailable handles produce no wheel packet.
Wayland axis units are continuous compositor values rather than guaranteed
detents, so their physical-detent scale requires validation on a Wayland host. Modifier bits match the keyboard packet.
The return values and version/size validation match `rpf_window_next_input`.

Windows wheel messages are captured before dispatch with screen coordinates
converted to client coordinates. Other backends capture samples after update
and presentation. Adjacent samples at
the same position with the same modifiers coalesce using saturating addition.
The queue holds at most 64 packets and discards its oldest packet on overflow.
Managed input uses root-to-source PreviewMouseWheel then source-to-root
MouseWheel, sharing Handled state. Horizontal packets and Shift-wheel scroll
RichTextBox horizontally; ordinary packets scroll vertically by three lines
per detent. Disabled axes remain clamped to zero. At an unchanged boundary,
the event remains unhandled so an ancestor can scroll.

The first-party mouse surface supports MouseWheelEventHandler and Delta;
GetPosition currently accepts UIElement rather than the complete Microsoft
IInputElement/MouseDevice hierarchy. IsHorizontal and DispatchMouseWheel are
first-party host extensions. This does not claim complete WPF mouse API parity.

Wheel normalization and queue regression tests use TUnit assertions against
the real Rust algorithms. `tools/Build.cs native` also builds a separate
`test-support` library under `artifacts/native-tests/<rid>`; it is consumed by
the platform test project and is excluded from production NuGet packages.
CI compiles this helper for all six desktop RIDs and runs it on the three
desktop test hosts.
