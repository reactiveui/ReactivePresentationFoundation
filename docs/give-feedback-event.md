# Give-feedback event payload

> **Publication status:** Accepted as a bounded managed RPF contract on 18 October 2026. The retained validation record covers all four target frameworks, five focused tests, 100% measured executable-line coverage, and exact public metadata equality with genuine WPF 10.0.13 reference and runtime assemblies.

`System.Windows.GiveFeedbackEventArgs` carries two pieces of state for drag-feedback dispatch: a `DragDropEffects` value and a mutable request to use default cursors. `System.Windows.GiveFeedbackEventHandler` is its synchronous typed handler. Both types belong to physical assembly `PresentationCore` and namespace `System.Windows`.

```csharp
public sealed class GiveFeedbackEventArgs : RoutedEventArgs
{
    // The constructor is internal, not public.
    public DragDropEffects Effects { get; }
    public bool UseDefaultCursors { get; set; }
}

public delegate void GiveFeedbackEventHandler(
    object sender,
    GiveFeedbackEventArgs e);
```

The reference parameters are nullable-oblivious, matching genuine WPF. The payload has no public constructor. Application code is expected to receive an instance from a producer and can read `Effects` or change `UseDefaultCursors`; these two declarations do not provide that producer or an event to subscribe to.

## Stored state

The internal constructor stores `effects` in a private mutable `_effects` field and exposes it through getter-only `Effects`. It stores `useDefaultCursors` independently in private mutable `_useDefaultCursors`; the `UseDefaultCursors` getter and setter read and replace only that Boolean.

There is no public setter for `Effects`, no normalization of combined flags, and no coupling between the properties. Changing `UseDefaultCursors` leaves `Effects` unchanged. Setting the Boolean records a request for a separately implemented drag-feedback producer; it does not create a cursor, choose a platform cursor, or alter the pointer by itself.

A handler can use the payload like this when a producer supplies it:

```csharp
using System.Windows;

GiveFeedbackEventHandler preferFrameworkCursors = (sender, e) =>
{
    if ((e.Effects & DragDropEffects.Move) != 0)
    {
        e.UseDefaultCursors = true;
    }
};
```

This snippet declares a caller-owned callback. It does not subscribe to or produce a drag event.

## Effect-mask diagnostic and value retention

The WPF validity rule allows the `Copy`, `Move`, `Link`, and signed `Scroll` bits in any combination:

| Name | Signed value | Bit contribution |
| --- | ---: | --- |
| `None` | `0` | no bits |
| `Copy` | `1` | bit 0 |
| `Move` | `2` | bit 1 |
| `Link` | `4` | bit 2 |
| `Scroll` | `int.MinValue` | bit 31 |
| `All` | `Scroll | Copy | Move` (`-2147483645`) | bits 31, 0, and 1; it does not include `Link` |

OR-ing every named value produces the effective allowed mask `0x80000007`. There are 16 allowed masks: every combination of the three low bits, with or without `Scroll`. The constructor checks whether any bit outside that mask is present.

That check is diagnostic. An undefined bit does not cause `ArgumentException`, `ArgumentOutOfRangeException`, normalization, or rejection. WPF calls `Debug.Fail("Invalid effects")` and then stores the original enum value. The corrected source preserves that behavior by inlining the mask expression; it does not add the original proposal's private validator method or a partial `DragDrop` service. In builds where the conditional debug call is omitted, the diagnostic has no runtime effect. The class itself declares no validation exception path.

## Typed dispatch and exceptions

The protected routed-event hook casts its generic delegate to `GiveFeedbackEventHandler` and invokes it as `handler(genericTarget, this)`. The exact sender and payload references pass through unchanged, including a null sender. Multicast handlers run in normal delegate order, and a mutation to `UseDefaultCursors` is visible to later handlers and to the caller.

Normal delegate failure behavior is retained:

- an incompatible delegate supplied to the protected hook fails at the cast with `InvalidCastException`;
- a null handler fails when invoked with `NullReferenceException`;
- a handler exception propagates without translation, and normal multicast short-circuit behavior applies.

Those failures concern misuse of the protected dispatch hook or the handler itself. They are separate from the effect-mask diagnostic, which declares no validation exception.

## Managed and platform boundary

The accepted source uses existing managed `RoutedEventArgs`, `DragDropEffects`, `Delegate`, and `object` contracts. The retained gates establish storage, mutation, metadata, and direct managed dispatch on .NET 10.0.13 for Linux, plus strict compilation for `net8.0`, `net9.0`, `net10.0`, and `net11.0`.

This cohort does not add or establish:

- a `DragDrop` class, `DoDragDrop`, drag source, drop target, or drag loop;
- give-feedback routed-event registration, event production, or framework subscription;
- cursor lookup, custom/default cursor selection, pointer updates, or a native cursor backend;
- mouse, keyboard, stylus, touch, windowing, visual, rendering, or operating-system integration;
- Windows WPF execution or full cross-platform drag-and-drop behavior.

The [dated validation dossier](validation/give-feedback-event-2026-10-18/README.md) records the exact source/reference/runtime/license pins, executed results, evidence manifest, and bounded acceptance decision.
