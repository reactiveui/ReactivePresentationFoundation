# Collection-view interface contracts

Ownership correction verified for the frozen candidate on **2026-10-18**: only
`ICollectionViewLiveShaping` moves from legacy `RPF.WindowsBase` to a direct
TypeDef in canonical WindowsBase. `IItemProperties` remains defined in
`RPF.WindowsBase` and forwarded through WindowsBase. Binaries compiled against
the old live-shaping `RPF.WindowsBase` identity must be rebuilt; canonical WPF
WindowsBase consumers retain their defining owner. See
[live-shaping interface ownership](live-shaping-interface-ownership.md) for
the development-preview ABI correction, bounded validation and oracle limits.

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
and the matching PDB has no sequence points for them in the historical
2026-10-16 combined parity record; independent v1907 inspection of the frozen ownership-corrected candidate also proves twelve abstract RVA-zero live-shaping accessors and zero sequence points. The focused implementation
in the validation belongs to the consumer and exercises ordinary interface
dispatch; it supplies no RPF storage, behavior, or live-view engine. Therefore
interface code coverage is not applicable, rather than zero percent coverage
or a 100 percent result over zero methods.

The [parity record](../validation/CollectionViewInterfacesParity/README.md)
documents the genuine-reference caller, metadata comparison and PE/PDB proof.
Canonical metadata identifies WindowsBase as the owner. The frozen historical
packet, whose prelaunch manifest is dated **2026-10-16 UTC**, describes the
earlier RPF build with both declarations in `RPF.WindowsBase`; its validation
normalized only that owner identity for comparison and retained the physical
assembly identity, MVID, and hash. Those records remain unchanged. They do not
validate the 2026-10-18 single-interface ownership correction.
