# Routed Command Parity Validation

This project links the shared sources from `samples/RoutedCommandParitySample` and switches only the backend. It must produce the same `RPF_ROUTED_COMMAND_RECEIPT PASS` result on all four routes.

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

Launch X11/XWayland with `DISPLAY=:0` and `WAYLAND_DISPLAY` unset. Launch native Wayland with `WAYLAND_DISPLAY=wayland-0`, `XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir`, and `DISPLAY` unset. Pass `--full` to both launches and retain the receipt and screenshot.

Windows shell commands, global hotkeys, Win32 accelerator tables, and system-reserved keys are documented as Windows-only because they are outside the portable in-process routed-command contract.
