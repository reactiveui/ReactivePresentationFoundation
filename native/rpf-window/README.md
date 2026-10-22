# Native window input contract

## System display scale

`rpf_window_system_scale(output: *mut f64) -> i32` requires aligned writable storage
and no application window handle. It returns 0 and writes a finite positive default
display scale, -1 for null/misaligned output, or -4 when unavailable. Failure leaves
output untouched. Linux shares the existing winit worker/runtime and caches the
first available default monitor scale; it does not create a second event loop.
An initial transport probe prevents ordinary headless requests from consuming
winit's single-loop allowance. Inherited Wayland descriptors are left for winit
to own. macOS requires the process main thread for AppKit; Windows dynamically
resolves GetDpiForSystem. These are system defaults, not per-window scale updates.
The managed SDK bootstrap uses this optional export for new text-object defaults.
See [contract and validation](../../docs/text-paragraph-source.md).

## Input packets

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

Callbacks append keyboard and text packets in callback order. Keyboard,
pointer and wheel packets share one queue, and the managed host drains the
ordered ABI described below.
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
Coalescing only examines the shared queue's tail: a keyboard or pointer
packet is a barrier between wheel samples. The shared queue overflow contract
is described below.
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

## Ordered input ABI v1

`rpf_window_next_event(handle, version, size, destination)` consumes one event
from the shared queue. Version 1 requires 48 bytes, with four-byte fields:

| Offset | Field | Type |
| --- | --- | --- |
| 0 | version (1) | u32 |
| 4 | category (1 keyboard, 2 pointer, 3 wheel) | u32 |
| 8 | category-specific kind | u32 |
| 12 | key | u32 |
| 16 | scalar | u32 |
| 20 | modifiers | u32 |
| 24 | repeat | u32 |
| 28 | x | f32 |
| 32 | y | f32 |
| 36 | button | u32 |
| 40 | horizontal | i32 |
| 44 | vertical | i32 |

Keyboard kinds retain values 1/2/3. Pointer kinds retain values 3 move,
4 button down and 5 button up; buttons retain 1 left and 2 right. Wheel kind
is zero. Payload fields unused by a category are zero. This additive export
retains all existing keyboard, pointer and wheel exports and packet layouts.
Legacy polling removes the first matching category from the same queue;
mixing legacy and ordered polls consumes each captured event at most once.

Returns 1 for an event, 0 when empty, -1 for invalid handles/storage, -2 for
an incompatible version/size, and -3 for queue overflow. Invalid requests do
not write the destination or consume events. The queue holds at most 4096
events. Exceeding that limit clears pending input and latches overflow;
capture discards further input until any valid dequeue reports -3 once.
That dequeue does not write the destination. Subsequent capture resumes.
The managed host reports overflow as an exception because partial input may
leave keyboard or focus transitions incomplete.

On Windows, capture preserves the per-window order of keyboard, pointer and
wheel messages dispatched by the native pump, including capture during frame
presentation. The managed host uses only the ordered export, without a legacy
fallback that would reorder those events.

On macOS and Linux, minifb delivers keyboard callbacks during update, while
pointer transitions and wheel values are sampled after update/presentation.
The shared queue preserves this observed order, but cannot recover actual
cross-category OS chronology or pointer transitions that occur between
samples. Immediate click-and-type behavior on those backends requires native
pointer callbacks for equivalent ordering and is not guaranteed by this ABI.
