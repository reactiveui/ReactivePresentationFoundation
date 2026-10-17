# Scroll change event arguments

`System.Windows.Controls.ScrollChangedEventArgs` is a public, unsealed
`RoutedEventArgs` subclass in PresentationFramework. It carries scrolling-state
values for `ScrollChangedEventHandler(object sender, ScrollChangedEventArgs e)`.
Applications can read a supplied payload and handle the typed delegate; there is
no public constructor.

## Payload values

The sole declared constructor is internal, with this parameter order:

```csharp
internal ScrollChangedEventArgs(
    Vector offset, Vector offsetChange,
    Size extent, Vector extentChange,
    Size viewport, Vector viewportChange)
```

Each parameter is stored as a value-type copy. The twelve declared public
properties return `double` components and have no setters:

| Constructor value | Horizontal/width component | Vertical/height component |
| --- | --- | --- |
| `offset` | `HorizontalOffset` | `VerticalOffset` |
| `offsetChange` | `HorizontalChange` | `VerticalChange` |
| `extent` | `ExtentWidth` | `ExtentHeight` |
| `extentChange` | `ExtentWidthChange` | `ExtentHeightChange` |
| `viewport` | `ViewportWidth` | `ViewportHeight` |
| `viewportChange` | `ViewportWidthChange` | `ViewportHeightChange` |

The constructor performs no additional validation, normalization, or delta
calculation. Changing a caller's `Vector` or `Size` variable after construction
does not change the payload. Default values produce zero components.
`Size.Empty` is retained: its width and height read as negative infinity.
Vector components are retained unchanged, including negative values, signed
zero, NaN, infinities, finite extremes, and subnormal values. These statements
describe values already present in the supplied structs; they do not change
`Size`'s own construction rules.

The inherited routed-event state is separate from these components. Initially,
`RoutedEvent`, `Source`, and `OriginalSource` are null and `Handled` is false.
Updating inherited state does not alter the stored scrolling values. See
[routed event arguments](routed-event-arguments.md).

## Typed handlers

```csharp
using System.Windows.Controls;

ScrollChangedEventHandler handler = (sender, e) =>
{
    double horizontalDelta = e.HorizontalChange;
    double verticalDelta = e.VerticalChange;
    // Consume the supplied scrolling-state changes here.
};
```

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)`
override casts the delegate to `ScrollChangedEventHandler` and calls it with the
supplied target and the same payload instance. A null target reaches the handler
unchanged. A delegate of another type throws `InvalidCastException`; a null
delegate throws `NullReferenceException`. Multicast handlers run in invocation
order, share the same payload, and stop when a handler throws. That exception
propagates unchanged.

## Scope and verification

The [validation fixture](../validation/ScrollChangedEventArgsParityV1457/README.md)
contains constructor, component, boundary, dispatch, and custom routed-event
checks. Its route check registers a separate direct event on `UIElement`; it
does not establish `ScrollViewer.ScrollChanged` integration or a scrolling
engine. Accepted .NET 10 verification recorded 3/3 focused tests passing, a passing official-reference-compiled caller on the physical candidate closure, raw public/protected metadata equality, and whole-file coverage of 23/23 executable lines and 0/0 branches. Execution used .NET 10.0.13. See the [accepted evidence dossier](validation/generator-routed-contracts-2026-10-17/README.md). This does not establish other-framework acceptance or Windows WPF runtime execution.
