# Native pending-item offsets and ungrouped sort reentrancy (live377)

This C# WPF probe records grouped live filtering and grouping indices with a pending AddNew item after a beginning placeholder, plus an ungrouped live-sort batch whose callback changes an already-pending item. Windows Desktop .NET 10 and .NET 11 produce identical traces.

In the observed grouped cases the pending item contributes to the flat notification index. In the ungrouped sort case WPF completes the already-dirty batch after the callback, producing three moves and a sorted final order. These observations cover the supplied scenarios only; RPF validation remains in progress.

Copy Program.cs and Probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown.
