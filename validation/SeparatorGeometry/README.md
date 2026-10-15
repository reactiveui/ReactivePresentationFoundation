# Shared separator geometry source-SDK fixture

`Shared/MainWindow.xaml` and its code-behind are identical across the actual RPF source-SDK `Portable` and `WindowsWpf` backend builds. The project imports the real SDK props/targets and Page generation. Local source admission deliberately removes package references in favor of the freshly built product and supplies the freshly built compiler path. This is the same documented source-SDK harness arrangement used by the Style admission, rather than a packaged SDK-only migration claim. Consumer fixtures import the sample consumer build policy; product and test projects retain all repository analyzers.

```sh
dotnet build validation/SeparatorGeometry/SourceSdk/SeparatorGeometry.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RPFRuntimeTargetFrameworks=net10.0 -p:BuildProjectReferences=false -p:CopyLocalRuntimeTargetAssets=false -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build validation/SeparatorGeometry/SourceSdk/SeparatorGeometry.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:BuildProjectReferences=false -p:CopyLocalRuntimeTargetAssets=false -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build validation/SeparatorGeometry/PortableHost/SeparatorGeometry.PortableHost.csproj -c Release -f net10.0 -p:RPFRuntimeTargetFrameworks=net10.0 -p:BuildProjectReferences=false -p:CopyLocalRuntimeTargetAssets=false -m:1 -p:UseSharedCompilation=false --disable-build-servers
```

The portable host references the actual generated Portable assembly, creates its real window, opens its real owned submenu, checks content-sized geometry with and without the default separator, saves actual software-Skia surfaces and verifies complete host shutdown. Build the current product, Skia library and compiler first. When native copying is disabled, install the two required Linux Skia/HarfBuzz native assets after builds, using immutable byte-guarded links as recorded in the validation evidence. The Windows backend compiles genuine WPF page/BAML output and is not executed on Linux.

No Browser, media, viewport, native desktop input, OS screenshot, Windows runtime or Microsoft reference pixels are involved. The [controlled validation](../../docs/validation/separator-sizing/README.md) records the current local scope and exact commands.
