# Generic weak event manager

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase System/Windows/WeakEventManagerT.cs, WeakEventManager.cs and
MS/Internal/WeakEventTable.cs, plus WindowsDesktop 10.0.13 reference metadata.

The manager resolves public events by name and binds the base delivery method
to the event's declared delegate type. Managers are scoped to a thread and keyed
by source type plus case-sensitive event name. Event argument type is excluded
from the key: using a different argument type for an existing source-type/name
pair retains WPF's InvalidCastException. Different source instances share a
manager but keep separate weak listener lists.

Handler null checks precede manager resolution. Missing events, null event
names, reflection attachment failures and typed delivery failures preserve the
canonical ordering and underlying exception contracts. The manager has no
accessible constructor and remains nonsealed to match WPF's declared surface.

Runtime reflection requires event metadata to survive trimming. The included
Native AOT probe explicitly roots its source's public events; this does not
establish arbitrary unrooted event compatibility or full WPF parity.

The seven selected declared API metadata lines match after declaration-order
normalization. The typed smoke test passed under JIT and linux-x64 Native AOT,
including worker-thread delivery and final event detachment. Native publishing
reported WindowsBase IL2104 trim warnings. The source generic parameter retains
WPF's metadata and has no added public preservation annotations. Reflection-based
applications must preserve the events they select; the probe uses DynamicDependency.

One class-scoped RCS1225 suppression preserves the canonical nonsealed class
with private construction. Ordinary source diagnostics were corrected. Required
reactive-memory, Reactive multi-agent and TUnit MCP services were unavailable;
validation uses local TUnit executable tooling.

The custom-event test fixtures scope RCS1159/SST2304 suppressions to their event
declarations: replacing those delegates with EventHandler would remove the
canonical compatibility/rejection cases. The weak-lifetime test helper scopes
PSH1021 to deterministic collection. Other test diagnostics were fixed in code.

Validation: strict Debug net10.0 WindowsBase, PresentationFramework and test
builds passed with zero warnings/errors. All 15 new tests passed. The accumulated
regression cohort passed 1,817 core cases plus 19 isolated implicit-style cases
(1,836 distinct cases, including the new tests). Style isolation avoids the
existing DecoratorRecovery throwing-fixture interaction. This is scoped
regression evidence, not a full-solution run.
