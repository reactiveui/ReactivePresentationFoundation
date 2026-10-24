# PropertyChangedEventManager

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase System/ComponentModel/PropertyChangedEventManager.cs and
System/Windows/WeakEventManager.cs; WindowsDesktop 10.0.13 reference metadata.

This section adds case-insensitive property routing over weak sources and
listeners. Specific-property notifications deliver matching registrations before
empty-name wildcard registrations. Null/empty property notifications use an
aggregate snapshot of all property buckets. Sender and argument identities are
retained.

The aggregate cache follows WPF's proposal invalidation and publication order.
Callbacks execute outside the table lock, while copy-on-write buckets preserve
the current delivery snapshot. Aggregate entries retain delegate lifetimes with
target-dependent associations, so removal of original buckets cannot discard a
pending callback. Callback exceptions propagate and prevent cache publication.

The manager preserves asymmetric null guards and subscription ordering, plus the
cached-last-removal quirk: an aggregate cache can postpone final event detachment
until cleanup. Cross-bucket aggregate ordering follows HybridDictionary rather
than a global registration sequence.

Optional memory-improvement purge allocation behaviour and full WPF parity
remain separate work. Required reactive-memory, multi-agent and TUnit MCP
services were unavailable; validation uses local TUnit tooling.

The ten selected declared API metadata lines match after declaration-order
normalization and exclusion of the private CurrentManager property omitted by
reference assemblies. The typed probe passed under JIT and linux-x64 Native AOT,
covering case-insensitive routing, aggregate delivery, cached-last-removal and
shutdown detachment. The Native AOT publish emitted no warnings. This is bounded
smoke evidence rather than general application AOT acceptance.

The implementation uses the pinned default legacy key-snapshot purge path
regardless of EnableWeakEventMemoryImprovements. Its alternate allocation/COW
installation branch is recorded in the durable weak-event runtime-switch task.
The nonsealed/private-constructor shape retains one scoped RCS1225 suppression;
GC helpers scope PSH1021 to weak-lifetime tests. Ordinary findings were corrected.

Validation: strict Debug net10.0 WindowsBase, PresentationFramework and test
builds passed with zero warnings/errors. All 27 new tests passed. The accumulated
cohort passed 1,871 core cases plus 19 isolated implicit-style cases, 1,890
distinct cases including the new tests. Style isolation avoids the existing
DecoratorRecovery throwing-fixture interaction; this is not a full-solution run.
