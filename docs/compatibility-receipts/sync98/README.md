# Explicit collection synchronization validation

Linux x64, `net10.0`: 1,549 Presentation cases passed, zero failures/skips. This includes 17 focused collection synchronization cases, the earlier 1,492-case binding/clear-all cohort, and 40 additional collection-view/list-view/editing/event-argument cases. The separate focused log is retained for selection evidence and is not added to the unique aggregate.

PresentationFramework and the test project built with zero warnings/errors using installed SDK 11 RC and repository analyzers. The registry and API code is C#. Test/memory MCP servers requested by the new repository instructions were unavailable in the exposed tool inventory, and the reactive-memory skill was absent; validation used the installed TUnit executable directly with TUnit assertions.

The tests check the four method declarations, oblivious public reference metadata, exact null guards, real monitor ownership/contention/reentrancy/release, callback arguments and control, static/multicast behavior, reflection exception wrapping, replacement/disabling, reference identity and thread isolation. Weak-storage tests inspect and explicitly clear weak-reference wrappers; they neither force GC nor establish end-to-end collection behavior under memory pressure.

Pinned WPF source is `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The compatibility document identifies the engine, registry, resource and public API source paths used. This receipt covers registration and explicit access. Automatic collection-view synchronization, pending notifications/shadow copies, producer events, binding-engine shutdown behavior, full WPF parity, other OS execution and Native AOT acceptance remain separate work.
