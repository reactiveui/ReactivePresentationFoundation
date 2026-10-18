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

The existing internal three-argument registration path retains its adapters.
`EventHandler<RoutedEventArgs>` registrations and delegates whose types differ
from a registered event's `HandlerType` invoke their adapter directly, bypassing
the virtual hook. Other registrations deliver the original delegate and current
route element to `InvokeEventHandler`. The base method uses the adapter only
for that exact active delegate. A replacement delegate passed to base uses
unadapted dispatch instead. Adapter context is saved and restored across nested
calls and exceptions. Matching adapters retain their existing null-target/event
permissiveness and propagate callback exceptions directly; typed input accessors
retain their adapters.

The new internal two-argument `InvokeHandler(Delegate handler, object target)`
provides access to the protected virtual hook for callers that are not derived
argument classes. It passes the original values to the override before base
validation and temporarily clears any active registration adapter, restoring it
in `finally`. An override can handle the call without calling base.

Without a matching adapter, base dispatch rejects a null handler first
(`genericHandler`), then a null target (`genericTarget`), then a missing
`RoutedEvent` (`InvalidOperationException`). It invokes `RoutedEventHandler`
directly and all other delegates, including `EventHandler<RoutedEventArgs>`,
through `Delegate.DynamicInvoke`. Direct callback failures propagate unchanged;
reflection dispatch retains its `TargetInvocationException` with the callback
failure as its inner exception. Multicast dispatch stops at the first failure.
This changes the earlier unadapted fallback's null-target/event acceptance and
exception unwrapping; it does not change the registration adapter path.

The private invocation boolean is set during the two-argument call and
unadapted base invocation, and reset to false in `finally`. A nested invocation
resets it to false rather than restoring a depth. It does not govern the source
or event setters. No user-input security lifecycle is implemented by this flag;
the active-route depth guard above remains separate.

The strict PresentationCore build and fresh exact public/protected metadata
comparisons against 10.0.13 reference and runtime assemblies passed. The
focused actual-product suite passed 10/10, and root measured 45/45 changed
executable lines and 18/18 branches covered across this slice. A historical
content routing test had a stale method-flag assertion; its corrected rerun
passed 14/14. See
[RoutedEventHandlerInfo](routed-event-handler-info.md) for the public value type
and its distinct direct-delegate path, and the
[validation record](../validation/RoutedEventDispatchV3152/README.md).

See [handled-event routing](handled-event-routing.md) for eligibility, traversal
and registration snapshots, and the
[validation record](../validation/RoutedEventArgs/README.md) for pinned evidence.
