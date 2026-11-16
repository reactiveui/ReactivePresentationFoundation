# Source validation wrapper

This wrapper compiles the [dashboard logical-tree workspace](../../samples/OperationsDashboard/OperationsDashboard.App/LogicalTree/MainWindow.xaml) against the current RPF projects. It retains a test-only application entry point for source validation.

## Windows

Build the source-backed Portable RPF application from the repository root:

```powershell
dotnet build validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true
```

Build the same wrapper against Microsoft WPF for comparison:

```powershell
dotnet build validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true
```

## WSL2 Linux

`Wsl.Isolated.props` imports each project's nearest repository properties, then redirects all intermediate outputs, binaries, and file-app generator caches away from the Windows checkout. Run with a single MSBuild node to keep peak memory bounded.

```bash
repo="$(pwd)"
export DOTNET_CLI_USE_MSBUILD_SERVER=0

dotnet build \
  "$repo/src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj" \
  -c Release -m:1 \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RunAnalyzers=true \
  -p:DirectoryBuildPropsPath="$repo/validation/LogicalTreeResourceSample/Wsl.Isolated.props"

dotnet restore \
  "$repo/validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj" \
  -r linux-x64 \
  -p:RPFBackend=Portable \
  -p:DirectoryBuildPropsPath="$repo/validation/LogicalTreeResourceSample/Wsl.Isolated.props"

dotnet build \
  "$repo/validation/LogicalTreeResourceSample/SourceSdk/LogicalTreeResourceSample.SourceSdk.csproj" \
  -c Release --no-restore -m:1 \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RPFBackend=Portable \
  -p:RuntimeIdentifier=linux-x64 \
  -p:RunAnalyzers=true \
  -p:RPFCompilerPath=/tmp/rpf-logical-tree/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:DirectoryBuildPropsPath="$repo/validation/LogicalTreeResourceSample/Wsl.Isolated.props"
```

Run the built DLL from `/tmp/rpf-logical-tree/bin/LogicalTreeResourceSample.SourceSdk/Release/net10.0/linux-x64` in a Wayland session. The historical validation record includes an X11 route from the former native host; the current Linux platform project uses Wayland.
