# HWND DPI change event data

> **Status:** `System.Windows.HwndDpiChangedEventArgs` and `HwndDpiChangedEventHandler` form a bounded accepted passive `PresentationCore` contract in technical commit `cac60baa86f79cbca19242785b76b05e9f490524`. The payload exposes an old DPI scale, a new DPI scale, a suggested rectangle, and inherited handled state. RPF does not currently receive or dispatch `WM_DPICHANGED`, resize an HWND, or propagate a native DPI change through layout or rendering.

Consumer code can inspect a payload supplied by an internal producer and use the typed handler signature:

```csharp
using System.Windows;

static void OnHwndDpiChanged(object sender, HwndDpiChangedEventArgs e)
{
    DpiScale previous = e.OldDpi;
    DpiScale current = e.NewDpi;
    Rect suggestedBounds = e.SuggestedRect;

    e.Handled = true;
}

HwndDpiChangedEventHandler handler = OnHwndDpiChanged;
```

The class has no public constructor, so ordinary application code cannot create an instance through supported C#. Declaring or directly invoking the delegate does not register an event or connect the handler to a native window.

## Current payload constructor

The current implementation constructor is internal:

```csharp
internal HwndDpiChangedEventArgs(
    DpiScale oldDpi,
    DpiScale newDpi,
    Rect suggestedRect)
```

It calls `HandledEventArgs(false)` and stores all three values in private readonly fields. `OldDpi`, `NewDpi`, and `SuggestedRect` are public getter-only properties. `DpiScale` and `Rect` are value types, so construction and reads preserve value copies. The constructor adds no validation, normalization, scale comparison, rectangle adjustment, layout invalidation, or rendering work. It preserves default scales, nonfinite scale components, signed zero, and `Rect.Empty` as supplied.

The type is public and sealed and derives directly from `System.ComponentModel.HandledEventArgs`. The inherited `Handled` property starts as `false`, can be changed independently by a consumer, and does not alter the three stored values.

## Legacy native RECT conversion

The second constructor is also internal and carries a parameterless `[Obsolete]` marker:

```csharp
internal HwndDpiChangedEventArgs(
    double oldDpiX,
    double oldDpiY,
    double newDpiX,
    double newDpiY,
    IntPtr lParam)
```

It converts each raw DPI component to a scale by dividing by `96.0`. It then reads four signed 32-bit integers from `lParam` at byte offsets 0, 4, 8, and 12 in native `RECT` order: `left`, `top`, `right`, and `bottom`. The exposed rectangle is `Rect(left, top, right - left, bottom - top)`. This is a managed conversion of a legacy pointer payload. The internal caller remains responsible for providing a readable pointer and valid rectangle extents.

Both constructors initialize inherited handled state to `false`. Neither constructor registers for a Windows message, acknowledges a message, changes DPI awareness, applies the suggested rectangle, or changes an operating-system window.

## Typed handler and metadata

`HwndDpiChangedEventHandler` is the public delegate `void (object sender, HwndDpiChangedEventArgs e)`. Direct invocation preserves the supplied sender and payload references. Combination, ordering, and removal follow ordinary multicast-delegate behavior.

Both types are physically owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Their complete declared public/protected metadata, including nullable encodings, matches Microsoft.WindowsDesktop.App.Ref 10.0.13 exactly: 130 compared scalar leaves for the event-argument class and 159 for the delegate. The reference assembly exposes an internal parameterless stub constructor; it does not describe the implementation constructors. The two internal constructor signatures, parameter names, obsolete marker, storage behavior, and legacy conversion are checked against the pinned WPF source and runtime profile.

The accessible contract is exact, while private runtime layout is intentionally not claimed as identical. The WPF runtime uses mutable compiler-generated backing fields and private setters. RPF uses three readonly private fields and explicit public getters to preserve the getter-only reference contract without exposing runtime-private setters.

## Delivery, validation, and platform limit

RPF delivers the types through `RPF.PresentationCore` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The retained strict owner build for every target completed with zero warnings and zero errors. The focused `net10.0` run passed 6/6 tests. Whole-file production coverage is 17/17 executable lines; the file has zero executable branch points, so branch coverage is N/A. Source-project callers passed on all four targets, an unchanged WPF-reference-compiled caller passed against the candidate, and four isolated package callers passed against byte-matching package assets.

The [dated validation dossier](validation/hwnd-dpi-changed-event-args-2026-10-20/README.md) and its [machine-readable acceptance manifest](validation/hwnd-dpi-changed-event-args-2026-10-20/manifest.json) bind these statements to technical commit `cac60baa86f79cbca19242785b76b05e9f490524` and the retained WPF 10.0.13 records.

This accepted slice supplies the passive managed payload, legacy pointer-to-value conversion, and delegate. It does not supply an `HwndSource`, HWND ownership, `WM_DPICHANGED` reception or dispatch, per-monitor awareness negotiation, monitor transitions, suggested-window repositioning, non-client scaling, layout/rendering propagation, native Windows execution evidence, or equivalent behavior on Linux or macOS.
