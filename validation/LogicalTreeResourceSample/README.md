# Source validation wrapper

This wrapper compiles the sample's shared WPF source directly against the current RPF projects. It is used when the repository contains fixes newer than the latest packaged SDK.

## Windows

Build the source-backed Portable RPF application from the repository root:

```powershell
dotnet build validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true
```

The packaged sample remains the Microsoft WPF oracle:

```powershell
dotnet build samples/LogicalTreeResourceSample/LogicalTreeResourceSample.csproj -c Release -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true
```

## WSL2 Linux

`Wsl.Isolated.props` imports each project's nearest repository properties, then redirects all intermediate outputs, binaries, and file-app generator caches away from the Windows checkout. Run with a single MSBuild node to keep peak memory bounded.

```bash
export DOTNET_ROOT=/tmp/rpf-dotnet
export PATH=/tmp/rpf-dotnet:/usr/bin:/bin
export DOTNET_CLI_USE_MSBUILD_SERVER=0

/tmp/rpf-dotnet/dotnet build \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj \
  -c Release -m:1 \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RunAnalyzers=true \
  -p:DirectoryBuildPropsPath=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/LogicalTreeResourceSample/Wsl.Isolated.props

/tmp/rpf-dotnet/dotnet restore \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj \
  -r linux-x64 \
  -p:RPFBackend=Portable \
  -p:DirectoryBuildPropsPath=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/LogicalTreeResourceSample/Wsl.Isolated.props

/tmp/rpf-dotnet/dotnet build \
  /mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj \
  -c Release --no-restore -m:1 \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RPFBackend=Portable \
  -p:RuntimeIdentifier=linux-x64 \
  -p:RunAnalyzers=true \
  -p:RPFCompilerPath=/tmp/rpf-logical-tree/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:DirectoryBuildPropsPath=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/validation/LogicalTreeResourceSample/Wsl.Isolated.props
```

Run X11 by setting `DISPLAY=:0` and unsetting `WAYLAND_DISPLAY`. Run native Wayland by setting `WAYLAND_DISPLAY=wayland-0` and unsetting `DISPLAY` before launching the built DLL from `/tmp/rpf-logical-tree/bin/LogicalTreeResourceSample.SourceSdk/Release/net10.0/linux-x64`.

The copied Linux host must match `native/rpf-window/target/x86_64-unknown-linux-gnu/release/librpf_window.so`; the non-RID `target/release` binary is a distinct build output and is not the SDK input for `linux-x64`.
