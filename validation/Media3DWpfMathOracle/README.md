# WPF 3D mathematics oracle

This Windows-only validation program records public WPF 3D mathematics results as JSON, including nonfinite inputs and exception types. The [showcase 3D mathematics workspace](../../samples/OperationsDashboard/README.md) exposes the same observations for the selected backend.

Build and run on a Windows machine with the .NET 10 WPF runtime:

```powershell
dotnet run --project validation/Media3DWpfMathOracle/Media3DWpfMathOracle.csproj -c Release
```

Record the Windows and runtime versions with the output when comparing implementations. Cross-building the program does not execute WPF or establish parity.

The relocated project cross-built on Fedora 45 on 2026-11-19 with zero warnings and errors. It has not been executed on Windows in this validation run.
