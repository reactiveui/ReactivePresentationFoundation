# Ink-canvas selection-editing event data

> **Status:** `System.Windows.Controls.InkCanvasSelectionEditingEventArgs` and `InkCanvasSelectionEditingEventHandler` form a bounded accepted passive `PresentationFramework` contract in technical commit `ccfcefd0aa05a5c11e9390a1a1a926d141526c03`. The payload describes original and proposed selection bounds and carries an inherited cancellation decision. RPF does not currently provide `InkCanvas`, a selection-editing producer, input handling, rendering, or routed-event delivery.

Consumer code can inspect a payload supplied by an internal producer and use the typed handler signature:

```csharp
using System.Windows.Controls;

static void OnSelectionEditing(
    object sender,
    InkCanvasSelectionEditingEventArgs e)
{
    if (e.NewRectangle.Width < 20)
    {
        e.Cancel = true;
    }
}

InkCanvasSelectionEditingEventHandler handler = OnSelectionEditing;
```

The class has no public constructor. Declaring or directly invoking the delegate does not register or raise an event and does not edit a selection.

## Rectangle and cancellation contract

The sole internal constructor takes `(Rect oldRectangle, Rect newRectangle)`. Because `Rect` is a value type, construction snapshots both arguments. `OldRectangle` is getter-only. `NewRectangle` has a public getter and setter so a handler can replace the proposed bounds. The inherited `CancelEventArgs.Cancel` property starts as `false` and changes independently of both rectangles.

Both rectangle getters return value copies. Mutating a local copy does not change the stored payload; changing the proposed rectangle requires assigning `NewRectangle`.

## Metadata, storage, and delegate

The public class is concrete, unsealed, and derives directly from `CancelEventArgs`. Its complete declared storage consists of mutable private `Rect` fields named `_oldRectangle` and `_newRectangle`. The internal constructor calls the base constructor, then stores old and new rectangles in that order. `OldRectangle` reads the old field; the `NewRectangle` accessors read and write the new field.

The public nullable-oblivious delegate signature is `void (object sender, InkCanvasSelectionEditingEventArgs e)`. Its generated surface contains the runtime-implemented constructor plus `Invoke`, `BeginInvoke`, and `EndInvoke`. Direct invocation preserves sender and payload identity; multicast ordering and removal follow ordinary delegate behavior.

All 303 declared public/protected metadata leaves across the carrier and delegate match both Microsoft.WindowsDesktop.App.Ref 10.0.13 and Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13, including nullable encodings. Candidate and official runtime symbolic IL match after their identifying label line, including constructor field order and every accessor storage operation. Both public types are physically owned by `PresentationFramework`.

## Delivery, validation, and limits

Strict source and package builds completed with zero warnings and zero errors for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Source and package callers passed once on every target. The focused `net10.0` run passed 6/6 tests, and the official-WPF-reference-compiled caller passed when bound to the candidate physical closure. Whole changed-production coverage is 7/7 executable lines; the file contains zero executable branch points.

The validated version `10.0.13-passive4007` contains an exact seven-package dependency closure. The [dated validation dossier](validation/ink-canvas-selection-editing-event-2026-10-20/README.md) and its [machine-readable acceptance manifest](validation/ink-canvas-selection-editing-event-2026-10-20/manifest.json) bind these results to exact technical commit `ccfcefd0aa05a5c11e9390a1a1a926d141526c03` and the committed validation records.

This accepted slice supplies only passive managed event data and a typed delegate. It does not supply `InkCanvas`, selection discovery or mutation, moving or resizing logic, event registration or production, routed-event dispatch, stylus or mouse input, rendering, platform integration, or native Windows execution.
