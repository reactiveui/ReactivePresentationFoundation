# WeakEventManager foundation

The foundation adds the WindowsBase WeakEventManager API and its protected
nested ListenerList and ListenerList<TEventArgs> types. Managers capture their
own thread's table; delivery from another thread uses that captured table.
Source identities and listener targets are weak. Conditional weak tables keep
instance delegates reachable while their targets live without retaining those
targets. Static handlers use a permanent sentinel.

Listener-list use counts and copy-on-write preserve each delivery's original
snapshot during reentrant subscriptions. Exceptions from handlers propagate
directly. Typed lists retain their argument/delegate casts and legacy-listener
fallback. Duplicate removal, clone/purge behavior and null-source handling
follow the pinned implementation, including its observable quirks.

The base preserves the differing StartListening, explicit removal and purge
exception ordering. A registered listener refusing an event, or mutation of a
list in use, violates a WPF invariant and terminates the process. Fatal cases
must be verified outside the main unit-test process.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase `System/Windows/WeakEventManager.cs`, `MS/Internal/WeakEventTable.cs`,
shared Invariant/ReaderWriterLockWrapper, and .NET WindowsDesktop 10.0.13
reference metadata. This receipt is bounded; full WPF API/runtime parity,
derived managers and provider integration remain separate work.

The selected reference and candidate metadata snapshots contain 55 matching
lines after normalizing declaration order and incidental compiler-generated
accessor attributes. This is an API check of these three types, not a count of
all remaining WPF APIs.

Strict source builds retain four method-scoped suppressions required by the
canonical contract: CA1725 and SST1318 preserve the generic override's `e`
parameter name; SST2324 preserves public virtual Clone on the protected nested
list; SST2321 permits canonical unrecoverable invariant termination. Two test
GC helpers scope PSH1021 suppression to deterministic weak-lifetime checks.
Ordinary analyser findings were corrected in code.

Both isolated Debug process probes exited 134 with the expected invariant
message. The typed probe passed under JIT and linux-x64 Native AOT, covering
real event subscriptions, worker-thread delivery, removal and owner shutdown.
The AOT publish emitted no warnings. This does not establish AOT support for
arbitrary derived managers or applications. Fatal probes run in a separate
process with core/minidump generation disabled.

Remaining runtime work includes the non-default EnableCleanupSchedulingImprovements
and EnableWeakEventMemoryImprovements AppContext branches, the
DoNotInvokeInWeakEventTableShutdownListener switch, and Windows registry-based
debugger overrides. The top-level generic manager and derived managers remain
separate API work. Required reactive-memory, Reactive multi-agent and TUnit MCP
services were unavailable; validation used the local TUnit executable.

Validation: WindowsBase, PresentationFramework and Presentation.Tests strict
Debug net10.0 builds each passed with zero warnings and errors. All 26 new tests
passed. The regression cohort passed 1,784 cases plus 19 implicit-style cases in
a separate process (1,803 distinct cases; focus cases are included). Style
isolation avoids the existing DecoratorRecovery throwing-fixture interaction;
this is not a full-solution test result. Logs and tests.json retain exact counts.
