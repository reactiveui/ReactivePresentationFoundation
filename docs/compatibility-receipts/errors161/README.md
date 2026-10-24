# ErrorsChangedEventManager

This section adds the WindowsBase System.ComponentModel.ErrorsChangedEventManager
API for INotifyDataErrorInfo.ErrorsChanged. It exposes only AddHandler and
RemoveHandler, with typed DataErrorsChangedEventArgs delivery. Both methods check
source before handler. No public listener-registration methods are added.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase System/ComponentModel/ErrorsChangedEventManager.cs, and WindowsDesktop
10.0.13 reference metadata. Source event sender and argument identities, including
null/empty property names, pass through without filtering.

The manager uses the shared weak-event foundation and per-thread registration.
One RCS1225 suppression preserves WPF's public nonsealed class with private
construction. This cohort does not complete PropertyChangedEventManager,
optional weak-table switches or full WPF parity. Required reactive-memory,
multi-agent and TUnit MCP services were unavailable; local TUnit tooling is used.

The seven selected declared API metadata lines match after declaration-order
normalization and exclusion of the private CurrentManager property omitted by
reference assemblies. The typed Linux probe passed under JIT and Native AOT,
including real notifications, worker-thread delivery and final detachment. The
AOT publish emitted no warnings. This probe is bounded and does not establish
arbitrary application Native AOT compatibility.

Validation: strict Debug net10.0 WindowsBase, PresentationFramework and test
builds passed with zero warnings/errors. All nine new tests passed. The
accumulated cohort passed 1,844 core cases plus 19 isolated implicit-style cases,
1,863 distinct cases including the new cases. Style isolation avoids the existing
DecoratorRecovery throwing-fixture interaction; this is not a full-solution run.
The GC helper scopes PSH1021 to deterministic weak-lifetime verification.
