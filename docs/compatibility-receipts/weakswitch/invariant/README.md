# Weak-event invariant debugger override

Matches dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
Shared/MS/Internal/Invariant.cs. On Windows, the default assertion dialog is
preceded by Debugger.Break only when HKLM Software\Microsoft\.NETFramework has
an integer DbgJITDebugLaunchSetting containing bit 2 and a nonempty string
DbgManagedDebugger. Whitespace counts as nonempty; other boxed numeric types do
not count as integers. Registry access is read-only and guarded by
OperatingSystem.IsWindows. The prerelease-only InvariantStrict override is not
added to the release contract.

The existing mandatory Debug.Fail/Environment.FailFast behavior is preserved.
No new suppression is needed; the existing narrowly justified fatal-invariant
suppression remains. Predicate cases cover registry value types and bit masks
without changing machine state. Actual Windows debugger launching cannot be
verified on this Linux machine.

Linux fatal subprocesses run outside the TUnit host, with core/minidump creation
disabled, and must exit 134 with the expected invariant message; exit 70 would
mean the invariant incorrectly returned. Debug and Release WindowsBase binaries
are checked independently. This receipt does not establish full WPF parity.
Required reactive-memory, multi-agent and TUnit MCP services were unavailable;
direct collaboration/local TUnit tooling was used.

The strict Debug net10.0 test build and Release WindowsBase build pass with zero
warnings/errors. All 20 switch-class cases pass, including two new registry
predicate/guard tests (16 predicate rows). Scoped regression passes 1,905 core
plus 19 style cases, isolated for the existing throwing Decorator fixture:
1,924 distinct, no failures/skips. The four fatal child processes exit 134;
Debug reports the specific assertion, Release reports Unrecoverable system error
and the expected FailInvariant/DeliverEntry or VerifyWritable stack path.
