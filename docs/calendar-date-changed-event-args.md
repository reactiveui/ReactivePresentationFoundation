# Calendar date change event arguments

> **Status:** `System.Windows.Controls.CalendarDateChangedEventArgs` is a bounded accepted passive `PresentationFramework` carrier. RPF supplies no `Calendar` event producer.

`CalendarDateChangedEventArgs` carries a previous display date and a newly displayed date. A consumer that receives an instance can read both nullable values:

```csharp
using System.Windows.Controls;

static void Inspect(CalendarDateChangedEventArgs args)
{
    DateTime? previous = args.RemovedDate;
    DateTime? current = args.AddedDate;
}
```

## Construction and stored values

The only declared constructor is internal:

```csharp
internal CalendarDateChangedEventArgs(DateTime? removedDate, DateTime? addedDate)
```

The previous date comes first. Construction assigns `RemovedDate` and then `AddedDate`, without validation, conversion, normalization, or comparison. Each value can independently be null. Non-null `DateTime` values retain their ticks and `Kind`; equal dates and dates in either chronological order are accepted.

Both properties expose public getters and genuine private auto-property setters. Application code cannot call the constructor or setters through ordinary C#. The type is public and unsealed, but the internal constructor also prevents an external assembly from creating an ordinary derived instance. Reflection can exercise the internal and private members; it does not make them supported public construction or mutation APIs.

The class derives directly from `RoutedEventArgs`. Its constructor does not assign an inherited `RoutedEvent` or `Source`, so those values remain null after construction. Changing inherited routed-event state does not change either stored date.

## Ownership and producer boundary

The physical owner is `PresentationFramework.dll`, and the full type name is `System.Windows.Controls.CalendarDateChangedEventArgs`. The class itself declares no event, delegate, callback, validation hook, calendar calculation, time-zone conversion, or delivery behavior.

Genuine WPF uses this payload for calendar date changes. This RPF slice supplies only the carrier declaration and its direct storage behavior. RPF has no `Calendar` control path that constructs or raises this payload and no `DisplayDateChanged` or other Calendar event producer. Applications therefore cannot receive an instance through a supported public RPF event path.

## Validation scope

The [dated validation dossier](validation/calendar-date-changed-event-args-2026-10-19/README.md) records the exact WPF 10.0.13 source, reference, and runtime authorities; strict .NET 8–11 builds for the changed production and test sources; 7/7 focused tests on every target; 100% whole-file line and branch rates; matching candidate/runtime decompilation; official-reference, source, and package callers; and the four-target package.

The repository's full product analyzer graph remains on HOLD: the retained exact-`24dea60c` graph reports 672 pre-existing analyzer errors across unrelated dependency sources. The exact changed production and test sources themselves pass strict analyzers with zero warnings and zero errors on every supported target. The record does not establish a Calendar producer, routed-event delivery, control integration, native behavior, Windows execution, or complete WPF parity.
