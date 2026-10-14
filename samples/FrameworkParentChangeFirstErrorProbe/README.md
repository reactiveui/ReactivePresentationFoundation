# Parent-change competing-error probe

This C# application runs one genuine Window and owner-dispatcher shutdown scenario in a fresh process. A committed detach raises DataContextChanged; its handler shuts down the owner and throws the original exception. Mandatory reconciliation then unloads the detached branch, whose handler throws a distinct error. The independent leaf must still receive Unloaded, both states must be cleared before callbacks, and the first context exception must retain its identity. The host is a retained deterministic presentation boundary; this is a functional test, with no native desktop or WPF parity claim.

Strict builds and fresh-process executions passed on Linux .NET 8–11. The [receipt](../../docs/validation/framework-parent-change-lifetime/first-error/receipt.json) records the thirteen actual requirements and output identities. These four scenarios are separate from the 884-case Presentation suite.

From the repository root, run the default .NET 10 probe against the chosen source checkout:

```sh
dotnet run --project samples/FrameworkParentChangeFirstErrorProbe/RPF.Framework.ParentChange.FirstError.Probe.csproj -c Release -p:RpfSourceRoot=/absolute/path/to/rpf
```

For another supported runtime, restore and build with explicit matching TargetFramework and TargetFrameworks, then execute its actual built DLL in a fresh process. Exit zero requires every recorded requirement to pass. The owner thread has a finite ten-second completion deadline.
