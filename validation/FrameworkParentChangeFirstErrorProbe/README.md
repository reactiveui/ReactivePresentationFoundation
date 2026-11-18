# Parent-change competing-error probe

This fresh-process validation fixture runs one genuine Window and owner-dispatcher shutdown scenario. A committed detach raises DataContextChanged; its handler shuts down the owner and throws the original exception. Mandatory reconciliation then unloads the detached branch, whose handler throws a distinct error. The independent leaf must still receive Unloaded, both states must be cleared before callbacks, and the first context exception must retain its identity. The host is a retained deterministic presentation boundary; this is a functional test, with no native desktop or WPF parity claim. The Operations Dashboard also provides an interactive **Parent-change lifecycle** observation without shutting down its application dispatcher.

The historical receipt records successful Linux .NET 8–11 executions. A fresh Fedora 45 .NET 10 execution on 2026-11-18 failed three requirements: the detached subtree had already unloaded during shutdown, the unload exception preempted the context exception, and the host was not yet closed during the unload callbacks. The current collection removes the visual child before its logical parent, so an unload is already queued when the context callback runs. This result does not establish WPF behavior; the fixture's ordering assumptions need comparison on Windows before changing the contract. This scenario is separate from the Presentation suite.

The separate [WPF observation program](../FrameworkParentChangeWpfOracle/README.md) is prepared for that comparison on an interactive Windows desktop; it has not yet been run there.

From the repository root, run the default .NET 10 probe against the chosen source checkout:

```sh
dotnet run --project validation/FrameworkParentChangeFirstErrorProbe/RPF.Framework.ParentChange.FirstError.Probe.csproj -c Release -p:RpfSourceRoot=/absolute/path/to/rpf
```

For another supported runtime, restore and build with explicit matching TargetFramework and TargetFrameworks, then execute its actual built DLL in a fresh process. Exit zero requires every recorded requirement to pass. The owner thread has a finite ten-second completion deadline.
