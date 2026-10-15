# Local dependency-property snapshots

Portable `DependencyObject.GetLocalValueEnumerator()` captures the locally assigned dependency properties and their values. `LocalValueEnumerator.Count` describes that snapshot; `MoveNext()`, typed `Current`, the boxed `IEnumerator.Current`, and `Reset()` traverse it. Capture verifies the owner's dispatcher access. Traversal uses only the private captured array, so a snapshot can be read on another thread without accessing the owner.

```csharp
var values = element.GetLocalValueEnumerator();
while (values.MoveNext())
{
    LocalValueEntry entry = values.Current;
    Console.WriteLine($"{entry.Property.Name}: {entry.Value}");
}
```

The snapshot includes explicit null, attached-property assignments, and authorized read-only local assignments. It excludes `DependencyProperty.UnsetValue`, observed defaults, style/template/inherited/trigger values, and animation-only origins. Capture reads local assignment storage without evaluating effective values or coercion. An animation on an assigned property preserves the assigned base value in the snapshot.

Owner mutations after capture do not change the snapshot, and resetting it does not recapture. Enumerator copies share the private array while keeping separate traversal positions. `Current` throws `InvalidOperationException` before the first entry and after the last; empty and default enumerators have zero entries. Enumeration order is not a compatibility guarantee.

The snapshot holds strong references to captured values. Clearing a property does not release that value while a snapshot remains reachable. It does not directly retain its owner, but a captured payload that references the owner can keep that owner alive. Frozen owners allow cross-thread capture through the existing frozen read-access contract. Mutable owners require capture on their owner thread.

Entry equality compares property and payload reference identities. Enumerator equality compares snapshot identity and traversal position. Identity hashing does not invoke payload hash callbacks; enumerator hashes use the immutable snapshot identity, so different positions may share a hash. Both structs also explicitly implement `IEquatable<T>` to meet the repository's strict analyzer rules. These two interfaces extend the scoped native WPF metadata surface; the public enumeration method, public struct member signatures, and `IEnumerator` contract match the checked WPF reference metadata.

The portable `WindowsBase` facade forwards both new struct identities to `RPF.WindowsBase`, so existing code compiled against WPF reference metadata can resolve the enumeration return and entry types in the portable load context. The validation record identifies the tested fixture and runtime; it does not establish arbitrary precompiled assembly compatibility.

This feature does not upgrade existing binding expression identity or `SetCurrentValue` semantics: enumeration exposes the same preserved resolved local assignments as portable `ReadLocalValue`. Native WPF runtime behavior, full equality parity, arbitrary binding parity, and Windows/macOS execution have not been established. Validation is scoped to the [recorded Linux managed tests](validation/local-value-enumeration/README.md).

An actual .NET 10 Linux x64 run measured the warmed loop below. Each value was identical across seven samples and style-only counts of 0, 1, 16 and 128. Traversing a snapshot that was already captured allocated zero managed bytes in this loop.

| Local assignments | Capture: bytes/operation | Capture and traverse: bytes/operation | Traverse captured: bytes/operation |
| --- | ---: | ---: | ---: |
| 0 | 0 | 0 | 0 |
| 1 | 40 | 40 | 0 |
| 16 | 280 | 280 | 0 |
| 128 | 2,072 | 2,072 | 0 |

These are executing-thread managed allocations, excluding setup, validation, delegate creation and output. They do not measure process-wide, native or retained memory. The single-process run completed 336 batches with all checksums verified and no concurrent builders or GUI processes observed before/after. No forced collection was used. The [raw CSV](validation/local-value-enumeration/records/root-benchmark/benchmark.csv.txt) and [summary](validation/local-value-enumeration/records/root-benchmark/benchmark-summary-final.json) preserve timings and their min/max spread; tiering/runtime effects remain included, so these observations establish no speed ranking or comparison with WPF or other operating systems.
