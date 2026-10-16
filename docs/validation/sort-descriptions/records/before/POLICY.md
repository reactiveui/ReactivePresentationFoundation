# Proposed portable descriptor/collection policy, before implementation

Public metadata and XML are authoritative for declarations and explicit documented behavior. This proposal resolves remaining behavior for RPF; it does not report execution of native Windows WPF or inspection of its method bodies/private fields. Root admission is required before product code. No ICollectionView, grouping, sorting engine, converter, binding or items integration is included.

## Public evidence and limits

Two public WindowsBase types are missing in the selected published RPF implementation and facade. Exact reference decoding finds no attributes on the two types or their selected public/protected/explicit-interface members/positions: 62 raw attribute lists are empty. The 12 selected reference-type positions are Unknown, including PropertyName, ctor propertyName, Equals obj, event delegate positions and Empty. There is no declared TypeConverterAttribute, so no converter prerequisite is required by these two contracts. This does not assert that unrelated conversion APIs exist.

SortDescription has public sequential/sealed ValueType shape, no declared interfaces, one named ctor, nine methods and three properties. Its reference PE ClassLayout is PackingSize=0/Size=1. **Size=1 is reference-assembly metadata, not a measured native backing-field layout or an implementation-size requirement.** The implementation needs real state; preserve sequential value-type declaration while measuring actual RPF managed size/fields separately. No one-byte layout, private native field layout or binary-marshalling claim follows from the reference stub.

SortDescriptionCollection is open Collection<SortDescription>. It has a public ctor, four protected virtual overrides, protected nonvirtual CollectionChanged accessors, and public static readonly Empty field. Its INotifyCollectionChanged event routes through two explicit private/final/virtual/newslot accessors, confirmed by public PE MethodImpl mapping. The inherited collection interfaces are retained. No new public event/Seal method/protected OnCollectionChanged helper or IEquatable interface is proposed.

XML explicitly documents default PropertyName=null, invalid constructor direction throwing InvalidEnumArgumentException, immutable IsSealed state, and Empty as empty/nonmodifiable. Setter exception precedence, stored-copy sealing, equality treatment of IsSealed, exact notifications/reentry and read-only client details are policy decisions below. Hash numeric equality with native WPF is not claimed.

## Concrete initial policy for admission

| Trigger | Proposed accepted result / failure |
| --- | --- |
| default(SortDescription) | PropertyName=null, Direction=Ascending (enum zero), IsSealed=false |
| ctor propertyName | Preserve null, empty, whitespace and string identity; do not add name validation |
| ctor invalid direction | InvalidEnumArgumentException with ParamName `direction`, before producing a value; XML specifies exception type |
| mutable PropertyName setter | Assign verbatim, including null; preserve Direction and IsSealed |
| mutable Direction setter | Accept only Ascending/Descending; otherwise InvalidEnumArgumentException with ParamName `value`, previous state preserved |
| either setter on a sealed copy | InvalidOperationException before any mutation or enum validation, even same value; exception identity/message not compared to native |
| Equals/==/!= | Ordinal PropertyName plus Direction; IsSealed excluded. Null/wrong-type object Equals=false; equal values have equal hashes. Hash algorithm unspecified |
| collection Insert/Set | Seal the local stored struct copy before accepted storage; caller's input remains unchanged; replacing/removed copies stay sealed; no unseal API |
| ordinary mutable collection | Own normal List backing through Collection<T>; no externally supplied callback-bearing backing list or additional public constructor |
| Empty | Single public static readonly field instance backed by a private empty read-only IList<T>, e.g. Array.Empty<T>; typed generic/nonGeneric read-only/fixed-size capabilities true and valid mutation requests fail NotSupportedException |
| Empty invalid type/index requests | Preserve inherited Collection<T>/BCL validation precedence. Freeze actual behavior through typed/generic/nongeneric clients; no native parity claim for undocumented error precedence |
| accepted Add/Insert | One Add notification with accepted sealed item, actual index and sender; no INPC/Count/Item[] contract added |
| accepted Set | One Replace with captured old/new sealed copies and index |
| accepted Remove | One Remove with captured removed copy and index; removing absent item returns false with no notification |
| ordinary Clear, including empty | One Reset after accepted clear; Empty fails before publication |
| no subscribers | Check captured handler before constructing event args/payload boxes; actual cost measured, not assumed zero across backing-list growth |
| callback throws | Accepted storage remains; propagate exact original exception; normal multicast invocation stops subsequent handlers; no cleanup overwrites a newer nested state |
| callback mutates collection | Permit ordinary nested Collection<T> mutation, publish its own accepted event synchronously, then resume outer captured delegate invocation; payloads are immutable snapshots, not recomputed from new state |
| enumeration | Keep inherited Collection<T>/List enumerator semantics; accepted mutation invalidates an existing ordinary enumerator, with no snapshot-enumerator extension |
| threads/lifetime | No DispatcherObject affinity on these ComponentModel types; independent instances and synchronized physical-thread handoff work. No shared concurrent mutation guarantee, global owner cache or timer. Subscribed static Empty may retain handlers until unsubscribed |

Store only PropertyName/Direction/sealed state in the value and the event delegate in the collection beyond inherited storage. An internal sealing producer is legitimate; retain manual public getters/event accessors if required to avoid incidental compiler attributes. Keep implementation warning analysis enabled while using narrow annotation islands for canonical Unknown positions. Actual emitted metadata must match each selected canonical declaration/position; effective NRT comparison cannot silently ignore raw carrier changes.

## Required implementation evidence after admission

1. Freeze source and before actor identities first (done in this admission packet). Apply only two new WB type files and two facade forward lines; no consumer/schema changes. Preserve old source, references, actors and raw proof directories.
2. Strict normal WB/facade build and fresh affected test actor on the then-current published closure; root chooses current composed PF/SX/PC. Confirm all old body/field/public/protected metadata unchanged, only these types/forwarders added. Preserve actual compiler inputs, source/generated/tool/config/ref hashes and exact loaded private owners.
3. Replay the same four genuine Calls entries and same actual SDK physical source after: strict compile zero warnings/errors, all marker31 and actual exits, no recompiled genuine caller. Use the same frozen Measure actor before/after for retained costs, then measure its Current path after actual type availability. The state observer records real sealing, enum ParamNames/state, Empty clients and action payloads; it is not a native oracle.
4. Meaningful tests: default/null/empty/whitespace, both valid and invalid directions, sealed same-value/invalid setter precedence, object/null/wrong-type equality, seal-insensitive equal hashes, caller-versus-stored copies, subclass protected override routing and explicit interface events, all actions/index/payload accepted-state ordering, duplicate/absent removals, empty clear, read-only capabilities/errors through all client forms, ordinary enumerator invalidation, event removal/multiple subscribers, nested and throwing handlers preserving accepted/newer state and original error.
5. Physical-thread/lifetime tests: background workers with finite joins and exception propagation; independent cross-thread objects and synchronized transfer; idle live-thread collection/descriptor/payload/handler weak release plus held collection/handler/payload positive controls. Static Empty subscribed-handler retention is a separate expected producer state, not hidden as a leak-free claim.
6. Measure actual RPF value storage, collection construction, warm getters/operators/hash/preboxed Equals and subscriber/no-subscriber mutation paths with growth distinguished from steady state and positive allocation controls. Retained baseline observed here: struct ctor/read 0 bytes, CurrentChanging ctor 24 bytes and read/write 0, DependencyObject ctor 120 and GetValue 0; positive object 24 and byte[4096] 4,120. No CPU/native speed or absolute no-allocation claim is certified.

The proposed policy is bounded enough to implement and test meaningfully without pretending that CollectionView or default-view/currency producers already exist. Any root-requested change to a policy must be recorded before product authoring, retaining the same immutable genuine/source caller and qualified native boundary.
