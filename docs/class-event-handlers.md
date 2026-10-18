# Routed-event class handlers

`EventManager` provides both canonical class-registration overloads:

```csharp
EventManager.RegisterClassHandler(typeof(MyControl), activatedEvent, handler);
EventManager.RegisterClassHandler(typeof(MyControl), activatedEvent, observer,
    handledEventsToo: true);
```

Their signatures are `RegisterClassHandler(Type classType, RoutedEvent routedEvent,
Delegate handler)` and the same parameters followed by `bool handledEventsToo`.
The three-parameter overload defaults to ordinary, unhandled-only delivery.
Registration is retained globally for the exact type and event identity; there
is no class-handler removal API. Duplicate registrations remain separate.

## Delivery on UIElement routes

Real `UIElement.RaiseEvent` routes deliver these registrations for direct, bubble
and tunnel events. At each route element, RPF first runs its existing input hook
if the event is unhandled, then class handlers from the concrete type through
its base classes, then instance handlers. Registrations within each exact class
run in registration order. Input-hook precedence is the current RPF policy;
native WPF ordering has not been verified.

Eligibility is checked before every individual invocation, including every
member of a multicast delegate. Ordinary class and instance handlers require
`Handled == false`; `handledEventsToo` registrations run either way. Setting or
clearing `Handled` affects later invocations, and never stops route traversal.
Clearing it does not retroactively run an input hook skipped at that element.

The route and its class and instance handler arrays are captured before the
first callback. Callback-time registration, instance removal or tree mutation
does not change the active raise. A subsequent or nested raise captures the
then-current state. The registry lock protects publication and each element's
class-hierarchy snapshot; user callbacks run outside that lock. Concurrent
registrations may become visible between different route elements' snapshots:
there is no globally atomic snapshot across the route. Same-argument reentry
and failure cleanup retain the existing routed-event argument behavior.

## Validation and adapters

Null arguments throw `ArgumentNullException`. The class must derive from
`UIElement` or `ContentElement`; invalid classes throw `ArgumentException`.
For registered events, the delegate must exactly match `HandlerType` or be a
`RoutedEventHandler`. Synthetic events retain the existing adapter signature
policy: a void delegate with an exact `object` sender parameter and a
`RoutedEventArgs`-derived argument parameter. Unsupported signatures throw.

Adapters retain each original invocation-list entry. Matching custom/typed
registrations enter the protected virtual `RoutedEventArgs.InvokeEventHandler`
path; compatibility `EventHandler<RoutedEventArgs>` registrations and delegates
whose types differ from the registered `HandlerType` use the adapter directly.
These adapter calls propagate callback failures without `DynamicInvoke`
wrapping. See [routed event arguments](routed-event-arguments.md) for the separate
unadapted fallback and its reflection exception behavior. Class registration
does not force class static constructors.
These validation and adapter details are tested RPF policies, not a native
runtime differential.

## Compatibility and limits

Both overloads match public metadata and effective nullability from
`Microsoft.WindowsDesktop.App.Ref` 10.0.13: reference parameters have `Unknown`
read/write states; `bool` and `void` have `NotNull` states. The boolean is a
required parameter on the four-parameter overload, not an optional default.
Runtime null checks remain despite the canonical annotation states.

[ContentElement delivery](content-element-routing.md) is now implemented in
`a29f6f79`, with separate actual-product validation: a content-origin route
follows ContentOperations parents and then consecutive UIElement visual parents.
UIElement-origin routes still follow only consecutive UIElement visual parents.
There is no reverse visual-to-content bridge, PresentationFramework logical-tree
bridge, or `UIElement3D` route implementation. Official WPF runtime execution was unavailable on the Linux
host, so native input/device behavior and ordering remain unverified.

See the [validation record](../validation/ClassEventHandlers/README.md),
[instance handled-event routing](handled-event-routing.md) and
[event registration](routed-event-registration.md).
