# HwndSourceParameters value contract

> **Status:** `System.Windows.Interop.HwndSourceParameters` is a bounded accepted passive `PresentationCore` struct. Consumers can construct, copy, compare, and inspect creation-parameter values on every supported RPF target. RPF does not supply `HwndSource`, create an HWND, install a native message hook, or apply these values to an operating-system window.

Use the type as a portable parameter value:

```csharp
using System.Windows.Interop;

var parameters = new HwndSourceParameters("preview", 640, 480)
{
    PositionX = 24,
    PositionY = 36,
    ParentWindow = IntPtr.Zero,
    RestoreFocusMode = System.Windows.Input.RestoreFocusMode.Auto,
};

Console.WriteLine($"{parameters.WindowName}: {parameters.Width}x{parameters.Height}");
```

This code only stores managed values. Constructing the struct does not allocate a window, validate a handle, call Win32, select a platform host, or make the optional hook receive messages.

## Construction and defaults

`default(HwndSourceParameters)` preserves the CLR zero state for styles, geometry, handle, references, and Boolean fields. Three getters interpret unset nullable backing fields:

- `RestoreFocusMode` returns `RestoreFocusMode.Auto`;
- `AcquireHwndFocusInMenuMode` returns `true`; and
- `TreatAsInputRoot` returns `true` unless the stored window style contains the Win32 child-window bit `0x40000000`.

Genuine WPF obtains the first two effective defaults through mutable static owners on `Keyboard` and `HwndSource`. RPF does not expose those mutable default owners, and it has no `HwndSource` type. The portable struct therefore returns the canonical unset values `Auto` and `true` directly. Explicit assignments remain stored in the struct, including `false` for menu-mode focus and either defined value of `RestoreFocusMode`.

`new HwndSourceParameters(name)` stores the exact name reference, accepts null at runtime, uses style `0x12CF0000`, sets width and height to one, and uses `Int32.MinValue` for both position coordinates. The one-pixel size is an unassigned default, so `HasAssignedSize` remains `false`.

`new HwndSourceParameters(name, width, height)` starts with those same defaults and then assigns the requested size. Any signed 32-bit width and height are accepted, and `HasAssignedSize` becomes `true`. Assigning either dimension or calling `SetSize` also marks the size assigned, even when the assigned numeric value equals the current value. `SetPosition` and the position properties preserve unrestricted signed integers.

## Styles, flags, and hook storage

`WindowClassStyle` and `ExtendedWindowStyle` preserve the supplied bits. Assigning `WindowStyle` always adds the Win32 clip-children bit `0x02000000`. The parent handle, name, non-client-area flags, opacity/transparency flags, focus choices, and input-root override otherwise round-trip as managed values without validation or platform work.

`HwndSourceHook` stores the existing generated `System.Windows.Interop.HwndSourceHook` delegate. This slice does not add a second declaration. Consumers may retrieve and invoke an assigned delegate like any other managed delegate, but RPF does not install it, create an HWND, dispatch a native message, or provide the pre-creation hook timing described by Windows WPF.

## Equality boundary

Typed equality, `Equals(object)`, `==`, and `!=` compare the canonical WPF field set: the three style values; position and size; name; parent handle; hook; `AdjustSizingForNonClientArea`; assigned-size state; and both opacity/transparency flags. Four later compatibility settings are intentionally outside this equality comparison: `TreatAsInputRoot`, `TreatAncestorsAsNonClientArea`, `RestoreFocusMode`, and `AcquireHwndFocusInMenuMode`.

An exact copy compares equal. `Equals(object)` returns `false` for null and follows WPF's direct cast for other nonnull objects, so an object of the wrong type causes `InvalidCastException`. `GetHashCode` retains the canonical `ValueType.GetHashCode` implementation rather than defining a new component algorithm.

## Ownership, delivery, and platform limit

The public struct and the already-existing hook delegate are physically owned by `PresentationCore.dll` and delivered through `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Ordinary portable applications should select the complete matching package graph through `ReactiveUI.RPF.Sdk`; a bounded headless consumer may reference `RPF.PresentationCore` directly.

This contract is cross-platform because its accepted behavior stops at managed value storage, mutation, delegate identity/invocation, and equality. It does not establish `HwndSource`, HWND creation, window-class registration, native parenting, style application, transparency, focus restoration, menu-mode focus, input-root preprocessing, non-client layout, message-loop integration, hook installation, Windows execution, or equivalent Linux/macOS window behavior.

The [dated validation dossier](validation/hwnd-source-parameters-2026-10-19/README.md) records the WPF 10.0.13 authority, exact-base guard, strict four-target builds, focused behavior, whole-file coverage, metadata comparisons, package delivery, negative controls, independent source and archive review, and clean replay.
