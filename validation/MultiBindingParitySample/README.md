# MultiBinding Parity Validation

`SourceSdk` links the exact sample C# and XAML for every route. Build and run one backend at a time. Commands assume the repository root, a .NET 10 SDK, and the repository's source compiler and native runtime prerequisites. Build the source compiler first when needed: `dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -m:1`. The [19 October evidence](../../docs/validation/multi-binding-parity-2026-10-19/README.md) retains passing screenshots, hashes, receipts and focused-test results for the four locally available routes.

Acceptance requires a receipt beginning `RPF_MULTI_BINDING_RECEIPT PASS`, `primary[True]`, `secondary[True]`, and `isolated=True`. Both workspace sections must report these sixteen checks as `True`: `initial`, `liveEdit`, `parameter`, `format`, `culture`, `elementNames`, `fallback`, `nullPolicy`, `oneTimeFrozen`, `oneTimeRefresh`, `nullToValue`, `attached`, `gallery`, `getters`, `clear`, `reapply`. Final names are `Katherine Coleman`, culture output uses decimal comma, and the edited second gallery row is `Hopper, Amazing Grace`.

The commands are reproducible validation instructions, not retained execution evidence. Save a separate receipt and screenshot for every route; exercise physical typing, workspace isolation, refresh and clear/reapply buttons as an additional native input check. The window stays open after automation for inspection.

## Windows WPF

```powershell
dotnet build validation/MultiBindingParitySample/SourceSdk/MultiBindingParitySample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=WindowsWpf
dotnet validation/MultiBindingParitySample/SourceSdk/bin/Release/net10.0-windows/MultiBindingParitySample.SourceSdk.dll --full --receipt=multi-binding-windows-wpf.txt
```

## Windows Portable RPF

```powershell
dotnet build validation/MultiBindingParitySample/SourceSdk/MultiBindingParitySample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64
dotnet validation/MultiBindingParitySample/SourceSdk/bin/Release/net10.0/win-x64/MultiBindingParitySample.SourceSdk.dll --full --receipt=multi-binding-windows-rpf.txt
```

## Publish for WSL2 and native Linux

```powershell
dotnet publish validation/MultiBindingParitySample/SourceSdk/MultiBindingParitySample.SourceSdk.csproj `
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 `
  --self-contained true -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true `
  -o artifacts/multi-binding-linux
```

## WSL2 X11/XWayland

```bash
env -u WAYLAND_DISPLAY DISPLAY=:0 RPF_BACKEND=x11 \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/multi-binding-linux/MultiBindingParitySample.SourceSdk \
  --full --receipt=/tmp/multi-binding-wsl-x11.txt
```

## WSL2 native Wayland

```bash
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir RPF_BACKEND=wayland \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/multi-binding-linux/MultiBindingParitySample.SourceSdk \
  --full --receipt=/tmp/multi-binding-wsl-wayland.txt
```

## Native Linux desktop

Copy `artifacts/multi-binding-linux` to a Linux desktop, then use that session's actual compositor environment:

```bash
env -u DISPLAY RPF_BACKEND=wayland ./MultiBindingParitySample.SourceSdk \
  --full --receipt="$PWD/multi-binding-native-wayland.txt"
# Or use the session's real DISPLAY for native X11:
env -u WAYLAND_DISPLAY RPF_BACKEND=x11 ./MultiBindingParitySample.SourceSdk \
  --full --receipt="$PWD/multi-binding-native-x11.txt"
```

Native Linux must use its own `WAYLAND_DISPLAY` / `XDG_RUNTIME_DIR`; WSLg paths apply only to WSL2. To build from Linux source while isolating Windows intermediates and generators:

```bash
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -m:1
dotnet publish validation/MultiBindingParitySample/SourceSdk/MultiBindingParitySample.SourceSdk.csproj \
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 --self-contained true \
  -p:CustomBeforeDirectoryBuildProps="$PWD/validation/MultiBindingParitySample/Wsl.Isolated.props" \
  -o /tmp/rpf-multi-binding/publish
```

## Scope

The receipt verifies actual control values, source notifications, per-item expression identity, resource-definition identity, target detach/reapply and two-workspace source/expression isolation. It includes inline and explicit child collections, ElementName, culture, composite formatting, fallback/null policy, explicit OneTime refresh and an attached layout target.

Deferred portable behavior includes aggregate source-writing modes/`ConvertBack`, BindingGroup transactions, nested aggregate or priority bindings, complete validation/notification/delay behavior and broader WPF grammar. These do not depend on Windows. Genuine Windows-only integrations include HWND/Win32 interop, Windows UI Automation providers, shell/COM services and Windows-specific native hosting. No such integration is used by this sample.
