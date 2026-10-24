# Weak-event switch caching and shutdown

This is the first incremental section of weak-event runtime-switch compatibility.
It adds cached access to the three Switch.MS.Internal weak-event switches and
uses DoNotInvokeInWeakEventTableShutdownListener to control foreign-thread
shutdown. All defaults are false. The first read is cached unless
TestSwitch.LocalAppContext.DisableCaching was enabled before helper initialization.

When the shutdown switch is false, foreign shutdown retains the bounded Send
invocation and fallback. When true, it skips owner invocation, purges on the
calling thread and leaves the owner's thread-static table untouched. Owner-thread
shutdown still clears its own current table.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
WindowsBase MS/Internal/WeakEventTable.cs, BaseAppContextSwitches.cs,
System/AppContextDefaultValues.cs and the shared LocalAppContext implementation.

Improved cleanup scheduling, memory-switch purge branches and Windows registry
invariant debugger overrides remain subsequent sections. This does not establish
full WPF parity. Required reactive-memory, multi-agent and TUnit MCP services
were unavailable; local TUnit tooling is used.

Four fresh JIT process probes passed for all three switches: absent/default
false remains cached after a later true setting; an initially true setting
remains cached after a later false setting; disabling caching before helper
initialization follows later changes; enabling the disable-caching test switch
after initialization does not change the captured policy. These probes use the
internal helper through reflection and do not change the public WPF surface.

Validation: strict Debug net10.0 WindowsBase, PresentationFramework and test
builds passed with zero warnings/errors. All seven new cases passed, including
physical owner/foreign detachment thread identities and owner thread-static
retention/clearing. The accumulated cohort passed 1,878 core cases plus 19
isolated implicit-style cases (1,897 distinct, including the new cases). Style
isolation avoids the existing DecoratorRecovery throwing-fixture interaction;
this is not a full-solution run. This section adds no suppressions.
