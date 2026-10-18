# Bounded declaration worklist v2534 — 18 October 2026

The [machine-readable queue](api-parity-worklist-2026-10-18-v2534.json) contains 2,428 reference types: 880 present and 1,548 absent in the accepted six-candidate cohort. All 1,557 prerequisite edges were independently reconstructed from reference bases, direct interfaces and containing types; ranks are sequential, all prerequisites precede their dependents and the graph is acyclic. Presence never closes a prerequisite. No type is certified complete.

The first eligible selections are DispatcherObject, DependencyObject, Freezable, IQueryAmbient, IAddChild, ValueSerializer, MarkupExtension, IUriContext and INameScope. The first absent entry is EventSetterHandlerConverter at rank 165, followed by BamlLocalizer and ParserContext. This is declaration triage, not implementation authorization or a replacement for separately authorized work already in progress.

Generic definitions are normalized for graph edges. Concrete generic arguments, member-signature dependencies and complete transitive generic substitution are outside this graph. A zero-fanout service can still be an operational prerequisite. Resolve inherited declarations and real caller behavior before treating declared-placement debt as a confirmed defect.

See the [baseline](api-parity-baseline-2026-10-18-v2534.md) for 9,604 SDK and 9,363 strict matches among 37,100 reference rows, owner/alias debt and scope limitations; the [dossier](validation/api-parity-inventory-v2534/README.md) records provenance. CharacterMetrics source is outside this frozen cohort. WebBrowser and BrowserInteropHelper remain user-owned excluded work.
