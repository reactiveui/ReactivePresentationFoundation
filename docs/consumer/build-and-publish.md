# Build, run and publish an application

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Build, run and publish

After packages have been built, run the sample natively on Windows or portably on any supported host:

```text
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0-windows -p:RPFBackend=WindowsWpf
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0 -p:RPFBackend=Portable
```

A Windows-source-TFM application can be published for Windows and Linux:

```text
dotnet publish samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0 -r win-x64 --self-contained false -p:RPFBackend=Portable -o artifacts/publish/dashboard-win-x64
dotnet publish samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0 -r linux-x64 --self-contained false -p:RPFBackend=Portable -o artifacts/publish/dashboard-linux-x64
# macOS needs a macOS-targeted framework and matching Cocoa assets; see platforms guide.
```

Windows RID publishing defaults to native WPF for the sample's Windows TFM. Add `-p:RPFBackend=Portable` to a Windows publish to test the portable implementation. Replace the RID and output directory for the remaining architectures. For a multi-targeted project, select one framework, for example `-f net10.0-windows` for native WPF or `-f net10.0` for a normalized portable target.

Framework-dependent output (`--self-contained false`) needs a suitable .NET runtime on the target machine, including the Windows Desktop runtime for native WPF. `--self-contained true` adds the runtime and increases distribution size. Run the published executable on its target OS, or use `dotnet MyApp.dll` with the required runtime. NativeAOT, trimming and single-file compatibility are not established by these examples.

Portable Release publishing removes native `.pdb` files by default; managed application symbols remain. The separate managed geometry package `RPF.Native` is opt-in. Use one RID to avoid distributing unrelated architectures. See [distribution options](../architecture-and-compatibility.md#distribution-size).

## Repository builds with artifacts output

When building this repository with SDK artifacts output, use the same output properties for restore and build. For example:

```text
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 -p:UseArtifactsOutput=true -p:ArtifactsPath=/absolute/path/rpf-artifacts
```

The repository's runtime-identity repair task has its own isolated build project. Its `UsingTask` assembly path must match the owner's artifacts output; an inherited artifacts restore must also stay in artifacts mode during the bootstrap build. A task-loading error such as `MSB4062` can therefore come from output-path registration. A clean bootstrap can instead fail with `NETSDK1004` if it looks for legacy `obj/project.assets.json` after restore wrote artifacts intermediates. Preserve the restore/build property agreement when diagnosing either error.

The correction supports four standard layouts: legacy output, a global explicit absolute artifacts root, global artifacts output with the SDK default root, and an opt-in set only in the root `Directory.Build.props`. It keeps the legacy `bin/<Configuration>/net10.0/` registration when artifacts output is disabled. For standard artifacts output it registers `bin/SystemWindowsExtensionsOwner/<lowercase-configuration>/RPF.System.Xaml.Build.dll` beneath the selected artifacts root. An explicit `ArtifactsPath` is retained; SDK implicit roots account for the task owner's isolated props directory.

With the root-props-only opt-in, the task owner's isolated props file means restore keeps its legacy `obj/project.assets.json`. A fallback owner build writes the DLL at the registered artifacts location; this can build the owner a second time. This standard mode passed with project-reference builds enabled and disabled. Arbitrary output customizations, including custom artifacts project names or pivots, relative roots and props-local artifacts bin names, remain unverified.

See the [artifacts task-loading validation record](../validation/project-runtime-identity-artifacts-2026-10-18/README.md) for the distinct observed failures, passing explicit-root probe, eight passing layout regressions, 36 passing task tests and successful net10.0 repository integration build. These Linux SDK results do not establish Windows execution, packaged-consumer imports, other SDK versions or a publish matrix. The [runtime-identity guide](../project-runtime-identity.md) explains the dependency-version repair performed after task loading.
