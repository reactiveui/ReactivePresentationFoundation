# Routed Command Parity Validation

This project links the dashboard's [routed-command workspace](../../samples/OperationsDashboard/RoutedCommand/README.md) and switches only the backend. It should produce `RPF_ROUTED_COMMAND_RECEIPT PASS` for each verified route.

On 18 November 2026, the relocated source harness built on Fedora 45 against RPF and cross-built against WPF with zero warnings and errors. On source base `06ee8212`, both the source harness and portable dashboard probe produced passing two-workspace results under headless Weston 15 with a synthetic seat; the dashboard probe also passed ownership, contrast and closure checks. The source harness was terminated after writing its receipt. The dashboard used an isolated .NET 10 feed with current presentation assemblies and unchanged packages from the earlier full feed. Windows runtime, physical shortcut input and visual comparison remain unverified for the relocation.

## Windows WPF

```powershell
dotnet build SourceSdk/RoutedCommandParitySample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf
dotnet SourceSdk/bin/Release/net10.0-windows/RoutedCommandParitySample.SourceSdk.dll --full
```

## Windows Portable RPF

```powershell
dotnet build SourceSdk/RoutedCommandParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64
dotnet SourceSdk/bin/Release/net10.0-windows/win-x64/RoutedCommandParitySample.SourceSdk.dll --full
```

## WSL2 Linux Portable RPF

From the repository root in WSL2:

```bash
dotnet build validation/RoutedCommandParitySample/SourceSdk/RoutedCommandParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 -p:CustomBeforeDirectoryBuildProps=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/RoutedCommandParitySample/Wsl.Isolated.props
```

The current Linux window host uses Wayland. Launch with `WAYLAND_DISPLAY=wayland-0`, `XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir`, and `DISPLAY` unset. Pass `--full` and retain the receipt and screenshot. Weston nested on Xvfb tests the Wayland client through an X11-hosted compositor, not a direct RPF X11 backend.

Windows shell commands, global hotkeys, Win32 accelerator tables, and system-reserved keys are documented as Windows-only because they are outside the portable in-process routed-command contract.
