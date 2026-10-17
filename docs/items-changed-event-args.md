# Items-changed event arguments

`System.Windows.Controls.Primitives.ItemsChangedEventArgs` is a public, unsealed `EventArgs` subclass in `PresentationFramework`. It carries an action, current and previous generator positions, an item count, and a UI-element count. It has no public constructor and no parameterless constructor.

## Construction and retained values

The implementation has two internal constructors:

```csharp
internal ItemsChangedEventArgs(NotifyCollectionChangedAction action,
    GeneratorPosition position, GeneratorPosition oldPosition,
    int itemCount, int itemUICount);

internal ItemsChangedEventArgs(NotifyCollectionChangedAction action,
    GeneratorPosition position, int itemCount, int itemUICount);
```

The five-parameter constructor retains every argument unchanged. The four-parameter constructor sets `OldPosition` to exactly `new GeneratorPosition(-1, 0)`. This sentinel is independent of the supplied action and current position; it is not the default struct value `(0, 0)`.

`Action`, `Position`, `OldPosition`, `ItemCount`, and `ItemUICount` have public getters and no setters. Five private readonly fields store the payload. Construction performs no validation or normalization: undefined `NotifyCollectionChangedAction` values, negative counts, zero, and integer-boundary values are retained. The two counts are independent; no relationship between them is enforced.

Both positions are [GeneratorPosition](generator-position.md) struct snapshots. Mutating a position originally supplied to a constructor, or a local copy returned by either getter, does not change the event arguments.

## Event handler

`ItemsChangedEventHandler` is a public delegate in the same namespace and assembly, with the signature `void (object sender, ItemsChangedEventArgs e)`. Ordinary invocation passes the supplied references unchanged, including null references. Combination and removal follow standard multicast delegate behavior: subscribers run in order, and an exception propagates to the caller and prevents later subscribers from running.

```csharp
ItemsChangedEventHandler handler = (sender, e) =>
    Console.WriteLine($"{e.Action}: {e.ItemCount} items, {e.ItemUICount} UI elements");
```

## Validation scope

The [parity fixture](../validation/ItemsChangedEventArgsParityV1458/README.md) contains metadata, payload, struct-copy, and delegate checks, including a caller compiled against genuine WindowsDesktop reference assemblies. Accepted .NET 10 verification recorded 6/6 focused tests passing, a passing official-reference-compiled caller on the physical candidate closure, raw public/protected metadata equality, and whole-file coverage of 14/14 executable lines and 0/0 branches. Execution used .NET 10.0.13. See the [accepted evidence dossier](validation/generator-routed-contracts-2026-10-17/README.md).

This scope covers the standalone event-data class and delegate. It does not establish `ItemsControl` integration, an item-container generation engine, collection-to-position mapping, virtualization, layout, rendering, or native platform behavior.
