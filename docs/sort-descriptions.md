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

`SortDescriptionCollection.Empty` is a static readonly field backed by private empty read-only storage. Generic and nongeneric clients report read-only capabilities, and nongeneric clients also report fixed size. Rejected client operations follow inherited BCL validation precedence and publish no event. Ordinary collections stay mutable; an explicit empty `Clear` publishes Reset, while removing an absent value publishes nothing.

Notifications follow accepted storage and carry captured sealed item copies and indices. Nested accepted mutations publish synchronously and survive the outer callback's return or failure. A subscriber exception propagates unchanged, stops later handlers in that multicast invocation and leaves accepted storage intact. Snapshot payloads do not change when later mutations occur. Ordinary enumerators retain inherited version invalidation behavior.

These ComponentModel types have no dispatcher affinity. Independent physical threads and synchronized transfer are tested; unsynchronized concurrent mutation is not promised. Real subscription lifetime tests use a live idle creating thread and deliberately held owner/subscriber/name/event positive controls. A handler deliberately attached to the static Empty instance can remain rooted until removed.

The measured .NET 10 Linux x64 RPF struct uses 16 managed bytes. The public reference's PE Size=1 is retained as reference metadata, not a native backing-field or marshaling-size assertion. Warm descriptor construction, reads, operators, hashing and preboxed equality allocate 0 bytes. Collection construction allocates 64 bytes, compared with 56 bytes for a BCL Collection control; existing-item reads allocate 0 bytes.

A separate post-only steady-state probe observes 0 bytes for unsubscribed replacement, Add/RemoveAt, Add/Clear and empty Clear after capacity warmup. Add/Remove by value allocates 32 bytes through inherited value equality boxing. Subscribed Add/RemoveAt allocates 208 bytes per pair and replacement allocates 160 bytes with a nonallocating validation subscriber. Initial type setup and list growth are outside these warm measurements. The same actor compiled before product changes preserves CurrentChanging constructor/read-write at 24/0 bytes and DependencyObject constructor/GetValue at 120/0 bytes, with escaping 24-byte and 4,120-byte controls. These are local managed allocations, not CPU-speed or native WPF comparisons.

The pinned public reference gate compares all selected raw attributes, flags, parameter names/defaults, recursive nullable positions and explicit interface mapping. The two types have no declared converter attributes and add no converter integration. See [validation evidence](validation/sort-descriptions/README.md) and [reproduction sources](../validation/SortDescriptions/README.md) for the build/runtime scope and retained before failures.

When the item index is already known, RemoveAt follows the measured zero-allocation unsubscribed path. Remove(value) performs inherited value equality and retains its measured boxing cost; this foundation preserves the canonical API rather than adding an IEquatable interface.
