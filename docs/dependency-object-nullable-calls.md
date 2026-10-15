# Dependency-property call compatibility

RPF preserves WPF's nullable-oblivious public call boundaries for `DependencyObject.GetValue`, `ReadLocalValue`, both `SetValue` and `ClearValue` overloads, `SetCurrentValue`, and `CoerceValue`. Corresponding RPF overrides on `FrameworkElement`, `FrameworkContentElement`, `Freezable`, and `TextElement` expose the same nullable states. This lets ordinary WPF wrappers compile unchanged when nullable analysis and warnings-as-errors are enabled:

```csharp
public int Count
{
    get => (int)GetValue(CountProperty);
    set => SetValue(CountProperty, value);
}
```

The public reference types at these call boundaries are oblivious, matching the pinned WPF 10.0.13 reference contract. Existing RPF extensions and private implementation annotations retain nullable analysis. Nullable forwarding of a property identifier or key compiles as it does in WPF; it does not make a null identifier valid at runtime. Existing null checks, thread checks, coercion, expressions, current-value behavior, and local-value storage are unchanged.

This repair concerns source-level nullable compatibility. It preserves RPF's existing CLR slots, including separately tracked virtual-versus-nonvirtual differences. It does not normalize unrelated control properties or establish complete WPF API parity.

The [portable caller fixture](../validation/DependencyObjectNullableCalls/README.md) and [validation receipt](validation/dependency-object-nullable-calls/README.md) document the unchanged genuine-WPF/SDK source proof and implementation-preservation checks.
