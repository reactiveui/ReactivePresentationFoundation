# Freezable annotations: current integration

Parent `75e5810b58f74ffe29b7b31233520a633455b1b3` contains the property/metadata
annotations, current values and Dispatcher Result. This applies thirteen narrow
Freezable declaration islands. The same physical custom-derived WPF source
changes from four CS8604 errors through the actual RPF SDK to zero warnings/errors.
Both explicit candidate references and SDK runtime selection bind the same
six-family closure, with the full current compiler DLL path.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `6bf7ea286dbcf21fc3dd8f4bcbd164d0a056d0cdaea15e57540e3cb810cb0482` |
| WindowsBase.dll facade | `ecd0f90328ce65eb2189140289dab3fc779f70072fa47615f70a712660f56208` |
| PresentationCore.dll | `11110c0c248a641c838e51a2fa1c5de46eb3a352b77eefaded1d1601f268e086` |
| PresentationFramework.dll | `c4620510909aaabb7d2fd3001dbde8341c1d52b77817eadc535a9519e76da825` |

WindowsBase, PresentationCore, the facade and PresentationFramework build normally
with zero warnings/errors. Core and System.Xaml remain unchanged. The unchanged
source-compatible actors from the current integration pass:

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 258 | 0 / 0 |
| Presentation | 1,512 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,929** | **0 / 0** |

All processes exit 0 with maximum parallelism 2. Actor hashes and full staged
runtime/source guards bind retained source epochs. No executable product body or
test assertion changes for this declaration repair.

The [independent current gate](../freezable-nullable-root-independent/README.md)
replays the original genuine-reference caller and fresh actual-SDK caller with
private-context ownership checks. The real two-node derived graph exercises
Changed propagation, four clone variants, guarded field/child copies, independent
mutable descendants, frozen clone descendants and parent/child freezing.
Nullable clone inputs are checked at compilation; invalid null inputs are not
passed to runtime clone methods.

Seventeen nullable views now match. All thirty-one actual callables retain their
other contracts, and all twenty-five canonical callables were already present;
this adds no invented member. Freezable remains abstract with its protected
constructor and canonical virtual extension hooks. Eighty-four source entries,
sixteen authored field token streams and 121 emitted bodies including nested
types are unchanged. All forty-one emitted field layouts/effective nullable
contracts and fifty-seven private/internal contracts remain unchanged. The
explicit Changed event adds no backing field or field nullable carrier; authored
`_changed` stays Nullable. Raw public event/type/accessor carrier placement remains
recorded. Notification parameter spelling and base nonvirtual property-slot
migration are separate work.

All 18 DLL/PDB/XML products, 536 selected producer/schema/template inputs, 241
combined test-source files, both physical caller files and staged runtime bytes
pass post-run guards. Logs/exits, SDK reference copies, actor/product/source hashes
and raw TRX hashes/counters accompany this record. Complete runtime ledgers/reports
remain local. `run.sh.txt` records commands and `files.sha256` covers payloads except
itself. The [isolated receipt](../freezable-nullable-calls/README.md) and
[peer review](../freezable-nullable-calls-independent/README.md) preserve their
P1-only source epoch and counts; the current composition includes subsequent
Result and metadata changes. SDK instructions now bind both directory properties,
while executable caller source remains unchanged. See the
[user guide](../../freezable-nullable-calls.md). Broader expression/animation
behavior and native Windows/macOS execution remain pending. Browser, native and
signing sources are unchanged.

Before publication, main advanced to `8eefd3a3`, a coauthor packaging/license
cleanup. It was pulled and preserved. All 536 selected producer inputs and 241
test-source hashes still match. Directory.Build.props changes only package license
metadata and packed license entries; both policy snapshots are retained. Compiled
products and execution above remain the 75e5810b epoch; publication-parent and
continuity ledgers identify the later parent. Package inspection itself is outside
this API validation.
