# Weak-event memory-improvement switch

This incremental section implements EnableWeakEventMemoryImprovements in the
weak source table and PropertyChangedEventManager. The false/default path keeps
the canonical key-snapshot algorithm. The true path enumerates directly and
defers deletions until the enumeration ends.

For property buckets, changed active-list clones are installed after enumeration.
An unchanged clone is discarded, retaining the original in-use list; the legacy
path installs the prepared clone even when purge finds no dead entries. Aggregate
cache invalidation and final-source detachment retain canonical ordering.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase MS/Internal/WeakEventTable.cs and
System/ComponentModel/PropertyChangedEventManager.cs.

Improved timed cleanup scheduling and Windows registry invariant debugger
overrides remain later sections. Full WPF parity remains incomplete. Required
reactive-memory, multi-agent and TUnit MCP services were unavailable; local TUnit
tooling is used.

The dictionary backing is retained with an explicit mutation version, including
value replacements, to match Hashtable enumerator invalidation. Deferred lookup
keys retain their source until draining; ordinary stored source keys remain
weak. The canonical callback-failure state is preserved: a failed direct pass
leaves the in-purge flag set until a later successful pass or test cleanup.

The Linux probe passed under JIT and Native AOT with the memory flag false and
true. It pumps the dispatcher at SystemIdle after leaving a cached-last-removal
entry, so the ContextIdle cleanup exercises real partial table/property purging
before shutdown. The AOT publish emitted no warnings. This is scoped smoke
evidence, not full WPF or arbitrary-application AOT acceptance.

Validation on Linux, Debug net10.0: WindowsBase, PresentationFramework and test
projects build with zero warnings/errors. All 14 new switch cases pass. The
scoped regression passes 1,892 core cases plus 19 style cases in a separate
process (1,911 distinct cases, no failures/skips). The style fixture remains
isolated from the existing throwing Decorator recovery fixture. This is not a
full solution test run. Clone-list counts are captured before explicit listener
removal, which correctly mutates the installed list afterward.
