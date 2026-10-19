# Collection View Workspace Validation

The SourceSdk project links the exact sample XAML and C# so Windows WPF and every Portable RPF route execute unchanged application sources. Build and run one route at a time.

All routes use `--full --receipt=<path>`. Acceptance requires the receipt to begin `RPF_COLLECTION_VIEW_RECEIPT PASS`, contain `isolated=True` and `grouping[True]`, and report all twelve grouping checks as `True`. Expected final snapshots are:

```text
owners=Engineering[Design,Implement]|Quality[Review]
nested=Engineering[2[Design],3[Implement]]|Quality[2[Review]]
memberships=Planning[Design]|Shared[Design,Implement]|Delivery[Implement,Review]
```

The routes below are repeatable validation instructions, not a claim that this increment has already passed them. Keep a separate receipt and screenshot per route.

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

## Linux artifact for the WSL2 routes

```powershell
dotnet publish validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj `
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 `
  --self-contained true -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true `
  -o artifacts/collection-view-linux
```

## WSL2 X11/XWayland

```bash
env -u WAYLAND_DISPLAY DISPLAY=:0 RPF_BACKEND=x11 \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt=/tmp/collection-view-linux-x11.txt
```

## WSL2 native Wayland

```bash
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir RPF_BACKEND=wayland \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt=/tmp/collection-view-linux-wayland.txt
```

Retain each receipt and screenshot. Physical pointer and keyboard selection should be checked separately because deterministic programmatic currency changes do not prove native input delivery.

## Native Linux Wayland

Copy the published `artifacts/collection-view-linux` directory to a Linux desktop session, then run from that directory using the compositor's actual `WAYLAND_DISPLAY` and `XDG_RUNTIME_DIR`:

```bash
env -u DISPLAY RPF_BACKEND=wayland ./CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt="$PWD/collection-view-native-wayland.txt"
```

Do not substitute WSLg runtime paths on a native Linux desktop. To build inside Linux instead, use `Wsl.Isolated.props` as `CustomBeforeDirectoryBuildProps` so object files and generator outputs are isolated from Windows builds.

## Scope and remaining gaps

The receipt exercises explicit grouping, independent ungrouped default views, ordered nested groups, repeated membership, `CollectionViewGroup.Name` header templates, selection/currency and collection add/move/replace/remove/reset. It also refreshes explicitly after item property edits.

Portable gaps remain: `ItemsPanelTemplate`, `GroupStyle.Panel` and `GroupStyle.AlternationCount`; grouped ComboBox popup presentation (the sample's ComboBox checks selection/currency only); live shaping; editable collection transactions; slash (`/`) binding paths; bound `CollectionViewSource.Source`; automatic collection-view source classification through external or merged dictionaries. These are WPF compatibility work, not inherently Windows-only features.

Actual Windows-only integrations include HWND/Win32 hosting, Windows UI Automation providers, shell/COM integration and Windows-specific native hosting. Group data, headers, sorting, filtering and selector currency do not depend on those integrations.
