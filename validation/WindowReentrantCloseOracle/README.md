# Window reentrant close WPF oracle

This Windows-only TUnit oracle references genuine WPF without RPF product assemblies. It pins both Microsoft.NETCore.App and Microsoft.WindowsDesktop.App to 10.0.13 and disables runtime roll-forward. Install those runtimes before running it.

From the repository root:

```powershell
dotnet build validation/WindowReentrantCloseOracle/WindowReentrantCloseOracle.csproj -c Release -m:1 --artifacts-path artifacts/window-reentrant-close-oracle
dotnet artifacts/window-reentrant-close-oracle/bin/WindowReentrantCloseOracle/release/WindowReentrantCloseOracle.dll --maximum-parallel-tests 1 --results-directory artifacts/window-reentrant-close-oracle/results
```

The local props import the repository analyzer settings. The empty local targets keep the oracle independent of RPF generators and assembly-identity repair. All assertions use TUnit; execution uses its STA executor. The runtime test checks the loaded framework location, version and thread apartment.

Observed on Windows on 2026-11-05 with genuine WPF 10.0.13:

| Close callback | Callback order | Show exception | Final state |
| --- | --- | --- | --- |
| Initialized | Initialized (nonzero HWND), Closed, SourceInitialized | None | Initialized, invisible |
| MeasureOverride | Initialized (nonzero HWND), MeasureOverride (nonzero HWND), Closed, SourceInitialized | None | Initialized, invisible |

The handle observations use WindowInteropHelper.Handle, which reads the existing handle without creating it. These observations establish that native acquisition precedes these callbacks and that ordinary reentrant close allows Show to return normally. They do not establish dispatcher-shutdown behavior or Linux/macOS behavior.

The measurement override returns a fixed size after Close. Calling the native Window.MeasureOverride implementation after closing instead reaches WPF's fatal GetWindowMinMax invariant, which is outside this oracle's scenario. A separate dispatcher-shutdown experiment was inconclusive and supplies no asserted expectation here.

Generated binaries, reports and captured output belong under artifacts; no output receipt is committed. The table preserves the original executed observations, and the tests reproduce them.
