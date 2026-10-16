# Collection-view interface parity validation

This validation covers the public contracts of
`System.ComponentModel.IItemProperties` and
`System.ComponentModel.ICollectionViewLiveShaping` through the RPF WindowsBase
facade. It checks the declarations against the canonical WindowsBase
reference and proves that an unchanged, typed consumer can implement both
interfaces and dispatch every member. That consumer implementation is owned
by the validation caller; it does not implement or provide an RPF live-view
engine.

## Contract and results

`IItemProperties` has one getter returning
`ReadOnlyCollection<ItemPropertyInfo>`. `ICollectionViewLiveShaping` has three
read-only `bool` capability getters (`CanChangeLiveSorting`,
`CanChangeLiveFiltering`, and `CanChangeLiveGrouping`); three nullable `bool`
states (`IsLiveSorting`, `IsLiveFiltering`, and `IsLiveGrouping`) with get and
set accessors; and three `ObservableCollection<string>` property-name
collections for sorting, filtering, and grouping. The typed implementation
exercises `null`, `false`, and `true` state values, collection mutation and
notifications, returned-item dispatch, and a second implementation returning
null collections. The latter matches the reference's nullable-oblivious
annotations for those reference types.

The focused caller passed against a genuine managed WindowsDesktop 10.0.12
runtime. It was compiled against the WindowsDesktop 10.0.13 reference. The
complete selected canonical public metadata comparison passed, covering
declarations, constructor-aware attributes, effective recursive nullability,
modifiers, names, flags, and defaults. For comparison, canonical WindowsBase
ownership is explicitly normalized to physical `RPF.WindowsBase`; physical
identities remain recorded in the evidence. The actual RPF WindowsBase MVID is
`ed9e3509-7fb2-4e91-84a3-dbf9cf0d511c`.

Both interfaces are declaration-only: the PE/PDB inspection found thirteen
abstract accessors total, each with RVA zero, zero executable methods, and
zero sequence points in the matching PDB. Code coverage is therefore **not
applicable**. It must not be reported as zero methods covered or as 100%
coverage. The retained unfiltered focused report remains available with the
run records.

## Evidence

The independent root validation packet is retained in
[`records/root-v34`](records/root-v34/). It includes the actual and canonical
metadata, their comparison, public results, the genuine public oracle, runtime
inputs, test/build/coverage receipts, the unfiltered HTML report, and the
PE/PDB declaration-only proof. The focused caller, source, and post-run restore
checks show that all 54 actor, copied runtime, and caller inputs were restored
byte-identically. The PE/PDB proof binds the actor DLL and PDB by their hashes
and records the actor MVID and PDB ID.

Key evidence files:

- [`metadata-comparison.json`](records/root-v34/metadata-comparison.json)
- [`genuine-public-oracle.json`](records/root-v34/genuine-public-oracle.json)
- [`actual-public-results.json`](records/root-v34/actual-public-results.json)
- [`declaration-only-pe-pdb-proof.json`](records/root-v34/declaration-only-pe-pdb-proof.json)
- [`FocusedTests-linux-net10.0-report.html`](records/root-v34/FocusedTests-linux-net10.0-report.html)
- [`post-restore.txt`](records/root-v34/post-restore.txt)
- [`runtime-inputs.json`](records/root-v34/runtime-inputs.json)

## Reproduction

From the repository root, provide the actor directory containing the RPF
WindowsBase DLL to the retained runner and use a fresh run suffix:

```sh
validation/CollectionViewInterfacesParity/run-focused.sh \
  /path/to/actor-directory root-v34
```

The runner checks the frozen caller and source, executes the focused suite and
canonical metadata comparison, records PE/PDB declaration evidence, and
checks input restoration. Product facade build receipts are retained with the
root validation records.
