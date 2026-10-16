# Build, run and publish an application

[Consumer documentation](../../README.md) · [Guide index](README.md)

## Build, run and publish

After packages have been built, run the sample natively on Windows or portably on any supported host:

```text
dotnet run --project samples/ControlGallery -c Release
dotnet run --project samples/ControlGallery -c Release -p:RPFBackend=Portable
```

A Windows-source-TFM application can be published explicitly for each OS:

```text
dotnet publish samples/TaskBoard -c Release -r win-x64 --self-contained false -o artifacts/publish/taskboard-win-x64
dotnet publish samples/TaskBoard -c Release -r linux-x64 --self-contained false -o artifacts/publish/taskboard-linux-x64
dotnet publish samples/TaskBoard -c Release -r osx-arm64 --self-contained false -o artifacts/publish/taskboard-osx-arm64
```

Windows RID publishing defaults to native WPF for the sample's Windows TFM. Add `-p:RPFBackend=Portable` to a Windows publish to test the portable implementation. Replace the RID and output directory for the remaining architectures. Use `-f` as shown above when publishing a multi-targeted project.

Framework-dependent output (`--self-contained false`) needs a suitable .NET runtime on the target machine, including the Windows Desktop runtime for native WPF. `--self-contained true` adds the runtime and increases distribution size. Run the published executable on its target OS, or use `dotnet MyApp.dll` with the required runtime. NativeAOT, trimming and single-file compatibility are not established by these examples.

Portable Release publishing removes native `.pdb` files by default; managed application symbols remain. The separate Rust geometry package is opt-in. Use one RID to avoid distributing unrelated architectures. See [distribution options](../architecture-and-compatibility.md#distribution-size).
