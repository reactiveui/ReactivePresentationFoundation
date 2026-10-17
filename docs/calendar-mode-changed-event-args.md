# Calendar mode change event arguments

`System.Windows.Controls.CalendarModeChangedEventArgs` is a public, unsealed class derived from `System.Windows.RoutedEventArgs` in `PresentationFramework`. It holds the previous and current calendar display modes.

## Constructing the payload

The public constructor is `CalendarModeChangedEventArgs(CalendarMode oldMode, CalendarMode newMode)`: the previous mode comes first, followed by the current mode. The public `OldMode` and `NewMode` properties have getters only.

```csharp
using System.Windows.Controls;

var args = new CalendarModeChangedEventArgs(CalendarMode.Month, CalendarMode.Year);
CalendarMode previous = args.OldMode; // Month
CalendarMode current = args.NewMode;  // Year
```

Both values are stored unchanged. Equal values are accepted, as are undefined enum values such as `(CalendarMode)(-1)`. Construction performs no enum validation and does not require the modes to differ.

## Inherited routed event state

Construction leaves the inherited `RoutedEvent` and `Source` properties null and `Handled` false. Those inherited properties remain independently mutable; changing them does not change `OldMode` or `NewMode`. The class declares no event handler dispatch override and can be subclassed.

Creating this payload does not register or raise an event. This contract does not establish a `Calendar` control implementation, a display mode change producer, or event delivery behavior.

## Validation scope

The [fixture README](../validation/CalendarModeChangedArgsParityV1664/README.md) describes the retained canonical source and checks.

The [joint acceptance dossier](validation/media-event-payloads-2026-10-17/README.md) records passing raw metadata comparison, genuine-reference callers and the first combined 17-case execution. Whole-source line coverage is 6/6 (100%); there are no conditional branches (0/0, percentage null). Accepted source SHA-256: `B40E2CA2A478A88EAFD4C8E5B5AC805EDBADE7E1F22DB620FFD0599C97AD4BAE`. These checks cover standalone payload contracts and do not establish an event producer, owner integration or Windows-runtime replay.
