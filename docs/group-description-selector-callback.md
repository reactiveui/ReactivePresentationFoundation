# GroupDescriptionSelectorCallback

`System.Windows.Data.GroupDescriptionSelectorCallback` is a public delegate in `PresentationFramework` with WPF's oblivious nullable contract:

```csharp
public delegate System.ComponentModel.GroupDescription GroupDescriptionSelectorCallback(
    CollectionViewGroup group,
    int level);
```

The callback receives the parent group and its level and returns the selected group description. Direct typed invocation preserves the supplied group reference, the integer level, and the returned object reference. Null groups and null results pass through unchanged. The delegate itself imposes no range restriction on `level`, including negative values and both `int` limits.

```csharp
using System.Windows.Data;

GroupDescriptionSelectorCallback selector = (group, level) => null;
System.ComponentModel.GroupDescription description = selector(group: null, level: 0);
```

Normal CLR multicast rules apply: handlers run in invocation-list order and the last handler's result is returned. If a handler throws, direct invocation propagates that same exception object and skips subsequent handlers.

The return type is `System.ComponentModel.GroupDescription`, physically supplied by `RPF.WindowsBase` and forwarded from the `WindowsBase` facade. The official-reference caller and focused type-identity test separately cover this identity. The raw metadata tool records referenced type names without their assembly identities, so its comparison alone does not prove forwarding.

## Validation scope

The .NET 10.0.13 official-reference comparison passed raw public/protected metadata equality, including nullable encodings, and rejected 159 metadata mutations. An unchanged official-SDK caller also passed on the RPF runtime. The strict PresentationFramework build completed with zero warnings and zero errors; the six-module source proof covers 1,061 source files. Evidence and final focused-test counts are recorded in the [shared data-contract validation record](validation/data-contracts-2026-10-17/README.md).

The ordinary delegate source definition is metadata-only for coverage accounting; executable source coverage is not applicable. This bounded contract covers CLR callback identity, nulls, integer arguments, multicast results, and exception propagation. It does not establish a grouping engine, a collection-view grouping pipeline, or full WPF behavior.
