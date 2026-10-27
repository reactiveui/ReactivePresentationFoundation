# Native filtered grouped transactions (live372)

This C# WPF probe records 240 grouped add/edit transaction scenarios on each of .NET 10 and .NET 11, with filtering, optional sorting, placeholder position, live grouping, deferred changes and initially excluded edits. The two runtime traces are byte-identical and were independently replayed, SHA-256 `0F7610193EE55D40B8AA851964165EDC397B54CF25879116D3E116211E24D2B7`. Each runtime produced 228 successful commits and 12 observed native exceptions for initially excluded edits that became accepted with live grouping enabled.

In the observed successful cases WPF evaluates the filter for the transaction item, retaining unrelated accepted items. Rejected additions remove their special appearance without repairing currency. Queued group changes can survive an edit that removes an item from the filtered view. The complete callback order and snapshots are in the traces; these observations are limited to the supplied matrix.

Copy Program.cs and probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. RPF implementation remains in progress.
