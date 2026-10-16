# Routed-event registration

`EventManager.RegisterRoutedEvent` creates a registered event identity with a name,
routing strategy, delegate type and original owner type:

```csharp
public static readonly RoutedEvent ActivatedEvent =
    EventManager.RegisterRoutedEvent(
        "Activated", RoutingStrategy.Bubble,
        typeof(RoutedEventHandler), typeof(MyControl));
```

The returned `RoutedEvent` exposes `Name`, `RoutingStrategy`, `HandlerType` and
`OwnerType`; `ToString()` returns `Name`. Registration requires a non-null,
nonempty name, a defined routing strategy, a delegate handler type and a non-null
owner type. Names must be unique within an owner type.

## Catalog and additional owners

`EventManager.GetRoutedEvents()` returns a snapshot of registered identities.
`GetRoutedEventsForOwner(typeof(MyControl))` searches that type and its base
classes, returning `null` when none match. Explicit interface ownership is not
inherited by implementing classes.

`ActivatedEvent.AddOwner(typeof(OtherControl))` associates the same identity with
another owner and returns that identity. `OwnerType` continues to identify the
original owner; adding an owner does not create another global catalog entry.

RPF currently compares names ordinally and case-sensitively within each exact
owner type. A derived type can register the same name as its base type. Repeating
`AddOwner` for the same identity and type succeeds; associating a different
identity with an existing owner-local name throws. Queries return independent
arrays of unique identities in global registration order. A single lock protects
publication, owner changes and query snapshots. Queries do not force owner
static constructors. Any non-null owner `Type`, including a value or interface
type, is accepted; handler types assignable to `Delegate` are accepted without
imposing a particular signature. These are tested candidate policies; their
native WPF behavior has not been verified.

## Existing synthetic identities

The additive RPF constructor `new RoutedEvent(name, routingStrategy)` remains
available, with `Bubble` as the default strategy. It creates an unregistered
synthetic identity: `HandlerType` and `OwnerType` are null, duplicate names remain
accepted, and it does not appear in catalog queries. Calling `AddOwner` on it
throws `InvalidOperationException`. Use `RegisterRoutedEvent` when catalog and
owner membership are needed.

## Compatibility scope

The canonical registry methods and `RoutedEvent` methods/properties match the
public declarations and effective nullability in
`Microsoft.WindowsDesktop.App.Ref` 10.0.13. The gate checks names, types, flags,
parameter metadata and recursive `NullabilityInfoContext` read/write states,
including array elements. Reference-type slots are `Unknown`; routing-strategy
method value slots are `NotNull`. The get-only `RoutingStrategy` property's
states are `NotNull` for reading and `Unknown` for writing. The additive public
constructor is recorded separately, retaining its original annotations and
defaults, and is excluded from canonical-member equality.

Public XML supports validation, base-owner lookup and its null result, identity
preservation by `AddOwner`, and `ToString()` returning the name. The unchanged
caller compiled against genuine reference assemblies executes against RPF,
including handler registration, raising and removal. This is public-contract
and candidate-execution evidence; official WPF runtime execution was unavailable
on the Linux host. Class-handler APIs/dispatch were outside this original
registry capture; see the separately validated current
[class-handler APIs and delivery](class-event-handlers.md). Generated event
registration remains future work.

See the [validation record](../validation/RoutedEventRegistry/README.md) for
coverage, provenance and reproduction commands, and
[handled-event routing](handled-event-routing.md) for instance delivery behavior.
