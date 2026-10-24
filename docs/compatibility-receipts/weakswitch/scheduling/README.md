# GC-aware weak-event cleanup scheduling

Implements the EnableCleanupSchedulingImprovements branch against dotnet/wpf
commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, WindowsBase
MS/Internal/CleanupHelper.cs and MS/Internal/WeakEventTable.cs.

The helper coalesces requests, polls at ContextIdle after a finalizable detector
observes GC, promotes starving polling through Render, and adapts its interval.
The canonical 400ms increment and nominal 5000ms threshold permit a final 5200ms
interval. A dirty pass restores 400ms. Forced cleanup bypasses disabled automatic
cleanup; request reset precedes callbacks, preserving reentrant scheduling.

RPF timer state requires dispatcher access. Foreign requests therefore queue
owner activation at Send; batch generations reject stale activations after an
intervening forced cleanup. Shutdown cancels pending dispatcher operations.
Finalization only clears the GC gate and never invokes the dispatcher or purge.

A narrow SST2324 suppression preserves WPF's internal static Cleanup entry point
inside RPF's private nested table. The detector-GC test has a method-scoped
PSH1021 suppression for its necessary real collection. Other diagnostics are
fixed without suppression.

Linux JIT and linux-x64 Native AOT probes pass all four scheduling/memory switch
combinations, exercising actual timer-driven cached-last-removal detachment.
Native publication has no warnings. Full WPF parity and arbitrary-application
AOT compatibility remain incomplete. Required reactive-memory, multi-agent and
TUnit MCP services were unavailable; direct collaboration/local TUnit were used.

Linux Debug net10.0 strict WindowsBase/PresentationFramework/test builds pass
with zero warnings/errors. The switch class passes 18 cases (11 new scheduling
cases). Scoped regression passes 1,903 core plus 19 isolated style cases: 1,922
distinct, no failures/skips. Style remains isolated from the existing throwing
Decorator recovery fixture. These checks are not a full solution test run.
