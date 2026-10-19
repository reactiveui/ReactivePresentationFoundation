# Query-continue-drag event payload

> **Publication status:** **Bounded accepted** for the passive managed carrier, delegate, exact localized validation behavior, and typed dispatch. Strict `RPF.PresentationCore` builds passed for all four target frameworks; the analyzer-corrected `net10.0` fixture built cleanly and passed all six focused tests; the two selected executable files reached 20/20 lines and 6/6 branches; the final normal package passed its four-target layout, README, link, and exclusion checks; and retained WPF REF/runtime, four owner-build candidates, and four package-build actors passed the selected declared-metadata and symbolic-IL gates. Per-TFM no-load resource-manifest extraction, the complete repository project matrix, the planned mutation suite, Windows execution, and broader WPF parity remain open.

`System.Windows.QueryContinueDragEventArgs` carries the input snapshot and requested outcome used when a drag source decides whether to continue. `System.Windows.QueryContinueDragEventHandler` is its synchronous typed handler. Both types belong to namespace `System.Windows` and the physical strong-named `PresentationCore` assembly supplied by `RPF.PresentationCore`.

```csharp
public sealed class QueryContinueDragEventArgs : RoutedEventArgs
{
    // The runtime constructor is internal, not public.
    public bool EscapePressed { get; }
    public DragDropKeyStates KeyStates { get; }
    public DragAction Action { get; set; }
}

public delegate void QueryContinueDragEventHandler(
    object sender,
    QueryContinueDragEventArgs e);
```

Application code cannot construct the payload through a public constructor. A producer is expected to create it and route it to handlers. This cohort does not supply such a producer or register a query-continue-drag event.

## Read the input snapshot

`EscapePressed` is the Boolean supplied at construction. It reports whether Escape was pressed in the producer's snapshot; reading it does not cancel the operation and it is not coupled to `Action`.

`KeyStates` preserves the supplied `DragDropKeyStates` bits. The defined flags are:

| Flag | Value |
| --- | ---: |
| `None` | `0` |
| `LeftMouseButton` | `1` |
| `RightMouseButton` | `2` |
| `ShiftKey` | `4` |
| `ControlKey` | `8` |
| `MiddleMouseButton` | `16` |
| `AltKey` | `32` |

The six nonzero flags can be combined. Construction performs the genuine debug-only undefined-bit diagnostic, then stores the original enum unchanged. Undefined bits are not masked, normalized, or rejected by an exception. Consumers should still treat them as undefined rather than assign them meaning.

A handler can inspect the snapshot and request an outcome:

```csharp
using System.Windows;

QueryContinueDragEventHandler decide = (sender, e) =>
{
    if (e.EscapePressed)
    {
        e.Action = DragAction.Cancel;
    }
    else if ((e.KeyStates & DragDropKeyStates.LeftMouseButton) == 0)
    {
        e.Action = DragAction.Drop;
    }
};
```

This snippet declares a callback. It does not subscribe to an event, start a drag, poll an input device, or perform the requested action.

## Choose the requested action

`Action` initially equals `DragAction.Continue` because its canonical numeric value is zero. The setter accepts exactly these three values:

| Action | Value | Requested meaning for a separate producer |
| --- | ---: | --- |
| `Continue` | `0` | Keep the drag operation active. |
| `Drop` | `1` | Complete the drag as a drop. |
| `Cancel` | `2` | Cancel the drag operation. |

The payload only records the choice. It does not continue, drop, or cancel anything itself. `EscapePressed` does not automatically change `Action`, and changing `Action` does not change the input snapshot.

Every other underlying integer throws `ArgumentException`. Validation occurs before storage, so a failed assignment leaves the preceding action unchanged. The exception is constructed with the message-only overload: `ParamName` is null. The inserted format argument is the literal text `value`, rather than the rejected numeric enum value.

The resource lookup uses `CurrentUICulture`; composite formatting uses `CurrentCulture`. The exact neutral format is `'{0}' DragAction is not valid.`, producing `'value' DragAction is not valid.` Unsupported specific cultures follow normal `ResourceManager` fallback. For example, `fr-FR` resolves the retained `fr` format and produces `DragAction 'value' non valide.` The [canonical resource catalog](validation/query-continue-drag-2026-10-18/RESOURCE-CATALOG.tsv) lists the neutral and 13 satellite values exactly.

## Routed dispatch

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)` override casts `genericHandler` to `QueryContinueDragEventHandler` and invokes it as `handler(genericTarget, this)`.

The exact sender and payload references pass through unchanged, including a null sender. Multicast handlers run in invocation order and share the same mutable `Action`; a value assigned by one handler is visible to the next. A handler exception propagates unchanged and stops later callbacks. An incompatible delegate fails at the typed cast with `InvalidCastException`, while a null handler fails on invocation with `NullReferenceException`.

Construction calls the parameterless `RoutedEventArgs` base constructor. Before any separate producer supplies routing state, `RoutedEvent`, `Source`, and `OriginalSource` are null and `Handled` is false. The inherited fields remain separate from `EscapePressed`, `KeyStates`, and `Action`. See [routed event arguments](routed-event-arguments.md) for the broader base contract, while keeping its candidate-specific fallback paths distinct from this payload's typed override.

The delegate reference parameters are nullable-oblivious for WPF compatibility. That metadata shape does not add runtime null guards to direct delegate invocation.

## Managed and platform boundary

The reviewed payload uses managed storage, culture/resource lookup, argument validation, and delegate invocation. The retained Linux fixture establishes the selected storage, validation, localization, exception, and direct typed-dispatch behavior on its `net10.0` actor. Strict owner builds establish that `RPF.PresentationCore` compiles without warnings or errors for all four repository target frameworks. Retained no-load profiles establish the selected payload/handler metadata and symbolic IL against the official WPF 10.0.13 actors, including exact selected equality between distinct owner-build and final package-build actors. The final normal package inspection establishes the expected primary, XML, satellite, README-link, and payload-exclusion layout.

This cohort does not add or establish:

- `DragDrop`, `DoDragDrop`, a drag source, drop target, drag loop, or OLE data transfer;
- `QueryContinueDrag` or `PreviewQueryContinueDrag` registration, subscription, production, routing, or `UIElement` integration;
- input-device polling, capture, Escape-key detection, mouse-button state production, or gesture behavior;
- interpretation or execution of `Continue`, `Drop`, or `Cancel` by a platform backend;
- cursor feedback, hit testing, windowing, rendering, native calls, or Windows services;
- execution on genuine Windows WPF or whole cross-platform drag-and-drop compatibility.

Portable managed execution validates only the selected carrier, resource, exception, and direct typed-dispatch contract on its recorded actor. Static metadata/IL and package inspection add no Windows lifecycle evidence. The [dated validation dossier](validation/query-continue-drag-2026-10-18/README.md) records the exact WPF 10.0.13 provenance, retained results, the unrelated repository test-build blocker, and every remaining boundary.
