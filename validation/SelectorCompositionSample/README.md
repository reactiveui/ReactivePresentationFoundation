# Selector Composition Validation

The validation project links the exact XAML and C# in [SelectorCompositionSample](../../samples/SelectorCompositionSample/README.md). Build and run one route at a time. A successful deterministic run writes `RPF_SELECTOR_RECEIPT PASS`, all per-operation checks as `True`, and `isolated=True`. Retain each text receipt and a screenshot; builds alone are not runtime parity evidence.

## Windows WPF

From the repository root:

```powershell
dotnet build validation/SelectorCompositionSample/SourceSdk/SelectorCompositionSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=WindowsWpf
dotnet validation/SelectorCompositionSample/SourceSdk/bin/Release/net10.0-windows/SelectorCompositionSample.SourceSdk.dll --full --receipt=windows-wpf.txt
```

## Windows Portable RPF

```powershell
dotnet build validation/SelectorCompositionSample/SourceSdk/SelectorCompositionSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64
dotnet validation/SelectorCompositionSample/SourceSdk/bin/Release/net10.0/win-x64/SelectorCompositionSample.SourceSdk.dll --full --receipt=windows-rpf.txt
```

## WSL2 Linux Portable RPF

From the repository root in WSL2:

```bash
dotnet build validation/SelectorCompositionSample/SourceSdk/SelectorCompositionSample.SourceSdk.csproj \
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 \
  -p:CustomBeforeDirectoryBuildProps=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/SelectorCompositionSample/Wsl.Isolated.props

env -u WAYLAND_DISPLAY DISPLAY=:0 \
  dotnet /tmp/rpf-selector-composition/bin/SelectorCompositionSample.SourceSdk/Release/net10.0/linux-x64/SelectorCompositionSample.SourceSdk.dll \
  --full --receipt=/tmp/selector-linux-x11.txt

env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  dotnet /tmp/rpf-selector-composition/bin/SelectorCompositionSample.SourceSdk/Release/net10.0/linux-x64/SelectorCompositionSample.SourceSdk.dll \
  --full --receipt=/tmp/selector-linux-wayland.txt
```

Confirm the actual effective target/output path from build output when SDK target selection changes.

When the WSL distro intentionally has no .NET SDK/runtime, cross-publish the same project from Windows and execute the Linux apphost directly:

```powershell
dotnet publish validation/SelectorCompositionSample/SourceSdk/SelectorCompositionSample.SourceSdk.csproj `
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 `
  --self-contained true -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true `
  -o artifacts/selector-composition-linux
```

```bash
env -u WAYLAND_DISPLAY DISPLAY=:0 \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/selector-composition-linux/SelectorCompositionSample.SourceSdk \
  --full --receipt=/tmp/selector-linux-x11.txt

env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/selector-composition-linux/SelectorCompositionSample.SourceSdk \
  --full --receipt=/tmp/selector-linux-wayland.txt
```

## Physical input

After `--full`, the primary data combo has focus. Press Home/End or Up/Down and verify the same selected row, index and value appear in the primary list and tabs while the secondary workspace stays unchanged. Open each explicit combo with mouse or Alt+Down, click its last eligible row, reopen, and confirm disabled/collapsed entries cannot be chosen. Capture the window's physical-key line separately from the deterministic receipt: routed event injection does not prove native input delivery.

## Scope boundaries

The sample proves in-process selector logic and composition only. Windows HWND hosting, Win32 shell/COM integrations, and Windows UI Automation provider services are Windows-specific integrations. Native Microsoft WPF popup-window activation, focus handoff and OS accessibility behavior can only be validated on Windows; portable popups must provide analogous selection/input behavior through their own backend. Collection-view currency synchronization, virtualization, editable ComboBox text and IME are not claimed by this sample.

