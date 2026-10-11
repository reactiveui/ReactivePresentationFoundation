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
