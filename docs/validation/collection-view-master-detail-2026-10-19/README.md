# Collection-view master-detail parity — 2026-10-19

This record validates the shared-source [CollectionViewWorkspaceSample](../../../samples/CollectionViewWorkspaceSample/README.md) on genuine Windows WPF, Windows Portable RPF, WSL2 X11/XWayland and WSL2 native Wayland. The candidate worktree was based on `24a49805e9f5f0bd03f2f229aecb8f4335cbbd1c`; the implementation and this evidence bundle are versioned together in the commit containing this file.

The unchanged application sources compose two conventional collection workspaces, two reusable bound-source master-detail `UserControl` instances and three grouping views. The new bound-source controls declare a resource-owned `CollectionViewSource` with `Source="{Binding Source}"`, synchronize a `ListBox` and `ComboBox`, display current-item details through `/Title`, `/Owner` and `/Priority`, compare `CurrentItem.Title`, and use `BindsDirectlyToSource=True` to observe the source object directly. The deterministic scenario replaces the complete source collection, observes the replacement view, verifies selector and detail reattachment, mutates the detached collection, and proves isolation between both control instances.

## Route results

| Route | Build/publish result | Receipt | Rendered evidence |
|---|---:|---:|---:|
| Windows WPF | 0 warnings, 0 errors | [`RPF_COLLECTION_VIEW_RECEIPT PASS`](windows-wpf.txt) | [Screenshot](windows-wpf.png) |
| Windows Portable RPF (`win-x64`) | 0 warnings, 0 errors | [`RPF_COLLECTION_VIEW_RECEIPT PASS`](windows-rpf.txt) | [Screenshot](windows-rpf.png) |
| WSL2 X11/XWayland | Linux publish exited 0 with no compiler/analyzer warnings or errors | [`RPF_COLLECTION_VIEW_RECEIPT PASS`](wsl2-x11.txt) | [Screenshot](wsl2-x11.png) |
| WSL2 native Wayland | Same Linux publish | [`RPF_COLLECTION_VIEW_RECEIPT PASS`](wsl2-wayland.txt) | [Screenshot](wsl2-wayland.png) |

Every receipt contains `isolated=True`, `bound-isolated=True`, `primary-bound[True]`, `secondary-bound[True]` and `grouping[True]`. Both bound-source instances report every focused check as true:

```text
bound-source
bound-view
direct-source-binding
initial-detail
initial-currency
currency-next
source-replacement
view-reattachment
detached-isolation
```

The same receipts also preserve the earlier collection-view checks for stable default-view identity, explicit-view independence, filtering, ordered sorting, nested deferral, selector currency, add/move/replace/remove notifications and refresh after item edits. The grouping checks cover ordered nested groups, repeated membership, independent ungrouped default views, selector currency and add/move/replace/remove/reset behavior. All four routes produced the same final structures:

```text
owners=Engineering[Design,Implement]|Quality[Review]
nested=Engineering[2[Design],3[Implement]]|Quality[2[Review]]
memberships=Planning[Design]|Shared[Design,Implement]|Delivery[Implement,Review]
```

## Commands

The Windows WPF route used:

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0-windows/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-wpf.txt
```

The Windows Portable RPF route used:

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0/win-x64/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-rpf.txt
```

One self-contained Linux artifact was published once and used unchanged for both WSL2 routes:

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

The `/tmp` receipts were copied into this directory as `wsl2-x11.txt` and `wsl2-wayland.txt` after each process completed.

## Automated gates

The complete `net10.0` Presentation test suite passed 2,523/2,523. Focused Microsoft Testing Platform/TUnit runs passed 15/15 `BindingCurrentItemTests`, 9/9 `CollectionViewSourceResourceBindingTests`, 33/33 `BindingMarkupParserTests` and 15/15 `GroupingElementEmitterTests`; the tests use only TUnit assertions. The all-target-framework SDK strict build and the complete solution-wide strict analyzer build both passed with 0 warnings and 0 errors. The SDK suites passed 677 tests on `net10.0` and 677 tests on `net11.0`, with the single expected platform-specific skip on each target.

The focused commands were:

```powershell
dotnet test tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 --no-restore -- --treenode-filter "/*/*/BindingCurrentItemTests/*" --maximum-parallel-tests 1 --output Detailed
dotnet test tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 --no-restore -- --treenode-filter "/*/*/CollectionViewSourceResourceBindingTests/*" --maximum-parallel-tests 1 --output Detailed
dotnet test tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0 --no-restore -- --treenode-filter "/*/*/BindingMarkupParserTests/*" --maximum-parallel-tests 1 --output Detailed
dotnet test tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0 --no-restore -- --treenode-filter "/*/*/GroupingElementEmitterTests/*" --maximum-parallel-tests 1 --output Detailed
```

## Integrity

SHA-256 hashes:

| File | SHA-256 |
|---|---|
| `windows-wpf.png` | `ab7300b889afeb62d0e999896a0da374277b74950231d125bbc465ce80044e99` |
| `windows-rpf.png` | `c895d275244bec1cbfd9f3f54259d8b6df470123833c29c8916517e15d9298f0` |
| `wsl2-x11.png` | `aff4cc5192108c87b863e9ccfc8bf62bd87f9846d1042e73b856132ad383a57f` |
| `wsl2-wayland.png` | `18dff568deef64ba5336ced0ebc926686c71e1cd5258c82d60866e55034586b5` |
| `artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk` | `136f76d67d82e89bc5d0e828bcc9cb9afe190de89db0c0b453795c8771e168cc` |

The executable hash identifies the single self-contained artifact that served both WSL2 routes. The publish directory itself is a local validation artifact; the receipts and screenshots retained here are the versioned evidence.

## Scope and boundaries

The screenshots show the final deterministic, programmatically driven state and provide a rendered comparison across all four routes. They do **not** prove physical Linux keyboard or pointer delivery. No external native Linux desktop was available, so the Linux evidence is limited to WSL2/WSLg with separately forced X11/XWayland and native Wayland backends.

Portable compatibility work remains for `ItemsPanelTemplate`, `GroupStyle.Panel`, `GroupStyle.AlternationCount`, grouped `ComboBox` popup presentation, live shaping and editable collection transactions. These are not inherently Windows-only features and must not be hidden as platform exclusions.

Genuine Windows-only boundaries are operating-system integrations: HWND/Win32 hosting, Windows UI Automation providers, shell/COM facilities and other Windows-native hosting contracts. The collection, resource binding, slash/current-item, filtering, sorting, grouping, selector-currency and rendered master-detail behavior proven here does not depend on those integrations.
