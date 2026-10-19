# Expected symbolic IL and behavior

Final admission compares decoded symbolic operations and owner-qualified operands in their emitted order. Numeric metadata tokens, method RVA, and MVID are compiler/build facts and are not equality keys. The selected field, property, method, parameter, and instruction block order remains exact, so any order drift fails comparison.

The runtime and every candidate constructor must perform this sequence:

```text
ldarg.0
call System.Object::.ctor()
ldarg.0
ldarg.1
call System.Windows.Diagnostics.XamlSourceInfo::set_SourceUri(System.Uri)
ldarg.0
ldarg.2
call System.Windows.Diagnostics.XamlSourceInfo::set_LineNumber(System.Int32)
ldarg.0
ldarg.3
call System.Windows.Diagnostics.XamlSourceInfo::set_LinePosition(System.Int32)
ret
```

Release admission compares the exact decoded instruction sequence and rejects calls to guards, URI cloning/conversion, integer comparisons, normalization, arithmetic, exception construction, native code, or any different field/property target. Passing `null` must complete and preserve null. All `Int32` bit patterns must be stored unchanged.

Each getter is exactly `ldarg.0`, `ldfld` of its same-named backing field, `ret`. Each private setter is exactly `ldarg.0`, `ldarg.1`, `stfld` of its same-named backing field, `ret`. The source URI is reference storage: the object returned by `SourceUri` is the exact constructor input.

The REF constructor/getter bodies are reference-assembly placeholders and are not executable behavior authority. Record them without comparing their bodies to the implementation. REF member declarations and implementation runtime bodies are complementary profiles.
