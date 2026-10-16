# Sort-description foundations

RPF provides `System.ComponentModel.SortDescription` and `SortDescriptionCollection` through WindowsBase forwarding to RPF.WindowsBase. These are sorting-criteria values and their observable collection. They do not apply sorting to items; collection-view engines and their binding/default-view integration remain separate work.

```csharp
using System.ComponentModel;
using System.Collections.Specialized;

var criteria = new SortDescriptionCollection();
((INotifyCollectionChanged)criteria).CollectionChanged += (_, change) =>
    Console.WriteLine(change.Action);
criteria.Add(new SortDescription("Name", ListSortDirection.Ascending));
criteria[0] = new SortDescription("Name", ListSortDirection.Descending);
```

The collection implements the canonical interface event and retains its protected, nonvirtual event for subclasses. Its four protected mutation overrides participate in ordinary typed, generic and nongeneric clients. No public event, `IEquatable` extension, public sealing method or new protected notification hook is added.

A descriptor starts mutable. The default value has a null property name and ascending direction; null, empty and whitespace names remain unchanged. Insertion and replacement seal the stored struct copy while leaving the caller's original copy mutable. Escaped stored copies stay sealed after removal. Replace a criterion with a newly constructed value to change accepted storage.

Equality and hashing use the ordinal property name and direction, independently of the sealed bit. Equal criteria have equal hashes; a particular numeric hash or native Windows hash algorithm is not promised. Constructor direction validation reports `InvalidEnumArgumentException` for `direction`; an invalid mutable setter reports `value` without changing state. The admitted portable policy rejects any sealed setter with `InvalidOperationException` before enum validation, including same-value writes. These undocumented edge decisions have not been checked against native Windows WPF.

`SortDescriptionCollection.Empty` cannot be modified. Its generic `ICollection<SortDescription>.IsReadOnly` reports false, while nongeneric `IList.IsReadOnly` and `IsFixedSize` report true. Valid insertion and clear requests throw `NotSupportedException`; indexed writes and removals on the empty collection report an out-of-range `index`. Removing an absent value returns false and publishes nothing. Nongeneric type validation retains its `value` parameter. Ordinary collections stay mutable; an explicit empty `Clear` publishes Reset.

Notifications follow accepted storage and carry captured sealed item copies and indices. Indexed replacement, including an equal value, accepts the replacement once, then publishes Remove for the previous value followed by Add for the captured replacement. Both callbacks already see the complete accepted list. The Add reads the subscriptions remaining after Remove. A Remove subscriber's exception propagates unchanged, stops later handlers and prevents that following Add, while leaving accepted storage intact.

Nested accepted mutations publish synchronously and survive the outer callback's return or failure. If a Remove callback replaces the item again, the newer value remains stored, while the outer Add still reports its captured earlier replacement. This is notification ordering rather than transaction rollback or stale-event cancellation. Snapshot payloads do not change when later mutations occur. Ordinary enumerators retain inherited version invalidation behavior.

These ComponentModel types have no dispatcher affinity. Independent physical threads and synchronized transfer are tested; unsynchronized concurrent mutation is not promised. Real subscription lifetime tests use a live idle creating thread and deliberately held owner/subscriber/name/event positive controls. A handler deliberately attached to the static Empty instance can remain rooted until removed.

The measured .NET 10 Linux x64 RPF struct uses 16 managed bytes. The public reference's PE Size=1 is retained as reference metadata, not a native backing-field or marshaling-size assertion. Warm descriptor construction, reads, operators, hashing and preboxed equality allocate 0 bytes. Collection construction allocates 64 bytes, compared with 56 bytes for a BCL Collection control; existing-item reads allocate 0 bytes.

A replacement actor frozen before this correction measures 0 bytes without subscribers and 208 bytes with a nonallocating validation subscriber, compared with 160 bytes before the correction. The 48-byte increase accompanies the two observed notifications. Across 1,000 warmup and 20,000 measured replacements, it validates 21,000 Remove and 21,000 Add callbacks. The original before-product actor preserves CurrentChanging constructor/read-write at 24/0 bytes and DependencyObject constructor/GetValue at 120/0 bytes, with escaping 24-byte and 4,120-byte controls. Initial type setup, Empty singleton construction and list growth are outside these warm measurements. These are local managed allocations, not CPU-speed or native WPF comparisons.

The earlier foundation's separate post-only Add/RemoveAt, Add/Clear, empty Clear and Remove(value) cost observations remain historical evidence; this correction does not relabel those old runs as current. Its old single-Replace subscriber counts and 160-byte replacement result are superseded by the paired-notification measurement above.

The pinned public reference gate compares all selected raw attributes, flags, parameter names/defaults, recursive nullable positions and explicit interface mapping. The two types have no declared converter attributes in that pinned public reference; this statement does not inventory declared attributes in the official runtime or establish converter integration. The correction's eight full traces match public calls on the official managed WindowsBase 10.0.13 assembly, observed on Linux .NET 10.0.12 with ReadyToRun disabled. This does not certify native Windows WPF. See the [collection correction evidence](validation/sort-description-collection-correction/README.md), [original foundation evidence](validation/sort-descriptions/README.md) and [original reproduction sources](../validation/SortDescriptions/README.md).

When the item index is already known, RemoveAt avoids the value search involved in Remove(value). The earlier foundation measured 32 bytes for Add/Remove(value) through inherited value equality boxing; it did not add a noncanonical IEquatable interface to remove that cost.
