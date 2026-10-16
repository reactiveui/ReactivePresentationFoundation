# Collection-view interface contracts

`System.ComponentModel.IItemProperties` and
`System.ComponentModel.ICollectionViewLiveShaping` describe optional
capabilities on an application supplied collection view. RPF exposes both
through its WindowsBase facade. They are contracts for consumers and
implementers; they do not create a live collection-view engine.

`IItemProperties.ItemProperties` returns a
`ReadOnlyCollection<ItemPropertyInfo>`. `ICollectionViewLiveShaping` reports
whether live sorting, filtering, and grouping can be changed through three
read-only `bool` capabilities. Its three corresponding `IsLive...` states are
nullable `bool` values with getters and setters, so `null` remains distinct
from `false` and `true`. The `LiveSortingProperties`,
`LiveFilteringProperties`, and `LiveGroupingProperties` members each expose an
`ObservableCollection<string>` of property names. The validation confirms
that a separately supplied implementation can return null for these
reference-type collections, matching the canonical contract's
nullable-oblivious reference annotations.

These interfaces declare thirteen abstract accessors in total: one on
`IItemProperties` and twelve on `ICollectionViewLiveShaping`. Their members
are declaration-only. The actual product PE has RVA zero for every accessor,
and the matching PDB has no sequence points for them. The focused implementation
in the validation belongs to the consumer and exercises ordinary interface
dispatch; it supplies no RPF storage, behavior, or live-view engine. Therefore
interface code coverage is not applicable, rather than zero percent coverage
or a 100 percent result over zero methods.

The [parity record](../validation/CollectionViewInterfacesParity/README.md)
documents the genuine-reference caller, metadata comparison and PE/PDB proof.
Canonical metadata identifies WindowsBase as the owner. The RPF build stores
these declarations in `RPF.WindowsBase`; validation explicitly normalizes only
that owner identity for comparison and retains the physical assembly identity,
MVID, and hash in its evidence.
