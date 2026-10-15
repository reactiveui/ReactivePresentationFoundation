# Merged resource dictionary collections

`ResourceDictionary.MergedDictionaries` exposes the canonical WPF return type:

```csharp
public Collection<ResourceDictionary> MergedDictionaries { get; }
```

This fixes a binary compatibility failure: ordinary WPF callers request a getter returning `Collection<ResourceDictionary>`, while earlier RPF versions declared `ObservableCollection<ResourceDictionary>` and raised `MissingMethodException`. A derived return type is assignment-compatible in source but forms a different CLR member reference.

Existing WPF source uses the same collection API with RPF:

```csharp
using System.Collections.ObjectModel;
using System.Windows;

var resources = new ResourceDictionary();
Collection<ResourceDictionary> merged = resources.MergedDictionaries;
merged.Add(new ResourceDictionary { ["Accent"] = "first" });
merged.Add(new ResourceDictionary { ["Accent"] = "last" });
// resources["Accent"] resolves "last"; a local entry takes precedence.
```

The owned collection remains stable for the dictionary's lifetime, including compiled `Source` replacement. Mutations retain RPF's existing immutable lookup snapshots, notification delivery and resource invalidation. `Add`, `Insert`, replacement, removal and clearing operate on the real lookup collection. A shared merged dictionary does not become a logical child. Existing cycle detection, source registration policy and dictionary concurrency behavior are unchanged by this signature correction.

The public contract supports the inherited `Collection<T>`, `ICollection<T>` and non-generic `IList` operations. RPF's private concrete collection currently remains observable to preserve existing invalidation behavior. That implementation detail does not add `Move` or `CollectionChanged` to the canonical property's declared type.

For portable WPF source, reorder using canonical collection operations:

```csharp
var dictionary = merged[1];
merged.RemoveAt(1);
merged.Insert(0, dictionary);
```

These are two mutations and can expose intermediate state or deliver two notifications. They are not an atomic replacement for an observable collection's `Move`. Application code that intentionally uses RPF's current observable concrete implementation can explicitly cast to `ObservableCollection<ResourceDictionary>` or `INotifyCollectionChanged`; such a cast depends on RPF implementation details and is not a WPF compatibility recommendation. This feature adds no alternate public collection property or observation API.

**Rebuild binaries compiled against the earlier RPF return signature.** They encode the old `ObservableCollection<ResourceDictionary>` getter and cannot use the corrected member without recompilation. The ordinary WPF API remains the target; optional conveniences must preserve its signature.

## Verification and limits

The unchanged genuine WPF-reference fixture in [ResourceDictionaryCollections](../validation/ResourceDictionaryCollections/README.md) exercises the actual canonical getter, generic/non-generic mutations, reverse/local lookup precedence and a dynamic resource consumer. An unrelated base dictionary operation is its positive host control. The same source can also compile against frozen RPF products. Focused managed tests cover return metadata, failed/no-op mutations, snapshots, source replacement, cycle recovery, foreign dictionary mutations and weak consumer lifetime.

The [fixed C# measurement observer](../benchmarks/ResourceDictionaryCollections.Measurements/README.md) compares the same getter/collection/lookup/mutation operations on preserved before/after runtimes. It uses a getter delegate created during setup to work around the old return ABI; reflection is outside measured loops. No native WPF performance equality is claimed.

The [evidence package](validation/resource-dictionary-collections/README.md) records the isolated before/after checks and fresh root integration with the resource hooks: **1,464 Presentation tests and 390 SDK tests pass**, with zero failures/skips. Six unchanged independent caller entries pass against the actual combined runtime. Rebuilt sample and dashboard consumers pass software-Skia checks, preserving all four theme capture bytes and owner-thread binding updates. Read/lookup workloads remain at 0 B/op and add/remove pairs at 216 B/pair.

Linux reference compilation verifies declaration compatibility; native Windows/macOS behavior remains a separate validation requirement. This correction does not complete the broader `ResourceDictionary` API: dictionary interface, initialization, namescope, loader and deferred-value behavior have their own work items in the [API parity worklist](api-parity-worklist.md).
