# Collection View Workspace Validation

The SourceSdk project links the exact sample XAML and C# so Windows WPF and every Portable RPF route execute unchanged application sources. Build and run one route at a time.

## Windows WPF

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=WindowsWpf
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0-windows/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-wpf.txt
```

## Windows Portable RPF

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0/win-x64/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-rpf.txt
```

## WSL2 X11/XWayland and native Wayland

```powershell
dotnet publish validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj `
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 `
  --self-contained true -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true `
  -o artifacts/collection-view-linux
```

```bash
env -u WAYLAND_DISPLAY DISPLAY=:0 RPF_BACKEND=x11 \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt=/tmp/collection-view-linux-x11.txt

env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir RPF_BACKEND=wayland \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt=/tmp/collection-view-linux-wayland.txt
```

Retain each receipt and screenshot. Physical pointer and keyboard selection should be checked separately because deterministic programmatic currency changes do not prove native input delivery.
