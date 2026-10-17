# Bounded API dependency worklist v1711 — 17 October 2026

The [frozen machine-readable queue](api-parity-worklist-2026-10-17-v1711.json) describes 2,428 reference types, 852 present and 1,576 absent within the six-candidate scope of the [v1711 baseline](api-parity-baseline-2026-10-17-v1711.md). Absent means absent from these candidates; other module outputs were not scanned.

The planner reports 1,557 dependency edges, no cycles and a verified topological order. Direct in-scope bases, direct interfaces and containing types precede dependents. Eligible nodes use earliest descendant delivery wave, transitive fanout descending, existing types before missing types, then ordinal name. Presence does not close a prerequisite. Generic definition edges are normalized; concrete generic arguments, member-signature cycles and transitive generic interface substitution are outside this DAG.

Use this queue to select a bounded implementation slice and identify prerequisites, then verify actual metadata and behavior separately. Missing declaration rows measure declared placement/signature debt; inherited members can satisfy calls. No row is certified complete. Assembly-independent signature normalization and logical owner matches do not prove physical identity or forwarding. Windows interop needs an explicit portable behavior policy.

WebBrowser and BrowserInteropHelper remain user-owned excluded work. The [evidence dossier](validation/api-parity-inventory-v1711/README.md) retains raw results, guards, planner inputs, source tools and receipts. Frozen counts do not automatically include subsequent product changes.
