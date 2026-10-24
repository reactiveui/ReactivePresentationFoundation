# Standard collection and currency weak event managers

This section adds WindowsBase CollectionChangedEventManager,
CurrentChangedEventManager and CurrentChangingEventManager. They use typed
listener lists and per-thread manager registration from the shared weak-event
foundation. Event sender and argument identities are preserved, including
CurrentChanging cancellation state.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase System/Collections/Specialized/CollectionChangedEventManager.cs and
System/ComponentModel/CurrentChangedEventManager.cs and
CurrentChangingEventManager.cs; WindowsDesktop 10.0.13 reference metadata.

Each manager retains WPF's public nonsealed/private-constructor shape and
asymmetric null checks. AddListener checks source then listener; RemoveListener
checks listener; handler methods check handler. The source's real event is
subscribed once per manager/source and detached when its final registration is
removed or the owner dispatcher shuts down.

These APIs do not establish full WPF parity. PropertyChangedEventManager,
ErrorsChangedEventManager and optional weak-table switch behaviour remain
separate work. Required reactive-memory, multi-agent and TUnit MCP services
were unavailable; local TUnit executable validation is used.

The 27 selected declared API metadata lines match after normalizing declaration
order and excluding the private CurrentManager properties that reference
assemblies omit. Each class scopes RCS1225 suppression to the nonsealed,
private-constructor shape required by WPF. Ordinary diagnostics are corrected.

The typed Linux smoke test passed under JIT and Native AOT, covering real
collection delivery, current-item cancellation, subsequent successful movement
and final handler detachment. Native publishing reported PresentationFramework
IL2104 trim warnings, so this is a scoped smoke result rather than general AOT
or trimming acceptance.

Validation: strict Debug net10.0 WindowsBase, PresentationFramework and test
builds passed with zero warnings/errors. All 18 new cases passed. The accumulated
cohort passed 1,835 core cases plus 19 isolated implicit-style cases, 1,854
distinct cases including the new cases. Style isolation avoids the existing
DecoratorRecovery throwing-fixture interaction. This is not a full-solution run.
The GC lifetime test helper scopes PSH1021 to deterministic weak-lifetime checks;
ordinary test diagnostics were fixed without suppression.
