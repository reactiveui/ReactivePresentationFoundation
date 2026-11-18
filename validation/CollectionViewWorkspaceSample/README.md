# Collection View Workspace Validation

The SourceSdk project links the dashboard's collection-view XAML and C# so Windows WPF and Portable RPF routes execute the same workspace sources. Build and run one route at a time.

On 18 November 2026, the relocated source harness built on Fedora 45 against RPF and cross-built against WPF with zero warnings and errors. On source base `209d0c12`, the source harness and portable dashboard probe produced full passing receipts under headless Weston 15 with a synthetic seat; the dashboard probe also passed ownership, contrast and closure checks. The focused portable currency tests passed two of two. The dashboard used an isolated .NET 10 feed with current presentation assemblies and unchanged packages from the earlier full feed. Windows runtime, physical input and visual comparison remain unverified for the relocation.

All routes use `--full --receipt=<path> --exit-after-receipt`. Acceptance requires the receipt to begin `RPF_COLLECTION_VIEW_RECEIPT PASS`, contain `isolated=True`, `bound-isolated=True`, both `primary-bound[True]` and `secondary-bound[True]`, `grouping[True]`, `editable[True]`, `xml-provider[True]`, and `composite[True]`. The XML provider segment checks initial rows, insertion, removal and stable result identity. The composite segment checks flattened order, insertion, source replacement and detached-source isolation. Each bound-source workspace must report `bound-source`, `bound-view`, `direct-source-binding`, `initial-detail`, `initial-currency`, `currency-next`, `source-replacement`, `view-reattachment`, and `detached-isolation` as `True`. The editable segment must report `capabilities`, `placeholder-begin`, `pending-visible`, `refresh-blocked`, `commit-filter`, `add-supplied`, `commit-sort`, `cancel-new`, `cancel-edit`, `commit-edit`, `view-remove`, and `placeholder-end` as `True`. Expected final snapshots are:

```text
owners=Engineering[Design,Implement]|Quality[Review]
nested=Engineering[2[Design],3[Implement]]|Quality[2[Review]]
memberships=Planning[Design]|Shared[Design,Implement]|Delivery[Implement,Review]
final=Committed,Complete,<placeholder>
```

All four routes below passed on 2026-10-19 with the same deterministic receipt, before the XML-provider workspace was added. The strict Windows builds reported 0 warnings and 0 errors; the strict Linux publish exited 0 without compiler or analyzer warnings or errors. The prior grouping and binding results are in the [master-detail evidence record](../../docs/validation/collection-view-master-detail-2026-10-19/README.md), and the transaction results are in the [editable collection evidence](../../docs/validation/editable-collection-view-2026-10-19/README.md).

## Windows WPF

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0-windows/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-wpf.txt --exit-after-receipt
```

## Windows Portable RPF

```powershell
dotnet build validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true
dotnet validation/CollectionViewWorkspaceSample/SourceSdk/bin/Release/net10.0/win-x64/CollectionViewWorkspaceSample.SourceSdk.dll --full --receipt=windows-rpf.txt --exit-after-receipt
```

## Linux artifact for the WSL2 routes

```powershell
dotnet publish validation/CollectionViewWorkspaceSample/SourceSdk/CollectionViewWorkspaceSample.SourceSdk.csproj `
  -c Release -m:1 -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 `
  --self-contained true -p:RunAnalyzers=true -p:TreatWarningsAsErrors=true `
  -o artifacts/collection-view-linux
```

## WSL2 native Wayland

```bash
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  ./artifacts/collection-view-linux/CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt=/tmp/collection-view-linux-wayland.txt --exit-after-receipt
```

Retain each receipt and screenshot. Physical pointer and keyboard selection should be checked separately because deterministic programmatic currency changes do not prove native input delivery.

## Native Linux Wayland

Copy the published `artifacts/collection-view-linux` directory to a Linux desktop session, then run from that directory using the compositor's actual `WAYLAND_DISPLAY` and `XDG_RUNTIME_DIR`:

```bash
env -u DISPLAY ./CollectionViewWorkspaceSample.SourceSdk \
  --full --receipt="$PWD/collection-view-native-wayland.txt" --exit-after-receipt
```

Do not substitute WSLg runtime paths on a native Linux desktop. To build inside Linux instead, use `Wsl.Isolated.props` as `CustomBeforeDirectoryBuildProps` so object files and generator outputs are isolated from Windows builds.

This optional external native-Linux route was not available for the 2026-10-19 run. Both historical Linux routes used WSL2/WSLg. The current Linux window host uses Wayland; Weston nested on Xvfb tests a Wayland client through an X11-hosted compositor, not a direct RPF X11 backend.

## Scope and remaining gaps

The receipt exercises resource-inherited `CollectionViewSource.Source` binding, direct-source binding, slash current-item paths, equivalent explicit current-item paths, selector currency, complete source replacement, view reattachment, detached-source isolation, and two independently composed workspaces. It also covers explicit grouping, independent ungrouped default views, ordered nested groups, repeated membership, `CollectionViewGroup.Name` header templates, selection/currency and collection add/move/replace/remove/reset, including explicit refresh after item property edits.

The shared source now also exercises editable collection transactions through the `ItemCollection` surface: constructor and supplied-item adds, WPF placeholder placement, pending projection rules, commit/cancel, `IEditableObject`, transaction guards, committed sorting/filtering, and view-relative removal. Portable gaps remain: `ItemsPanelTemplate`, `GroupStyle.Panel` and `GroupStyle.AlternationCount`; grouped ComboBox popup presentation (the sample's ComboBox checks selection/currency only); and live shaping. These are WPF compatibility work, not inherently Windows-only features. Runtime collection-view source recognition works through external and merged dictionaries and is no longer a lexical compiler-classification gap.

Actual Windows-only integrations include HWND/Win32 hosting, Windows UI Automation providers, shell/COM integration and Windows-specific native hosting. Group data, headers, sorting, filtering and selector currency do not depend on those integrations.
