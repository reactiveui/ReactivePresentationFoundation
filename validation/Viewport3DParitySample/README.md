# Source-backed Viewport3D validation

This wrapper builds the [dashboard 3D picking workspace](../../samples/OperationsDashboard/OperationsDashboard.App/Viewport3D/MainWindow.xaml) against repository-local RPF projects. It retains a test-only application entry point for source validation. The current portable viewport uses managed software rendering and does not require the former native viewport engine.

## Windows

Build the shared workspace against both backends, using separate builds because they share intermediates:

```powershell
dotnet build validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf --disable-build-servers
dotnet build validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable --disable-build-servers
```

Launch each build and select **Run full scenario**. The dashboard also provides the same workspace and an automated semantic smoke test.

## Fedora Linux

From the repository root, use isolated Linux intermediates and build the XAML compiler before the wrapper:

```bash
repo_root="$(pwd)"
props_path="$repo_root/validation/Viewport3DParitySample/Wsl.Isolated.props"
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -m:1 \
  -p:BuildInParallel=false -p:UseSharedCompilation=false -p:DirectoryBuildPropsPath="$props_path" --disable-build-servers
dotnet build validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj -c Release -m:1 \
  -p:BuildInParallel=false -p:UseSharedCompilation=false -p:RPFBackend=Portable \
  -p:RPFCompilerPath=/tmp/rpf-viewport3d/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:DirectoryBuildPropsPath="$props_path" --disable-build-servers
```

Run the output in a Wayland session and select **Run full scenario**. The [dated validation record](../../docs/validation/viewport3d-parity-2026-10-18/README.md) preserves the older native-engine observations and is historical evidence.

The scenario validates typed scene resources, visual ancestry, material mutation, cameras and point-picking semantics. Raster antialiasing and lighting remain visual observations. Transparent material sorting and arbitrary brush shaders are outside the current portable viewport implementation.
