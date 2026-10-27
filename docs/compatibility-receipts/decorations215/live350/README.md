# Native large live-sort batches (live350)

This C# Windows Desktop probe records the initial, immediate and dispatcher-pumped order and move events for 100 and 350 equal-key rows, multiple dirty items in different notification orders, repeated references, and dense batches of changed unique keys. The two runtime traces agree after the runtime banner. Each was independently replayed; the shared UTF-8 LF-normalized output after the banner, including its final newline, has SHA-256 `4AC7805E29C6482BD0D2D7C6C07D66E07419CC81E948699E786D12657D4B645C`.

The initial ordering of equal items is not source-stable in these cases. A single changed item crossing an intermediate key into 100 equal items moved from index 0 to 60; with 350 equal items it moved from 0 to 41. Distinct dirty items followed notification order, and the dense examples emitted individual deferred moves. The observations illustrate why the current flat live-sort draft cannot yet claim native parity for large collections; they do not characterize every tree history or comparer.

Copy `Program.cs` and `Probe.csproj` outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output using its matching host. No window is shown.
