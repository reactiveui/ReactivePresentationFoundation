# Routed event arguments

`RoutedEventArgs` carries the event identifier, current reporting source, original
source and mutable handled state. Its public constructors accept no arguments,
a `RoutedEvent`, or a `RoutedEvent` and source. Derived arguments can override
`OnSetSource(object source)` to observe source changes and
`InvokeEventHandler(Delegate genericHandler, object genericTarget)` to specialize
delegate dispatch.

## Public reference contracts

The public/protected declarations and effective nullable states match
`Microsoft.WindowsDesktop.App.Ref` 10.0.13. Reference parameters and reference
properties have `Unknown` read/write nullability; `bool` and `void` have `NotNull`
states. These metadata states do not establish runtime null validation.

The retained reference XML describes source-change notification, type-specific
handler dispatch, mutable `Handled` (initially false), and an
`InvalidOperationException` when `RoutedEvent` changes during routing. It describes
`OriginalSource` as the original reporting source before adjustments, referring
to pure hit testing and class handling. RPF's managed source-history behavior
below does not establish native hit-testing or class-handler parity.

## RPF source history

These are tested candidate policies; their exact behavior has not been compared
with an official WPF runtime:

- Constructors accept null event/source values. Construction initializes fields
  directly without calling `OnSetSource`; a supplied non-null source initializes
  both `Source` and `OriginalSource`.
- The first non-null source becomes `OriginalSource` and remains there across
  later adjustments, clearing `Source`, and reuse in another route. Assigning
  null before any non-null source leaves original-source history uninitialized.
- Source changes use reference identity. Reassigning the identical object does
  nothing; distinct objects that compare equal still notify `OnSetSource`.
- `Source` and, when needed, `OriginalSource` update before the callback. Reentry
  can change them again, and callback exceptions do not roll back state.

`UIElement.RaiseEvent` fills a null `Source` with the raising element through the
setter. A non-null alternate source is retained. The handler's sender remains
the current route element, so it need not equal either source property.

## Active routes and virtual dispatch

RPF marks arguments active before source initialization or input hooks. Changing
`RoutedEvent` to a different identity, including null, then throws; assigning the
same identity is allowed. `Source` and `Handled` remain mutable. Nested raises
using the same arguments increment the active-route depth, and `finally` cleanup
restores it after normal completion or exceptions. An inner failure does not
release an outer route's guard. After all routes finish, the identifier can be
changed for reuse. These lifecycle details are candidate policies beyond the
reference XML's general active-route exception contract.

Every eligible registered delegate passes through the arguments' virtual
`InvokeEventHandler`, with its original delegate identity and current route
element. Base dispatch retains the registration's typed or compatibility adapter
only for that exact active delegate. If an override passes a replacement delegate
to the base method, dispatch follows the replacement's type instead. Adapter
context is saved and restored across nested invocations and exceptions, preventing
an inner registration's adapter from leaking into subsequent dispatch.

Outside a registration context, base dispatch supports `RoutedEventHandler`,
`EventHandler<RoutedEventArgs>` and other compatible delegates through fallback
invocation. It accepts a null target, rejects a null handler, and rethrows a
fallback handler's underlying exception without the reflection wrapper. These
adapter and fallback details are also candidate policies, not native parity
claims. Typed input accessors continue to work through their adapters.

See [handled-event routing](handled-event-routing.md) for eligibility, traversal
and registration snapshots, and the
[validation record](../validation/RoutedEventArgs/README.md) for pinned evidence.
