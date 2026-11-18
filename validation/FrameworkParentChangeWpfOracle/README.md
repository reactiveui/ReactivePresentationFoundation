# WPF parent-change shutdown observation

This fresh-process Windows WPF program records the order and exception identity when removing a loaded branch triggers a `DataContextChanged` handler that shuts down its dispatcher, while a branch `Unloaded` handler throws a different exception. It reports whether the subtree was detached and loaded at the context callback, whether it remained loaded after shutdown, whether the window was closed at branch unload, the final loaded and shutdown states, and the callback sequence. It filters routed unload events by their original source. Its process exit code only checks that the subtree initially loaded; the JSON observations need interpretation.

On an interactive Windows desktop with the .NET 10 SDK and runtime:

```powershell
dotnet run --project validation/FrameworkParentChangeWpfOracle/FrameworkParentChangeWpfOracle.csproj -c Release
```

Run this in a fresh process: it shows a real WPF window and shuts down its owner dispatcher. Compare its output with the [RPF competing-error fixture](../FrameworkParentChangeFirstErrorProbe/README.md), accounting for the WPF program's real window and the RPF fixture's deterministic host. WPF may differ in other lifecycle details, and this observation alone does not establish general parent-change parity.

The project cross-built on Fedora 45 on 2026-11-18; it has not yet been executed on Windows, and no WPF behavior is claimed from that build.
