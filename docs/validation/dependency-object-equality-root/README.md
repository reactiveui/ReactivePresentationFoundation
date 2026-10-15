# DependencyObject identity: current integration

Parent `e18f633d2c2c9defc8932bc16b7097076d68e095` includes the property call,
callback and change-argument contracts plus Dispatcher optimization. This adds
WPF's two sealed identity overrides to DependencyObject. The class remains
unsealed with its public constructor. No property-engine body, field, access
guard or callback is added or changed.

Equals uses reference identity. GetHashCode uses RuntimeHelpers' stable identity
service. New public metadata matches the genuine final reuse-slot declarations,
including the oblivious obj boundary; the compiler NullableContext(0) carrier is
normalized only after checking effective nullability. This does not normalize
semantic attributes or hide a type/accessibility difference.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `24481abde1bc30e682407520ae0dbc02e30efe791a83c7c823f1968ad476c42f` |
| WindowsBase.dll facade | `c2fc2787b4906dc98f2ae9a94d1621bf28a3e7c4510d4ee5e806802cdec79db8` |
| PresentationFramework.dll | `60b6c4ee8d7bfcdb977cd031e6ecdccfba9027d55dab360ebf146116f695631f` |

WindowsBase, its facade, PresentationFramework and fresh WB/PF actors build
normally with zero warnings/errors. Core, System.Xaml and PresentationCore are
retained unchanged. The positive unchanged actual-SDK caller builds cleanly.
The same negative caller incorrectly compiled against the exact before products;
against the new products it fails with exactly two CS0239 errors, matching WPF's
prohibited Equals/GetHashCode overrides. That exit1 is an expected negative
compiler gate, not a failed product build.

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| Fresh WindowsBase | 203 | 0 / 0 |
| Fresh presentation | 1,489 | 0 / 0 |
| Retained unchanged Skia | 159 | 0 / 0 |
| **Total** | **1,851** | **0 / 0** |

All suite processes exit0 with maximum parallelism2. Three old test helpers
overrode methods that WPF prohibits; their legitimate identity, foreign-owner,
membership, removal and hook assertions are preserved with legal dependency
objects. A new ordinary payload with real custom equality separately exercises
value-equal content replacement, exact hook payloads and clearing. No always-zero
comparison counter substitutes for a real callback. Old actors containing those
illegal overrides are not valid consumers of the repaired type; fresh actors
are required. Historical worker176/1489 results remain distinct in the
[isolated record](../dependency-object-equality/README.md).

The [independent current gate](../dependency-object-equality-root-independent/README.md)
runs the unchanged genuine binary and fresh SDK binary, checks actual private
owners and all12 DO instance fields, and retains raw slot/NRT evidence. Existing
107 source entries and439 emitted methods/constructors remain unchanged, with
exactly two added methods. A reader's addition-only exit1 is classified
explicitly; it is not falsely counted as whole-method-set equality.

The same4096-iteration measurement actor reports warmed equality0 B/query,
hash0 B/query and construction120 B/object on both closures; its positive
allocation control remains4120 B. These are bounded managed-allocation
observations, not native WPF throughput or total-memory certification. The
genuine Shape check changes from false to true because the declarations now
exist; identity and independent-thread identity already passed and still pass.

All18 DLL/PDB/XML products,534 selected producer/schema/template inputs,
234 combined tracked WB/PF test files and full staged runtime ledgers pass
after execution. Exact actors, SDK/caller inputs, logs/exits, raw TRX hashes/
counters and ledger hashes accompany this record. Runtime trees/reports remain
local. Linux x64 staging copies all selected managed dependencies and required
Linux assets, omitting unused Windows/macOS/musl/ARM native assets. Mutable test
bin outputs are detached from staging hardlinks before recompilation; the
earlier API/optimization actor guards still pass afterward.

`run.sh.txt` records these commands; `files.sha256` covers payloads except
itself. Valid WPF subclasses need no migration. RPF-only invalid overrides should
move value comparison to a payload or external comparer, as described in the
[user guide](../../dependency-object-equality.md). Canonical nonvirtual property
slots, current-value correctness, broader parity and native Windows/macOS
verification remain separate work. Browser/native/signing sources are unchanged.

Before publication, main advanced to CI/documentation-only revision `88e34df`.
It was pulled and preserved. All534 tested producer inputs and234 combined test
file hashes still match after that pull; no product or test source changed.
The final continuity ledger hashes and publication parent accompany this record;
the execution epoch above remains e18.
