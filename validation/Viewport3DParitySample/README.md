# Source-backed Viewport3D validation

This wrapper links the sample's unchanged WPF XAML and C# into the current RPF source graph. It is intended for validation between package releases and requires a reviewed RID-specific viewport engine plus its notice files.

## Windows

Build the native engine, stage it in the SDK's optional-native layout, and then build the source-backed Portable RPF application:

```powershell
cargo build --manifest-path native/rpf-viewport-native/Cargo.toml --release --target x86_64-pc-windows-msvc

$viewportAssets = Join-Path $env:TEMP 'RPF-ViewportParityAssets'
New-Item -ItemType Directory -Force "$viewportAssets/engines/win-x64", "$viewportAssets/notices"
Copy-Item native/rpf-viewport-native/target/x86_64-pc-windows-msvc/release/rpf_viewport_native.dll "$viewportAssets/engines/win-x64/"
Copy-Item native/rpf-viewport-native/dependency-inventory.json, native/rpf-viewport-native/provenance.json "$viewportAssets/notices/"

dotnet restore validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj `
  --disable-parallel `
  -p:RPFBackend=Portable `
  -p:RuntimeIdentifier=win-x64 `
  -p:RPFOptionalNativeAssetsRoot="$viewportAssets/engines" `
  -p:RPFOptionalNativeNoticesRoot="$viewportAssets/notices"

dotnet build validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj `
  -c Release -m:1 --no-restore `
  -p:BuildInParallel=false `
  -p:UseSharedCompilation=false `
  -p:RPFBackend=Portable `
  -p:RuntimeIdentifier=win-x64 `
  -p:RunAnalyzers=true `
  -p:RPFOptionalNativeAssetsRoot="$viewportAssets/engines" `
  -p:RPFOptionalNativeNoticesRoot="$viewportAssets/notices"
```

The Microsoft WPF oracle uses the same sample sources:

```powershell
dotnet restore samples/Viewport3DParitySample/Viewport3DParitySample.csproj --disable-parallel

dotnet build samples/Viewport3DParitySample/Viewport3DParitySample.csproj `
  -c Release -m:1 --no-restore `
  -p:BuildInParallel=false `
  -p:UseSharedCompilation=false `
  -p:RunAnalyzers=true
```

Launch each Windows build and select **Run full scenario**:

```powershell
& samples/Viewport3DParitySample/bin/Release/net10.0-windows/Viewport3DParitySample.exe
& validation/Viewport3DParitySample/SourceSdk/bin/Release/net10.0/win-x64/Viewport3DParitySample.SourceSdk.exe
```

## WSL2 Linux

`Wsl.Isolated.props` imports each project's nearest original `Directory.Build.props`, then redirects intermediates, binaries, generated XAML, and file-app generator caches under `/tmp/rpf-viewport3d`. Pass its absolute Linux path because `DirectoryBuildPropsPath` is resolved by MSBuild before ordinary project imports.

```bash
export DOTNET_ROOT=/tmp/rpf-dotnet
export PATH=/tmp/rpf-dotnet:/usr/local/bin:/usr/bin:/bin
export DOTNET_CLI_USE_MSBUILD_SERVER=0
repo_root=$(pwd)
props_path="$repo_root/validation/Viewport3DParitySample/Wsl.Isolated.props"

CARGO_TARGET_DIR=/tmp/rpf-viewport-native-target cargo build \
  --manifest-path native/rpf-viewport-native/Cargo.toml \
  --release \
  --target x86_64-unknown-linux-gnu

mkdir -p /tmp/rpf-viewport-assets/engines/linux-x64 /tmp/rpf-viewport-assets/notices
cp /tmp/rpf-viewport-native-target/x86_64-unknown-linux-gnu/release/librpf_viewport_native.so \
  /tmp/rpf-viewport-assets/engines/linux-x64/
cp native/rpf-viewport-native/dependency-inventory.json native/rpf-viewport-native/provenance.json \
  /tmp/rpf-viewport-assets/notices/

dotnet restore src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj \
  --disable-parallel \
  -p:DirectoryBuildPropsPath="$props_path"

dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj \
  -c Release -m:1 --no-restore \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RunAnalyzers=true \
  -p:DirectoryBuildPropsPath="$props_path"

dotnet restore validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj \
  --disable-parallel \
  -p:RPFBackend=Portable \
  -p:RuntimeIdentifier=linux-x64 \
  -p:RPFCompilerPath=/tmp/rpf-viewport3d/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:RPFOptionalNativeAssetsRoot=/tmp/rpf-viewport-assets/engines \
  -p:RPFOptionalNativeNoticesRoot=/tmp/rpf-viewport-assets/notices \
  -p:DirectoryBuildPropsPath="$props_path"

dotnet build validation/Viewport3DParitySample/SourceSdk/Viewport3DParitySample.SourceSdk.csproj \
  -c Release -m:1 --no-restore \
  -p:BuildInParallel=false \
  -p:UseSharedCompilation=false \
  -p:RunAnalyzers=true \
  -p:RPFBackend=Portable \
  -p:RuntimeIdentifier=linux-x64 \
  -p:RPFCompilerPath=/tmp/rpf-viewport3d/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:RPFOptionalNativeAssetsRoot=/tmp/rpf-viewport-assets/engines \
  -p:RPFOptionalNativeNoticesRoot=/tmp/rpf-viewport-assets/notices \
  -p:DirectoryBuildPropsPath="$props_path"
```

Launch each Linux path separately and select **Run full scenario**:

```bash
cd /tmp/rpf-viewport3d/bin/Viewport3DParitySample.SourceSdk/Release/net10.0/linux-x64

env -u WAYLAND_DISPLAY \
  DISPLAY=:0 \
  DOTNET_ROOT=/tmp/rpf-dotnet \
  PATH=/tmp/rpf-dotnet:/usr/local/bin:/usr/bin:/bin \
  ./Viewport3DParitySample.SourceSdk

env -u DISPLAY \
  WAYLAND_DISPLAY=wayland-0 \
  XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir \
  DOTNET_ROOT=/tmp/rpf-dotnet \
  PATH=/tmp/rpf-dotnet:/usr/local/bin:/usr/bin:/bin \
  ./Viewport3DParitySample.SourceSdk
```

The sample validates WPF scene semantics. Raster antialiasing and lighting remain renderer observations. Transparent material sorting and arbitrary brush shaders are currently outside the portable viewport implementation. `D3DImage`, HWND hosting, Direct3D device sharing, and Windows automation integration require Windows and are intentionally documented as Windows-only.
