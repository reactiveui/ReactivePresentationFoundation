# Dependency-property callbacks

`CoerceValueCallback` and `PropertyChangedCallback` retain the canonical WPF
signatures, including parameter names and nullable metadata:

```csharp
CoerceValueCallback coerce = (d, baseValue) => (int)baseValue + 1;
PropertyChangedCallback changed = (d, e) => Console.WriteLine(e.NewValue);

int result = (int)coerce(d: owner, baseValue: 7);
changed(d: owner, e: change);
```

Existing WPF source can use these callbacks through the RPF SDK without changing
method groups, named arguments, or nullable-warning settings. Reference-valued
positions have WPF's oblivious nullable contract. Nullable analysis remains
enabled in application code and RPF implementations.

Earlier RPF versions exposed `sender` and `args` as the names of
`PropertyChangedCallback` parameters. RPF-only callers using those named
arguments should use `d` and `e`; positional calls and existing binaries keep the
same CLR signature. This migration does not apply to ordinary WPF source, which
already uses the canonical names.

`CoerceValueCallback` is now declared alongside the other handwritten base
callbacks so its exact public nullable contract is explicit. The event generator
and dependency-property execution code are unchanged. Compiler-provided delegate
constructors and `Invoke`/`BeginInvoke`/`EndInvoke` retain their WPF metadata shape.
`ValidateValueCallback` and `DependencyPropertyChangedEventHandler` are unchanged.

See the [unchanged-source compatibility fixture](../validation/PropertyCallbackContracts/README.md)
and [local validation receipts](validation/property-callback-contracts/README.md).
