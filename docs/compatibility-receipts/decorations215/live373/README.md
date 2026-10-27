# Native synchronized cancellation reentrancy (live373)

This C# WPF probe records cancellation from direct and queued collection callbacks under collection synchronization. Windows Desktop .NET 10 and .NET 11 produce identical trace bodies apart from the runtime header; each was independently replayed.

In the observed direct callback, ObservableCollection rejects the reentrant removal and the add transaction remains active. During replay of one queued add, cancellation succeeds and the view removes the pending item before its currency notifications and the source removal notification. With two queued adds, WPF later throws an index exception and the source and view differ; this trace records native behavior for that scenario, not a general guarantee.

Copy Program.cs and probe.csproj outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each output with its matching host. No window is shown. RPF implementation remains in progress.
