# Reactive property store

[Docs](../README.md) > [Reactive](README.md) > Reactive property store

**In one line:** `ReactivePropertyStore` holds named values that you can observe, without any control.

`ReactivePropertyStore` is in the `RPF.Core` package and namespace. This is an advanced tool: most apps do not need it.

For a property on a control, use a [dependency property](../fundamentals/dependency-properties.md), the standard WPF way. Use the store for observable values in plain C# code.

## Store and read a value

A `ReactiveProperty<T>` is a key that names one value. It has a name, a default value and an optional check. The store holds the values.

```csharp
using RPF.Core;

var width = new ReactiveProperty<float>(
    "Width",
    80,
    static value => value >= 0 && float.IsFinite(value));

var settings = new ReactivePropertyStore();

float before = settings.GetValue(width);   // 80, the default
settings.SetValue(width, 220);
float after = settings.GetValue(width);    // 220
settings.ClearValue(width);                // back to 80
```

If the check returns `false`, `SetValue` throws `ArgumentException`. The default value must also pass the check.

One `ReactiveProperty<T>` can be used with many stores. Each store keeps its own value.

> [!WARNING]
> **Watch out: same name, different type.** This is not the `ReactiveProperty` from the ReactiveUI libraries.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    key(["One key: width, default 80"]):::model
    first(["First store: holds 220"]):::view
    second(["Second store: nothing set, reads 80"]):::view
    key -->|"used with"| first
    key -->|"used with"| second
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Observe a value

```csharp
using ReactiveUI.Primitives;
using RPF.Core;

IDisposable subscription = settings.ObserveValue(width)
    .Subscribe(value => Console.WriteLine($"Width is {value}"));
```

`ObserveValue` sends the current value, then each change. Call `subscription.Dispose()` to stop.

## Observe old and new values

`ObserveChanges` sends nothing when you subscribe. For each change, it sends a `ReactivePropertyChange<T>`.

```csharp
IDisposable changes = settings.ObserveChanges(width)
    .Subscribe(static change =>
        Console.WriteLine($"{change.Property.Name}: {change.OldValue} to {change.NewValue}"));
```

Setting a value equal to the current one sends nothing.

## Look up the members

| Member | What it does |
| --- | --- |
| `GetValue(property)` | Returns the set value, or the default. |
| `SetValue(property, value)` | Checks and stores a value. |
| `ClearValue(property)` | Removes the set value. |
| `HasLocalValue(property)` | Says whether a value has been set. |
| `ObserveValue(property)` | Sends the current value and each change. |
| `ObserveChanges(property)` | Sends the old and new value of each change. |
| `CheckAccess()` | Says whether you are on the store's thread. |
| `VerifyAccess()` | Throws if you are not on the store's thread. |

## Stay on one thread

> [!WARNING]
> **Watch out: a store belongs to one thread.** Reading, writing or subscribing from a thread other than its creator throws `InvalidOperationException`.

## Know what it is not for

The portable backend uses this store inside its dependency properties.

> [!IMPORTANT]
> **Limit: no dependency property features.** Using the store yourself does not give you them.

| The store does not provide | Use instead |
| --- | --- |
| XAML data binding | A dependency property, or a class with `INotifyPropertyChanged` |
| Styles, animation or values passed down from a parent control | A dependency property |
| A way to move work between threads | A [sequencer](scheduling.md) |

For most view models, a [`BehaviorSignal<T>`](view-models.md) is simpler.

## Add the package

A portable app already has `RPF.Core` through the RPF packages. On the `WindowsWpf` backend, add it yourself.

```xml
<ItemGroup>
  <PackageReference Include="RPF.Core" Version="VERSION" />
</ItemGroup>
```

`VERSION` is the version of the RPF packages that you installed.

## Go deeper

### How it works

The types are [`ReactivePropertyStore`, `ReactiveProperty<T>` and `ReactivePropertyChange<T>`](../reference/rpf-core-and-platform.md). Set values live in a dictionary that is keyed by the property object. Two properties with the same name stay separate.

`SetValue` works in this order:

1. Check the thread.
2. Run the check function.
3. Store the value.
4. Compare it with the old value, using `EqualityComparer<T>.Default`.
5. Call the subscribers, on the same thread, before it returns.

`ObserveValue` subscribes to changes first and then sends the current value.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The property name is empty or only spaces | `ArgumentException` |
| The default value fails the check | `ArgumentException` from the constructor |
| `property` is `null` | `ArgumentNullException` |
| Set the default on a property with no set value | Stored. `HasLocalValue` is `true`. No notification. |
| `ClearValue` with no set value | Nothing happens. |
| A subscriber throws | The value stays stored. Later subscribers miss the change. |

> [!WARNING]
> **Watch out: setting a value inside its own subscriber.** Later subscribers get the newer change first and then the older one.

### Threading

Every read, write and subscribe needs the creating thread. You can dispose a subscription from any thread. That call waits for a callback that is running.

### Performance

- Value types are boxed when stored.
- Subscribing and disposing copy the subscriber array.
- A change visits every subscriber of the store, including those of other properties.

### Source

- `src/RPF.Core/ReactivePropertyStore.cs`
- `src/RPF.Core/ReactiveProperty.cs`
- `src/RPF.Core/ReactivePropertyChange.cs`

## See also

- [Observables and view models](view-models.md)
- [Observe properties](observe-properties.md)
- [Dependency properties](../fundamentals/dependency-properties.md)
