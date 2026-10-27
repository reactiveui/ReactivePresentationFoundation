# Native reentrant live-shaping modes (live364)

This C# WPF probe records reentrant sorting, filtering, grouping, mixed modes, already-dirty items, dense sorting and multiple group memberships. Native Windows Desktop .NET 10 and .NET 11 produced identical traces, independently replayed on each runtime.

A new sort-dirty occurrence added during a sort callback produces the current occurrence's complete group and view Move notifications before the active dirty enumeration throws. Re-dirtying an occurrence still pending in that enumeration does not throw. In the observed sort callbacks, changes confined to live filtering or grouping continue without that exception. Other callback cases and their resulting state are recorded in the traces; these results do not establish complete parity.

Copy Program.cs and Probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. RPF implementation remains in progress.
