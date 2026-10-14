# ProgressBar construction measurements

This C# probe constructs 64 warmup controls, then measures and retains 100,000 actual `ProgressBar` objects on one owner thread. It reports elapsed time, per-thread allocation, generation collections, public values, source hashes and loaded assembly identities. It does not activate a window or force garbage collection.

Build the probe against a directory containing genuine .NET 10 runtime DLLs: `RPF.Core.dll`, `RPF.WindowsBase.dll`, `PresentationCore.dll`, `PresentationFramework.dll`, and the transitive `System.Xaml.dll`. The probe never rebuilds product projects.

```sh
dotnet build tools/ProgressBarConstructionProbe/ProgressConstructionProbe.csproj -c Release -p:FrozenRuntimeRoot=/absolute/runtime-directory
dotnet tools/ProgressBarConstructionProbe/bin/Release/net10.0/ProgressConstructionProbe.dll /absolute/source-root comparison-label 100000
```

For a comparison, use identical dependencies and one compiled probe in both isolated runtime directories, changing only the intended product assembly. Alternate fresh processes after other builds and tests finish. Keep the raw receipts and compare allocation distributions; these construction observations do not measure application frame rate or establish WPF performance parity.
