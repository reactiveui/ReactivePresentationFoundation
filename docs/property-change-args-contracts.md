# Dependency-property change arguments

`DependencyPropertyChangedEventArgs` matches WPF's nullable contract for its
constructor, `Property`, `OldValue`, `NewValue`, and `Equals(object)` boundaries.
Ordinary WPF code can compile through the RPF SDK with nullable warnings treated
as errors:

```csharp
var change = new DependencyPropertyChangedEventArgs(
    property: property, oldValue: 7, newValue: 8);
int previous = (int)change.OldValue;
int current = (int)change.NewValue;
```

The public reference-valued positions use WPF's oblivious annotations. Values
still represent the actual dependency-property values and may be null. A null
property identity is not made valid by these annotations; existing runtime
validation is unchanged.

This change corrects compile-time compatibility without changing member names,
CLR signatures, equality, constructor validation, execution bodies or storage.
Nullable analysis remains enabled in executable and internal code. Existing WPF
source needs no adapter, null-forgiving operator or warning suppression.

See the [portable C# compatibility fixture](../validation/PropertyChangeArgsContracts/README.md)
and [local validation receipts](validation/property-change-args-contracts/README.md).
